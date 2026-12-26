# flesh that keeps its volume: finds how the soft parts lie when the bones are bent and when the skin presses on something or on itself
from weights import *
import numba as nb,time
@nb.njit(parallel=True,fastmath=True,cache=True)
def sweep(x,order,start,ptr,adj,loc,T,g,vol,mu,lam,cn,cd,ck,pin,relax):
    """one pass over all free places, colour by colour: each goes to where the forces of its neighbours leave it in peace"""
    big=np.zeros(len(start)-1)
    for c in range(len(start)-1):
        m=0.0
        for a in nb.prange(start[c],start[c+1]):
            i=order[a];f0=f1=f2=0.0;h00=h01=h02=h11=h12=h22=1e-9
            for b in range(ptr[i],ptr[i+1]):
                t=adj[b];l=loc[b];F=np.zeros((3,3))
                for k in range(4):
                    v=T[t,k]
                    for r in range(3):
                        for s in range(3): F[r,s]+=x[v,r]*g[t,k,s]
                C00=F[1,1]*F[2,2]-F[1,2]*F[2,1];C01=F[1,2]*F[2,0]-F[1,0]*F[2,2];C02=F[1,0]*F[2,1]-F[1,1]*F[2,0]
                C10=F[2,1]*F[0,2]-F[2,2]*F[0,1];C11=F[2,2]*F[0,0]-F[2,0]*F[0,2];C12=F[2,0]*F[0,1]-F[2,1]*F[0,0]
                C20=F[0,1]*F[1,2]-F[0,2]*F[1,1];C21=F[0,2]*F[1,0]-F[0,0]*F[1,2];C22=F[0,0]*F[1,1]-F[0,1]*F[1,0]
                J=F[0,0]*C00+F[0,1]*C01+F[0,2]*C02;u=mu[t];la=lam[t];e=la*(J-1.0)-u;V=vol[t];g0,g1,g2=g[t,l,0],g[t,l,1],g[t,l,2]
                q0=C00*g0+C01*g1+C02*g2;q1=C10*g0+C11*g1+C12*g2;q2=C20*g0+C21*g1+C22*g2
                f0-=V*(u*(F[0,0]*g0+F[0,1]*g1+F[0,2]*g2)+e*q0);f1-=V*(u*(F[1,0]*g0+F[1,1]*g1+F[1,2]*g2)+e*q1);f2-=V*(u*(F[2,0]*g0+F[2,1]*g1+F[2,2]*g2)+e*q2)
                gg=V*u*(g0*g0+g1*g1+g2*g2);w=V*la;h00+=gg+w*q0*q0;h11+=gg+w*q1*q1;h22+=gg+w*q2*q2;h01+=w*q0*q1;h02+=w*q0*q2;h12+=w*q1*q2
            for k in range(cn.shape[1]):
                if ck[i,k]>0:
                    n0,n1,n2=cn[i,k,0],cn[i,k,1],cn[i,k,2];d=x[i,0]*n0+x[i,1]*n1+x[i,2]*n2-cd[i,k]
                    if d<0: kk=ck[i,k];f0-=kk*d*n0;f1-=kk*d*n1;f2-=kk*d*n2;h00+=kk*n0*n0;h11+=kk*n1*n1;h22+=kk*n2*n2;h01+=kk*n0*n1;h02+=kk*n0*n2;h12+=kk*n1*n2
            D=h00*(h11*h22-h12*h12)-h01*(h01*h22-h12*h02)+h02*(h01*h12-h11*h02)
            if abs(D)<1e-18: continue
            i00=(h11*h22-h12*h12)/D;i01=(h02*h12-h01*h22)/D;i02=(h01*h12-h02*h11)/D;i11=(h00*h22-h02*h02)/D;i12=(h01*h02-h00*h12)/D;i22=(h00*h11-h01*h01)/D
            d0=(i00*f0+i01*f1+i02*f2)*relax;d1=(i01*f0+i11*f1+i12*f2)*relax;d2=(i02*f0+i12*f1+i22*f2)*relax;L=np.sqrt(d0*d0+d1*d1+d2*d2)
            if L>1.0: d0/=L;d1/=L;d2/=L;L=1.0
            x[i,0]+=d0;x[i,1]+=d1;x[i,2]+=d2;m=max(m,L)
        big[c]=m
    return big.max()
class Flesh:
    def __init__(s,zmax=None):
        x=PT;s.n=len(x);T_=T;keep=np.ones(len(T_),bool)
        if zmax: keep=x[T_][:,:,2].min(1)<zmax
        s.T=T_[keep].astype(np.int32);s.vol=VOL[keep];q=x[s.T];dm=np.stack([q[:,1]-q[:,0],q[:,2]-q[:,0],q[:,3]-q[:,0]],2);G=np.linalg.inv(dm);s.g=np.concatenate([-G.sum(1,keepdims=True),G],1);nt=len(s.T)
        # skin is firmer than the fat under it
        sk=(s.T<NS).sum(1)>=3;s.mu=np.where(sk,9.0,.35);s.lam=np.where(sk,18.0,12.0)
        used=np.zeros(s.n,bool);used[s.T.reshape(-1)]=True;s.used=used;s.free=used&(OWN<0)
        if zmax: s.free&=x[:,2]<zmax-4
        i=s.T.reshape(-1);t=np.repeat(np.arange(nt),4);l=np.tile(np.arange(4),nt);o=np.argsort(i,kind='stable');s.adj=t[o].astype(np.int32);s.loc=l[o].astype(np.int8);s.ptr=np.r_[0,np.cumsum(np.bincount(i,minlength=s.n))].astype(np.int64)
        A=sp.csr_matrix((np.ones(nt*16,np.int8),(np.repeat(s.T,4,1).reshape(-1),np.tile(s.T,(1,4)).reshape(-1))),(s.n,s.n));s.col=colour(A.indptr.astype(np.int64),A.indices.astype(np.int64),s.n);f=np.where(s.free)[0];f=f[np.argsort(s.col[f],kind='stable')];s.order=f;s.start=np.r_[0,np.cumsum(np.bincount(s.col[f],minlength=s.col[f].max()+1))].astype(np.int64)
        s.F=F[F.max(1)<NS];n=normals_(x[:NS],s.F);s.sign=1 if (n*(x[:NS]-W0)).sum(1).mean()>0 else -1
    def start_at(s,q):
        """the plain bend of every place"""
        B,b=blend(q,AI,AW);x=np.einsum('nij,nj->ni',B,PT)+b;A,t=fk(q);k=OWN>=0;x[k]=np.einsum('nij,nj->ni',A[OWN[k]],PT[k])+t[OWN[k]];return x,B,b
    def solve(s,q,x=None,thing=None,iters=160,self_=True,every=16,verbose=False,press=4.0,gap=0.0):
        """q may be a list of poses gone through one after another. thing: function of places that gives distance and way out"""
        qs=q if isinstance(q,list) else [q];u=np.zeros((s.n,3)) if x is None else x
        for n_,q in enumerate(qs):
            y,B,b=s.start_at(q);x=y+np.einsum('nij,nj->ni',B,u);x[OWN>=0]=y[OWN>=0];cn=np.zeros((s.n,2,3));cd=np.zeros((s.n,2));ck=np.zeros((s.n,2));m_=iters if n_==len(qs)-1 else iters//3
            for it in range(m_):
                if it%every==0:
                    if thing is not None: d,g=thing(x[:NS]);k=d<1.5;cn[:NS,0]=g;cd[:NS,0]=(x[:NS]*g).sum(1)-d+gap;ck[:NS,0]=np.where(k,press*6,0)
                    if self_: s.touch(x,cn,cd,ck)
                r=sweep(x,s.order,s.start,s.ptr,s.adj,s.loc,s.T,s.g,s.vol,s.mu,s.lam,cn,cd,ck,OWN,1.35)
                if r<.004 and it>20: break
            u=np.einsum('nji,nj->ni',B,x-y)           # carried on in rest space
            if verbose: print('step',n_,'passes',it+1,'last move',round(r,4))
        return x,u
    def touch(s,x,cn,cd,ck):
        """skin on skin: a place that has gone into other skin, which is far away over the body, is held at its surface"""
        v=x[:NS];n=normals_(v,s.F)*s.sign;t=cKDTree(v);d,i=t.query(v,k=24,distance_upper_bound=6.0,workers=-1);i=np.where(np.isfinite(d),i,0);far=np.isfinite(d)&(np.linalg.norm(PT[:NS][i]-PT[:NS][:,None],axis=2)>np.maximum(5.0,2.2*d+2))&(np.einsum('nkj,nj->nk',n[i],n)<-.15)&s.used[:NS][i]
        h=np.einsum('nkj,nkj->nk',v[:,None]-v[i],n[i]);c=np.where(far&(h<.4),d,1e9);j=np.argmin(c,1);a=np.arange(NS);k=(c[a,j]<1e8)&s.used[:NS];p=i[a,j];ck[:NS,1]=np.where(k,10.0,0);cn[:NS,1]=n[p];cd[:NS,1]=(v[p]*n[p]).sum(1)+np.minimum(0,h[a,j])*.5
    def delta(s,x,q):
        """what has to be added to the skin at rest, so that the plain four-bone bend gives this flesh"""
        A,t=fk(q);B=np.einsum('nk,nkij->nij',SW,A[SI]);b=np.einsum('nk,nkj->nj',SW,t[SI]);d=np.linalg.solve(B,(x[:NS]-b)[...,None])[...,0]-PT[:NS];ok=s.free[:NS];f=np.where(ok)[0];d[~ok]=0
        d=np.where(s.used[:NS,None],d,0);e=soft(d,6);d=np.where(ok[:,None],e,0)
        # places without flesh of their own go with their neighbours
        lone=~s.used[:NS]&(PT[:NS,2]<PT[s.free,2].max())
        for _ in range(12): d[lone]=((AD@d)/DG[:,None])[lone]
        return d
@nb.njit(cache=True)
def colour(ptr,idx,n):
    c=np.full(n,-1,np.int64);mark=np.full(256,-1,np.int64)
    for i in range(n):
        for a in range(ptr[i],ptr[i+1]):
            if c[idx[a]]>=0: mark[c[idx[a]]]=i
        k=0
        while mark[k]==i: k+=1
        c[i]=k
    return c
from ras import normals as normals_
def ramp(q,n): return [{k:v*(i+1)/n for k,v in q.items()} for i in range(n)]
if __name__=='__main__':
    from ras import *
    t=time.time();S_=Flesh(W0[2]+70);print('set up',round(time.time()-t,1),'free',s_:=int(S_.free.sum()),'tets',len(S_.T),'colours',len(S_.start)-1)
    ims=[];FIST2={**FIST,'ms5':9,'ms4':4,'ms2':-4}
    for nm,q,n in (('fist',FIST2,6),('wrist down',{'wflex':60},4)):
        t=time.time();x,u=S_.solve(ramp(q,n),verbose=False);d=S_.delta(x,q);v=skin(q,PT[:NS]+d);print(nm,round(time.time()-t,1),'s; moved by up to',np.linalg.norm(d,axis=1).max().round(1),'mm; differs',np.abs(v-x[:NS])[S_.free[:NS]].max().round(3))
        for w,vv in (('plain',skin(q)),('flesh',v)):
            for e in ((-.45,-.85,.1),(-.8,.55,-.2)): c=np.array([-295,-190,800.]) if nm=='fist' else np.array([-275,-150,840.]);s=Shot(560,560,c+U(np.array(e))*700,c,ortho=95 if nm=='fist' else 170);s.draw(vv,F,light=(-.55,-.45,-.7));ims.append(s.out())
    save('p2.jpg',sheet(ims,4,[f'{a} {b}' for a in('fist','down','up') for b in ('plain','plain','flesh','flesh')]))

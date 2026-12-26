# relief of the hand: tendons, knuckles, pads, veins' beds; and the measures of it
from fit8 import *
_b=np.load('arm_base.npz');V0=_b['v'];q=_b['q'];F=tris(q);nh=int(_b['nhand']);nv=len(V0)
E_=np.unique(np.sort(np.stack([q,np.roll(q,-1,1)],2).reshape(-1,2),1),axis=0);A_=sp.csr_matrix((np.ones(len(E_)*2),(np.r_[E_[:,0],E_[:,1]],np.r_[E_[:,1],E_[:,0]])),(nv,nv));dg=np.asarray(A_.sum(1)).ravel()
def soften(u,n,m=1.0):
    m=np.broadcast_to(m,nv)[:,None] if u.ndim>1 else np.broadcast_to(m,nv)
    for _ in range(n): u=u*(1-.5*m)+.5*m*((A_@u)/(dg[:,None] if u.ndim>1 else dg))
    return u
def taubin(x,n,a=1.0,b=-.53):
    for i in range(n): x=soften(x,1,a);x=x+b/.5*(soften(x,1)-x)
    return x
Lp=sp.diags(1/dg)@A_-sp.eye(nv);Bi=(Lp.T@Lp).tocsc()
from scipy.ndimage import gaussian_filter1d
back=U(np.array([.09,.97,-.22]))
def thumbwarp(v):
    """the thumb's muscles and tendons go with its bones, which were set into the middle of its flesh"""
    c=JS['cmc1'][0];m=B['pp1'][0].mean(0)*K;r=[np.array(a) for a in (ends('mc1')[0]*K,ends('mc1')[1]*K,ends('dp1')[1]*K)]
    d1,t1=seg(v,r[0],r[1]);d2,t2=seg(v,r[1],r[2]);d=np.minimum(d1,d2);near=1-smo(9,24,d);k1=near*smo(0,.5,np.where(d1<d2,t1,1));k2=near*np.where(d2<d1,smo(-.05,.2,t2),smo(.85,1.1,t1))
    a=T1(v);b=T2(v);k1=k1[:,None];k2=k2[:,None];return v*(1-k1)+(a*(1-k2)+b*k2)*k1
_M={}
def mus(k):
    if k not in _M: v,f=obj(MUSCLE[k]);_M[k]=(thumbwarp(v*K),f)
    return _M[k]
def cloud(k,n=60000):
    v,f=mus(k);return dense(v,f,n)[0]
def look(v,F,name,dirs=None,o=None,ortho=205,W=620,H=760,col=(.8,.62,.53),cols=4,extra=(),n=None):
    o=np.array([-278,-152,790.]) if o is None else o;ims=[]
    for e in dirs or [(0,-1,-.15),(0,1,-.35),(-1,-.1,0),(1,-.25,.1),(-.7,.7,-.2),(-.6,-.8,-.3),(.7,.7,-.3),(.2,-.6,-.8)]:
        s=Shot(W,H,o+U(np.array(e,float))*700,o,ortho=ortho);s.draw(v,F,col,light=(-.55,-.45,-.7),n=n)
        for ev,ef,ec in extra: s.draw(ev,ef,ec,ghost=True,alpha=.8)
        ims.append(s.out())
    im=sheet(ims,cols);save(name,im);return im

SUP=['APB','FPBa','FPBb','OP','ADPo','ADPt','DI','ADM','FDMB','ODM','ED','EDM','EI','EPB','EPL','APL','FCR','PL','FCUh','FCUu','ECRL','ECRB','ECUa','ECUb','BR','FDSa','FDSb','FDP','FPL','PTh','PTu','BBl','BBs','brachialis','anconeus','TRl','TRo','TRm','PQ']
class Rays:
    """depth of the first of these bodies under the skin"""
    def __init__(s,names,bones=()):
        P=[];T=[];n=0;s.of=[]
        for i,k in enumerate(names): v,f=mus(k);P.append(v);T.append(f+n);n+=len(v);s.of+=[i]*len(f)
        for j,k in enumerate(bones): v,f=bone(k);P.append(v);T.append(f+n);n+=len(v);s.of+=[len(names)+j]*len(f)
        s.of=np.array(s.of);s.m=trimesh.Trimesh(np.vstack(P),np.vstack(T),process=False)
    def __call__(s,v,n,far=22.):
        o=v+n*2;loc,ir,it=s.m.ray.intersects_location(o,-n,multiple_hits=False);d=np.full(len(v),far);w=np.full(len(v),-1);dd=((o[ir]-loc)*n[ir]).sum(1)-2;d[ir]=np.minimum(dd,far);w[ir]=s.of[it];return d,w
def lines(k,wide=9.,step=2.,gap=2.2):
    """middle points of a tendon: slices along the arm, each parted where there is a gap"""
    p_=cloud(k,90000);z=np.floor(p_[:,2]/step).astype(int);out=[]
    for a in np.unique(z):
        q_=p_[z==a];
        if len(q_)<6: continue
        xx=q_[np.argsort(q_[:,0])];cut=np.where(np.diff(xx[:,0])>gap)[0]+1
        for g in np.split(xx,cut):
            if len(g)<5: continue
            c=np.cov((g-g.mean(0))[:,:2].T);w_=3.5*np.sqrt(max(np.linalg.eigvalsh(c)[-1],0))
            if w_<wide: out.append(np.r_[g.mean(0),w_])
    return np.array(out)
def ridge(v,n,pts,sig=2.0,deep=11.):
    """1 over the middle of a tendon that lies close under the skin, 0 beside it"""
    d,i=cKDTree(pts[:,:3]).query(v,k=5);q_=v[:,None]-pts[i,:3];h=np.einsum('ijk,ik->ij',q_,n);lat=np.sqrt(np.maximum(0,(q_**2).sum(2)-h**2));r=np.exp(-(lat/sig)**2)*(h>0)*(1-smo(deep*.55,deep,h));return r.max(1)
NAIL={1:(15.2,15.5),2:(12.2,12.8),3:(12.8,13.2),4:(12.0,12.6),5:(9.8,10.6)}     # width and length
def nailspace(v,f):
    """place on a finger's nail: across (-1..1), along (0 root .. 1 free edge), height over the nail's own surface"""
    ch=CH[f];s=ch[5];tt,C,Xx,Bb=local(v,ch);w_,l_=NAIL[f];end=s[-1]-1.7;t0=end-l_;q_=v-C
    j=int(round(t0/.5));O=ch[1][j];T_=ch[2][j];X_=ch[3][j];B_=ch[4][j];q2=v-O;a=q2@X_;t=q2@T_;b=q2@B_
    (fw,fk,fp),_,t1=sizes(f,s);kb=float(fk(min(t0,t1)));r=w_*.98
    top=kb+.35-.075*np.maximum(t,0)-.0035*np.maximum(t,0)**2;sag=r-np.sqrt(np.maximum(r*r-np.minimum(np.abs(a),r*.98)**2,0))
    return a/(w_/2),t/l_,b-(top-sag*.92),B_,T_,X_,(np.abs(tt-t0-l_/2)<l_)&(((v-C)*Bb).sum(1)>-2.5)
def nails(v):
    v=v.copy();mask=np.zeros(nv)
    for f in range(1,6):
        a,t,h,B_,T_,X_,near=nailspace(v,f);w_,l_=NAIL[f];near&=(who_==f)
        # the plate: rounded at its root, a little beyond the pulp in front
        ra=np.abs(a);root=.10*(1-np.sqrt(np.maximum(0,1-np.minimum(ra,1)**2)))*-1+.1;edge=np.minimum((1-ra)*w_/2,(t-(.10*ra**2-.02))*l_);front=(1.02-.06*ra**2-t)*l_;inn=np.minimum(edge,front)
        m=smo(-.5,.6,inn)*near*smo(-2.9,-1.5,h)*(1-smo(2.5,4,h));v=v+B_*(-h*m)[:,None];mask=np.maximum(mask,m)
        # the folds around it stand up a little, highest at the sides and root
        g_=np.exp(-((edge+.9)/.85)**2)*near*(front>1.5)*smo(-3.2,-2.0,edge);dn=B_*.42+0*T_;v=v+(dn+np.sign(a)[:,None]*X_*.10)*g_[:,None]
    return v,mask
def outward(v):
    n=normals(v,F);return n*np.sign((n*(v-JS['wrist'][0])).sum(1).mean())
v=V0.copy();who_,_,_=rays(v)
# the pit beside the thumb: the skin between thumb and index is one sheet over the first muscle between the bones
cp=np.array([-320.,-141.,811.]);d_=np.linalg.norm((v-cp)*np.array([1,1,1.]),axis=1);n=outward(v);dors=smo(-.35,.1,n@U(np.array([-.35,.9,.1])))
free=soften((1-smo(9,17,d_))*dors,6);ring_=_b['ring'];dr=cKDTree(v[ring_]).query(v)[0];free=np.maximum(free,(1-smo(5,16,dr))*.985);W_=(1-free)**2*1.0+1e-5;lu=sla.splu((Bi*8+sp.diags(W_)).tocsc());v=np.stack([lu.solve(v[:,i]*W_) for i in range(3)],1)
if __name__!='__main__' or True:
    n=outward(v);deep=Rays(SUP,[k for k in BONE if k!='humerus']);D,wh=deep(v,n)
    palmk=1-smo(6,20,np.where(who_>1,rays(v)[1],-9));palmk*=1-.75*smo(8,20,np.where(who_==1,(v-JS['mcp1'][0])@U(JS['ip1'][0]-JS['mcp1'][0]),-9));fore=np.zeros(nv);fore[nh:]=1;fore=soften(fore,20)          # not on the fingers
    d0=soften(np.minimum(D,14),2);h1=soften(d0,45)-d0;h1=np.clip(h1,-4.5,3.5);v=v+n*((.38+.42*fore)*soften(h1,3)*palmk)[:,None]
    # the ulna's head stands out behind the little finger's side of the wrist, the radius' point on the thumb's side
    for c_,di,am,wd in ((JS['ulnhead'][0],U(np.array([.45,1,.0])),3.2,9.5),(JS['ulnhead'][0]+np.array([-46,9,-3.]),U(np.array([-1,.25,0.])),1.2,8.)):
        n=outward(v);r_=np.linalg.norm((v-c_)-((v-c_)@di)[:,None]*di,axis=1);v=v+n*(am*np.exp(-(r_/wd)**2)*smo(0,.5,n@di)*(((v-c_)@di)>0))[:,None]
    n=outward(v);TB={k:lines(k) for k in ('ED','EDM','EI','EPL','EPB','APL','PL','FCR','FCUh','FCUu','ECRL','ECRB','ECUa','ECUb','FDSa','FDSb')}
    R={k:soften(ridge(v,n,p_,2.1 if k in('ED','EDM','EI') else 2.4),2) for k,p_ in TB.items() if len(p_)}
    amp={'ED':.55,'EDM':.3,'EI':.25,'EPL':.75,'EPB':.55,'APL':.45,'PL':.55,'FCR':.55,'FCUh':.35,'FCUu':.35,'ECRL':.15,'ECRB':.15,'ECUa':.3,'ECUb':.3,'FDSa':.1,'FDSb':.1}
    ten=np.max([R[k]*amp[k] for k in R],0);kn=np.exp(-(np.min([np.linalg.norm(v-JS[f'mcp{f}'][0],axis=1) for f in (4,5)],0)/19)**4);ten=ten*(1-.55*kn);ten=ten*(1-kn)+soften(ten,10)*kn;v=v+n*(ten-soften(ten,40)*.6)[:,None]
    kn2=np.exp(-(np.min([np.linalg.norm(v-(JS[f'mcp{f}'][0]+back*6),axis=1) for f in (3,4,5)],0)/20)**4);v=v+(taubin(v,40)-v)*soften(kn2,4)[:,None];v=taubin(v,3);v,NAILM=nails(v)
    # finger bones lie under skin and a flat tendon, never bare: at least 1.7 mm deep, 1.3 at the last bones
    from cover import lift
    from joints import dense as dense_
    Bp=[];Bw=[]
    for k in ('mc1','mc2','mc3','mc4','mc5')+tuple(f'{a}{f}' for a in('pp','mp','dp') for f in range(1,6) if (a,f)!=('mp',1)): b_=dense_(*bone(k),1500)[0];Bp.append(b_);Bw.append(np.full(len(b_),1.35 if k[:2]=='dp' else 1.8))
    was=v;v,h_=lift(v,np.vstack(Bp),np.concatenate(Bw),outward,soften);print('bones covered: least',h_.min().round(2),'mm; skin lifted by up to',np.linalg.norm(v-was,axis=1).max().round(2))
    NC=np.full((nv,3),9.)
    for f in range(1,6): a_,t_,h_,_,_,_,near_=nailspace(v,f);k_=near_&(who_==f)&(h_>-4.5);NC[k_]=np.stack([a_,t_,h_],1)[k_]
    from straight import straighten
    v,_=straighten(v,_b,JS['wrist'][0],U(JS['wrist'][0]-JS['elbow'][0]),U)
    np.savez('hand_rest.npz',v=v,nail=NAILM,nc=NC,who=who_,**{'r_'+k:R[k] for k in R})
if __name__=='__main__':
    look(v,F,'w1.jpg');c_=np.array([-262.,-110,985]);look(v,F,'w1d.jpg',[(0,-1,0),(0,1,0),(-1,0,0),(1,0,0)],o=c_,ortho=250,H=1000);a=look(v,F,'w1b.jpg',[(-.7,.7,-.2),(-.2,1,-.6),(-1,.1,.0),(.2,-1,-.3)],o=np.array([-300,-165,775.]),ortho=110);b=look(v,F,'w1c.jpg',[(-.5,.75,-.75),(-.75,.6,.1),(.6,.6,-.5),(-.2,-.9,.2)],o=np.array([-325,-180,730.]),ortho=62);save('w1b.jpg',np.vstack([a,b]))

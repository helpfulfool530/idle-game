# the skin laid flat: back of the hand, palm, forearm
from weights import *
from ras import normals
from sub import tris
from scipy.sparse.csgraph import connected_components
import scipy.sparse.linalg as sla
AW_,AH_=5376,2048
b_=np.load('arm_base.npz');nh=int(b_['nhand']);idx=b_['idx'];X=PT[:NS];q=QD;nqh=int((q.max(1)<nh).sum());hq=q[:nqh];fq=q[nqh:]
fn=np.cross(X[hq[:,2]]-X[hq[:,0]],X[hq[:,3]]-X[hq[:,1]]);fn/=np.linalg.norm(fn,axis=1)[:,None];s_=np.sign((fn*(X[hq].mean(1)-W0)).sum(1).mean());fn*=s_
e=np.stack([hq,np.roll(hq,-1,1)],2).reshape(-1,2);k,inv=np.unique(np.sort(e,1),axis=0,return_inverse=True);inv=inv.reshape(-1);o=np.argsort(inv,kind='stable');f_=np.repeat(np.arange(nqh),4)[o];ii=inv[o];same=ii[1:]==ii[:-1];a,b=f_[1:][same],f_[:-1][same];FA=sp.csr_matrix((np.ones(len(a)*2),(np.r_[a,b],np.r_[b,a])),(nqh,nqh));dgf=np.asarray(FA.sum(1)).ravel()
wt=rigid=(SW*np.isin(SI,[IX[n] for n in('mc1','pp1','dp1','mcp1h','ip1h')])).sum(1)[hq].mean(1);cut=U(back*.9+side*.0);g=fn@back+0.10
g=np.where(wt>.5,fn@U(back+back1*.6)+.12,g)
for _ in range(14): g=.5*g+.5*(FA@g)/dgf
lab=(g>0).astype(int)
for v in (0,1):          # each half in one piece
    m=np.where(lab==v)[0];n,c=connected_components(FA[m][:,m]);big=np.argmax(np.bincount(c));lab[m[c!=big]]=1-v
print('faces back',lab.sum(),'palm',(1-lab).sum(),'pieces',[connected_components(FA[np.where(lab==v)[0]][:,np.where(lab==v)[0]])[0] for v in(0,1)])
def flat(Fq,view,upv,its=60):
    """as rigid as possible"""
    vi,t=np.unique(tris(Fq),return_inverse=True);t=t.reshape(-1,3);x=X[vi];right=np.cross(upv,view);p=np.stack([x@right,x@upv],1);n=len(vi)
    A,B,C=x[t[:,0]],x[t[:,1]],x[t[:,2]];l1=np.linalg.norm(B-A,axis=1);e1=(B-A)/l1[:,None];cx=((C-A)*e1).sum(1);cy=np.linalg.norm(C-A-cx[:,None]*e1,axis=1);loc=np.stack([np.zeros((len(t),2)),np.stack([l1,0*l1],1),np.stack([cx,cy],1)],1)
    # which way the triangles turn in the view
    d=(p[t[:,1]]-p[t[:,0]]);d2=(p[t[:,2]]-p[t[:,0]]);sg=np.sign(np.median(d[:,0]*d2[:,1]-d[:,1]*d2[:,0]));loc[:,:,1]*=sg
    cot=np.zeros((len(t),3))
    for i in range(3): u=loc[:,(i+1)%3]-loc[:,i];v=loc[:,(i+2)%3]-loc[:,i];cot[:,i]=(u*v).sum(1)/np.maximum(np.abs(u[:,0]*v[:,1]-u[:,1]*v[:,0]),1e-9)
    cot=np.clip(cot,.05,20);I=[];J=[];V=[]
    for i in range(3): a,b,w=t[:,(i+1)%3],t[:,(i+2)%3],cot[:,i];I+=[a,b,a,b];J+=[b,a,a,b];V+=[-w,-w,w,w]
    L=sp.csc_matrix((np.concatenate(V),(np.concatenate(I),np.concatenate(J))),(n,n))+sp.eye(n)*1e-8;lu=sla.splu(L.tocsc())
    for it in range(its):
        S=np.zeros((len(t),2,2))
        for i in range(3): a,b=(i+1)%3,(i+2)%3;S+=cot[:,i,None,None]*np.einsum('ni,nj->nij',p[t[:,a]]-p[t[:,b]],loc[:,a]-loc[:,b])
        u,_,vt=np.linalg.svd(S);d=np.linalg.det(u@vt);u[:,:,1]*=np.sign(d)[:,None];R_=u@vt;rhs=np.zeros((n,2))
        for i in range(3): a,b=(i+1)%3,(i+2)%3;f=cot[:,i:i+1]*np.einsum('nij,nj->ni',R_,loc[:,a]-loc[:,b]);np.add.at(rhs,t[:,a],f);np.add.at(rhs,t[:,b],-f)
        p=lu.solve(rhs)
    ar=((p[t[:,1]]-p[t[:,0]])[:,0]*(p[t[:,2]]-p[t[:,0]])[:,1]-(p[t[:,1]]-p[t[:,0]])[:,1]*(p[t[:,2]]-p[t[:,0]])[:,0])*sg/(l1*np.abs(cy));print('stretch of area 1..99%',np.percentile(ar,[0,1,50,99,100]).round(2));return vi,p
UVS=np.zeros((0,2));VI=np.zeros(0,int);QV=np.zeros((len(q),4),int);PX=9.6;MARG=18
x0=MARG
for v,view in ((1,-back),(0,back)):
    Fq=hq[lab==v];vi,p=flat(Fq,view,up);best=None
    for a in np.radians(np.arange(-30,31,3)):
        c,s=np.cos(a),np.sin(a);r=p@np.array([[c,-s],[s,c]]);w=np.ptp(r,axis=0)
        if w[1]*PX<AH_-2*MARG and (best is None or w[0]<best[0]): best=(w[0],r)
    if best is None: best=(np.ptp(p[:,0]),p)
    r=best[1];r=(r-r.min(0))*PX;print('chart',v,np.ptp(r,axis=0).round());uv=np.stack([(x0+r[:,0])/AW_,(MARG+r[:,1])/AH_],1);x0+=np.ptp(r[:,0])+MARG*2
    m=np.full(NS,-1);m[vi]=len(VI)+np.arange(len(vi));QV[:nqh][lab==v]=m[Fq];VI=np.r_[VI,vi];UVS=np.vstack([UVS,uv])
# where a half would lie on itself, in the webs between the fingers, those faces get small charts of their own
def cover(faces,uvp,SC=.5):
    """how often each small square is covered, and by which faces"""
    H_,Wd=int(AH_*SC),int(AW_*SC);cnt=np.zeros((H_,Wd),np.int16);own=[]
    for k,f in enumerate(faces):
        for t in (f[[0,1,2]],f[[0,2,3]]):
            q_=uvp[t]*[AW_*SC,AH_*SC];x0_,y0_=np.floor(q_.min(0)).astype(int);x1_,y1_=np.ceil(q_.max(0)).astype(int)+1;X_,Y_=np.meshgrid(np.arange(x0_,x1_)+.5,np.arange(y0_,y1_)+.5);a,b,c=q_;d=(b[0]-a[0])*(c[1]-a[1])-(c[0]-a[0])*(b[1]-a[1])
            if abs(d)<1e-9: continue
            u=((X_-a[0])*(c[1]-a[1])-(c[0]-a[0])*(Y_-a[1]))/d;v_=((b[0]-a[0])*(Y_-a[1])-(X_-a[0])*(b[1]-a[1]))/d;yy,xx=np.where((u>=0)&(v_>=0)&(u+v_<1));yy=yy+y0_;xx=xx+x0_;ok_=(yy>=0)&(yy<H_)&(xx>=0)&(xx<Wd);yy,xx=yy[ok_],xx[ok_];cnt[yy,xx]+=1;own.append((k,yy,xx))
    bad=np.zeros(len(faces),bool)
    for k,yy,xx in own:
        if len(yy) and cnt[yy,xx].max()>1: bad[k]=True
    return cnt,bad
from scipy.ndimage import binary_dilation
SC=.5
fing=np.stack([(SW*np.isin(SI,[IX[n] for n in NAMES if n[-1]==str(f) or n[-2:]==f'{f}h'])).sum(1) for f in range(1,6)],1)[hq].mean(1);fing=np.where(fing.max(1)>.02,fing.argmax(1)+1,0)
cnt,bad=cover(QV[:nqh],UVS);print('faces that lie on others',bad.sum());occ=cnt[:,:int(x0*SC)]>0;occ=binary_dilation(occ,iterations=6);occ[:8]=occ[-8:]=True;occ[:,:8]=True;todo=np.where(bad)[0]
while len(todo):
    hit=todo[cover(QV[todo],UVS)[1]]
    if not len(hit): break
    # the largest patch of one finger's side: it goes, and what lay under it stays
    grp=fing[hit]*10+lab[hit];G_=FA[hit][:,hit].tocoo();k_=grp[G_.row]==grp[G_.col];nc_,c=connected_components(sp.csr_matrix((np.ones(k_.sum()),(G_.row[k_],G_.col[k_])),(len(hit),)*2));size=np.bincount(c);fs=hit[c==size.argmax()]
    view_=-U(fn[fs].mean(0));up_=U(up-view_*(up@view_));vi,p=flat(hq[fs],view_,up_);ang_=[(np.ptp((p@np.array([[np.cos(t),-np.sin(t)],[np.sin(t),np.cos(t)]]))[:,0]),t) for t in np.radians(np.arange(-40,41,4))];t=min(ang_)[1];p=p@np.array([[np.cos(t),-np.sin(t)],[np.sin(t),np.cos(t)]]);r=(p-p.min(0))*PX;w_h=np.ptp(r,axis=0)
    ww,hh_=int(w_h[0]*SC)+3,int(w_h[1]*SC)+3;I=np.pad(np.cumsum(np.cumsum(occ,0),1),((1,0),(1,0)));free=I[hh_:,ww:]-I[:-hh_,ww:]-I[hh_:,:-ww]+I[:-hh_,:-ww]==0;yy,xx=np.where(free);b_=np.argmin(yy*3000+xx) if len(yy) else None;assert b_ is not None,('no room',w_h);occ[max(0,yy[b_]-6):yy[b_]+hh_+6,max(0,xx[b_]-6):xx[b_]+ww+6]=True;at=np.array([xx[b_]+1,yy[b_]+1])/SC
    mp=np.full(NS,-1);mp[vi]=len(VI)+np.arange(len(vi));QV[fs]=mp[hq[fs]];VI=np.r_[VI,vi];UVS=np.vstack([UVS,(at+r)/[AW_,AH_]]);todo=np.setdiff1d(todo,fs);print('  a small chart of',len(fs),'faces of finger',fing[fs[0]],w_h.round(),'px at',at)
print('faces that lie on others now',cover(QV[:nqh],UVS)[1].sum())
used=np.unique(QV[:nqh]);mp=np.full(len(VI),-1);mp[used]=np.arange(len(used));QV[:nqh]=mp[QV[:nqh]];VI=VI[used];UVS=UVS[used]
# the forearm: a sheet, open along the ulna's edge on the palm's side
R_,n=idx.shape;sm=X[idx[10]]@side;pm=X[idx[10]]@-back;c0=int(np.argmin(sm-.5*pm));w_=AW_-x0-MARG;s_=(X[idx]-X[idx[0]].mean(0))@(-FD);s_=(s_-s_.min())/np.ptp(s_);cols=(np.arange(n+1)+c0)%n;ids=idx[:,cols];uvf=np.stack([(x0+s_[:,cols]*w_)/AW_,np.broadcast_to((MARG+np.arange(n+1)/n*(AH_-2*MARG))/AH_,ids.shape)],2);base=len(VI);VI=np.r_[VI,ids.reshape(-1)];UVS=np.vstack([UVS,uvf.reshape(-1,2)]);g_=base+np.arange(R_*(n+1)).reshape(R_,n+1)
where={tuple(sorted(ids[[i,i,i+1,i+1],[j,j+1,j+1,j]])):(i,j) for i in range(R_-1) for j in range(n)}
for k_ in range(nqh,len(q)):
    i,j=where[tuple(sorted(q[k_]))];mp={ids[i,j]:g_[i,j],ids[i,j+1]:g_[i,j+1],ids[i+1,j]:g_[i+1,j],ids[i+1,j+1]:g_[i+1,j+1]};QV[k_]=[mp[a] for a in q[k_]]
print('forearm chart from',x0,'width',round(w_),'px; vertices',len(VI));assert (VI[QV]==q).all();np.savez('uv.npz',vi=VI,uv=UVS,qv=QV,lab=lab)
import cv2
im=np.full((AH_,AW_,3),255,np.uint8)
for f in (UVS[QV]*[AW_,AH_]).astype(np.int32): cv2.polylines(im,[f],True,(130,110,90),1)
cv2.imwrite('uv.png',cv2.resize(im[::-1],(2016,768),interpolation=cv2.INTER_AREA))

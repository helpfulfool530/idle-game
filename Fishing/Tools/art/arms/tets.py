# the flesh between bones and skin as a net of tetrahedra, and from it how much each place of the skin follows each bone
from rig import *
import numba as nb,scipy.sparse as sp,scipy.sparse.linalg as sla,time
from scipy.spatial import cKDTree,Delaunay
from sub import tris
from joints import dense
from ras import normals
D_=np.load('hand_rest.npz');b_=np.load('arm_base.npz');X=D_['v'];Q=b_['q'];F=tris(Q);nskin=len(X);rng=np.random.default_rng(3)
M=trimesh.Trimesh(X,F,process=False)
if M.volume<0: F=F[:,::-1]
N0=normals(X,F)
def thin(p,r,seed=0):
    """keeps points no nearer to each other than r"""
    p=p[np.random.default_rng(seed).permutation(len(p))];t=cKDTree(p);keep=np.ones(len(p),bool)
    for i,l in enumerate(t.query_ball_point(p,r,workers=-1)):
        if keep[i]:
            for j in l:
                if j>i: keep[j]=False
    return p[keep]
if __name__=='__main__':
    t0=time.time()
    # closed skin: a lid over the cut at the elbow
    e=np.stack([Q,np.roll(Q,-1,1)],2).reshape(-1,2);k_,inv,c=np.unique(np.sort(e,1),axis=0,return_inverse=True,return_counts=True);b=e[c[inv.reshape(-1)]==1];lid=X[b[:,0]].mean(0);C=trimesh.Trimesh(np.vstack([X,lid]),np.vstack([F,np.stack([b[:,1],b[:,0],np.full(len(b),nskin)],1)]),process=False);print('closed',C.is_watertight,C.volume/1000,'cm3')
    P=[];OWN=[];solid={}
    for k,own in BONEOF.items():
        v,f=bone(k);m=trimesh.Trimesh(v,f,process=False);solid[k]=m;hand=k not in('humerus','ulna','radius');s,_=dense(v,f,int(m.area*3));s=thin(s,2.0 if hand else 4.5)
        P.append(s);OWN.append(np.full(len(s),IX[own]))
    BP=np.vstack(P);BO=np.concatenate(OWN);tb=cKDTree(BP);k=BP[:,2]<X[:,2].max()-1;BP,BO=BP[k],BO[k];tb=cKDTree(BP);ts=cKDTree(X)
    # points of the flesh: close together under the skin of the hand, wider inside and in the forearm
    lo,hi=X.min(0),X.max(0)
    def cloud(n,box): return box[0]+rng.random((n,3))*(box[1]-box[0])
    zc=W0[2]+45
    def inside(p): return C.ray.contains_points(p) if hasattr(C.ray,'contains_points') else C.contains(p)
    layer=X-N0*1.3;layer=layer[ts.query(layer)[0]>.8];layer=layer[layer[:,2]<zc]
    a=cloud(900000,(lo,np.array([hi[0],hi[1],zc])));a=a[ts.query(a,distance_upper_bound=40,workers=-1)[0]>1.8];a=a[tb.query(a,workers=-1)[0]>1.3];a=a[inside(a)];a=thin(a,2.1)
    a2=cloud(300000,(np.array([lo[0],lo[1],zc]),hi));a2=a2[ts.query(a2,workers=-1)[0]>2.5];a2=a2[tb.query(a2,workers=-1)[0]>2.5];a2=a2[inside(a2)];a2=thin(a2,4.2)
    lt=cKDTree(layer);a=a[lt.query(a,workers=-1)[0]>1.1];layer=thin(layer,.9);layer=layer[tb.query(layer)[0]>.7]
    pts=np.vstack([X,BP,layer,a,a2]);own=np.r_[np.full(nskin,-1),BO,np.full(len(layer)+len(a)+len(a2),-1)];print('points: skin',nskin,'bone',len(BP),'layer',len(layer),'inside',len(a),len(a2),round(time.time()-t0,1))
    # flesh points that lie in a bone belong to it
    free=np.where((own<0)&(np.arange(len(pts))>=nskin))[0]
    for k,o in BONEOF.items():
        m=solid[k];q=pts[free];bx=((q>m.bounds[0]-1)&(q<m.bounds[1]+1)).all(1);i=free[bx]
        if len(i): i=i[m.contains(pts[i])];own[i]=IX[o]
    pts=pts+0;D=Delaunay(pts+rng.normal(0,1e-4,pts.shape));T=D.simplices.astype(np.int64);x=pts[T];dm=np.stack([x[:,1]-x[:,0],x[:,2]-x[:,0],x[:,3]-x[:,0]],2);vol=np.linalg.det(dm)/6;T[vol<0]=T[vol<0][:,[0,2,1,3]];vol=np.abs(vol)
    el=np.max([np.linalg.norm(x[:,i]-x[:,j],axis=1) for i in range(4) for j in range(i)],0);ok=(vol>.0025*el**3)&(el<np.where(x[:,:,2].mean(1)<zc,7,14))&~((own[T]>=0).all(1)&(own[T]==own[T][:,:1]).all(1));T=T[ok];cen=pts[T].mean(1);k=inside(cen);T=T[k]
    # a sliver between two fingers is not flesh: every edge has to stay inside too
    mid=[(pts[T[:,i]]+pts[T[:,j]])/2 for i in range(4) for j in range(i)];d=[ts.query(m_,workers=-1)[0] for m_ in mid];bad=np.zeros(len(T),bool)
    for m_,d_ in zip(mid,d):
        far=d_>.6;ii=np.where(far)[0];ins=inside(m_[ii]);bad[ii[~ins]]=True
    T=T[~bad];x=pts[T];dm=np.stack([x[:,1]-x[:,0],x[:,2]-x[:,0],x[:,3]-x[:,0]],2);vol=np.linalg.det(dm)/6;print('tetrahedra',len(T),'flesh',vol.sum()/1000,'cm3',round(time.time()-t0,1));print('skin places without flesh',nskin-len(np.unique(T[T<nskin])))
    # how much every place follows every bone: heat that flows from the bones through the flesh
    n=len(pts);G=np.linalg.inv(dm);g=np.concatenate([-G.sum(1,keepdims=True),G],1);I=np.repeat(T,4,1).reshape(-1);J_=np.tile(T,(1,4)).reshape(-1);L=sp.csr_matrix(((np.einsum('tik,tjk->tij',g,g)*vol[:,None,None]).reshape(-1),(I,J_)),(n,n));used=np.zeros(n,bool);used[T.reshape(-1)]=True
    fx=(own>=0)&used;fr=(own<0)&used;A=L[fr][:,fr].tocsc();rb=sorted(set(own[own>=0]));B_=np.zeros((n,len(rb)));B_[own>=0]=(own[own>=0][:,None]==np.array(rb)[None]);A=A+sp.diags(1e-3*A.diagonal());ml=sla.splu(A) if A.shape[0]<30000 else None
    rhs=-(L[fr][:,fx]@B_[fx]);dg=sp.diags(1/A.diagonal());from concurrent.futures import ThreadPoolExecutor
    def one(j): return sla.cg(A,rhs[:,j],rtol=1e-5,maxiter=600,M=dg)[0]
    with ThreadPoolExecutor(14) as ex: sol=np.stack(list(ex.map(one,range(len(rb)))),1)
    B_[fr]=np.clip(sol,0,1);B_/=np.maximum(B_.sum(1,keepdims=True),1e-9);np.savez('tets.npz',pts=pts,own=own,T=T,vol=vol,W=B_.astype(np.float32),rb=np.array(rb),used=used,F=F);print('done',round(time.time()-t0,1))

# second step: lies at its due depth over the bones
from fit5 import *
from scipy.spatial import cKDTree
v=np.load('v_tps.npy')
if not(v.shape==p.shape): raise SystemExit
E_=np.unique(np.sort(np.stack([q,np.roll(q,-1,1)],2).reshape(-1,2),1),axis=0);nv=len(v)
def lap(wt=1.0): 
    i=np.repeat(np.arange(len(E_)),2);return sp.csr_matrix((np.tile([1.,-1.],len(E_)),(i,E_.reshape(-1))),(len(E_),nv))
G=lap()
# how much a place follows the scan: the palm and the back of the hand do, the fingers and the thumb beyond its middle bone do not
def seg(p_,a,b): d=b-a;t=np.clip(((p_-a)@d)/(d@d),0,1);return np.linalg.norm(p_-a-t[:,None]*d,axis=1),t
smo=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1))
RAY={f:[JS['wrist'][0] if f in(2,3) else JS['cmc4'][0] if f==4 else JS['cmc5'][0],JS[f'mcp{f}'][0],JS[f'pip{f}'][0],JS[f'dip{f}'][0],TIPS[f]] for f in range(2,6)};RAY[1]=[JS['cmc1'][0],JS['mcp1'][0],JS['ip1'][0],TIPS[1]]
def rays(v):
    """the finger a place belongs to, how far beyond its knuckle it is, and how far from the bone"""
    best=np.full(len(v),1e9);who=np.zeros(len(v),int);t=np.zeros(len(v))
    for f,r in RAY.items():
        for i in range(len(r)-1):
            d,_=seg(v,r[i],r[i+1]);u_=U(r[2]-r[1]);m=d<best;best[m]=d[m];who[m]=f;t[m]=((v-r[1])@u_)[m] if i<2 else 99
    return who,t,best
def follow(v):
    who,t,_=rays(v);k=np.where(who==1,1-smo(-22,6,t),1-smo(-16,12,t));fw=wt('finger2','finger3','finger4','finger5');k*=1-smo(.55,.95,fw)
    A_=sp.csr_matrix((np.ones(len(E_)*2),(np.r_[E_[:,0],E_[:,1]],np.r_[E_[:,1],E_[:,0]])),(nv,nv));dg=np.asarray(A_.sum(1)).ravel()
    for _ in range(60): k=.5*k+.5*(A_@k)/dg
    return k
k=follow(v);views(v,F,'v8a.jpg') if 0 else None
Sv=np.array(S.vertices);St=np.array(S.faces);Sn=normals(Sv,St);from joints import dense
sp_,sn_=dense(Sv,St,400000);tr=cKDTree(sp_)
x=v.copy();fix=(k<.03)
for it in range(26):
    n=normals(x,F);d,i=tr.query(x+n*0.0,k=6);good=np.einsum('ijk,ik->ij',sn_[i],n);j=np.argmin(d+np.where(good>.5,0,60),1);c=sp_[i[np.arange(nv),j]];cn=sn_[i[np.arange(nv),j]];ok=(good[np.arange(nv),j]>.5)&(d[np.arange(nv),j]<14)
    w_=k*ok;al=[60,60,40,40,30,30,25,25,20,20,15,15,12,10][min(it,13)]
    # each place slides on the scan's plane, and neighbours move alike
    D=sp.csr_matrix((cn.reshape(-1)*np.repeat(w_,3)**.5,(np.repeat(np.arange(nv),3),np.arange(nv*3))),(nv,nv*3));r=np.einsum('ij,ij->i',c-x,cn)*w_**.5
    GG=sp.kron(G,sp.eye(3)).tocsr()*np.sqrt(al);pin=sp.diags(np.repeat(np.where(fix,30.,.03),3));A=(D.T@D+GG.T@GG+pin.T@pin).tocsc();rhs=D.T@r
    u=sla.spsolve(A,rhs) if it==-1 else sla.cg(A,rhs,rtol=1e-4,maxiter=400)[0];u=u.reshape(-1,3);x=x+u
    if it%5==0 or it==25: print(it,'step',np.abs(u).max().round(2),'gap to the scan, median and 95%',np.percentile(np.abs(r[w_>.5]),[50,95]).round(2))
np.save('v_fit.npy',x);views(x,F,'v8.jpg')

# four bones for every place of the skin (and of the flesh), with helpers at half the bend and at eighths of the forearm's turn
from rig import *
import scipy.sparse as sp
from scipy.spatial import cKDTree
Z=np.load('tets.npz');PT,OWN,T,VOL,WR,RB,F=[Z[k] for k in ('pts','own','T','vol','W','rb','F')];USED=Z['used'];QD=np.load('arm_base.npz')['q'];NS=len(np.load('hand_rest.npz')['v'])
E_=np.unique(np.sort(np.stack([QD,np.roll(QD,-1,1)],2).reshape(-1,2),1),axis=0);AD=sp.csr_matrix((np.ones(len(E_)*2),(np.r_[E_[:,0],E_[:,1]],np.r_[E_[:,1],E_[:,0]])),(NS,NS));DG=np.asarray(AD.sum(1)).ravel()
def soft(u,n,m=1.0):
    d=DG if u.ndim==1 else DG[:,None]
    for _ in range(n): u=u*(1-.5*m)+.5*m*(AD@u)/d
    return u
smo=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1))
def convert(p,WR,keep=4):
    w=np.zeros((len(p),NB));w[:,RB]=WR;I=IX
    # the forearm
    fo=w[:,I['ulna']]+w[:,I['radius']]+w[:,I['humerus']];r=w[:,I['radius']]/np.maximum(fo,1e-6);s=(p-E0)@FD/np.linalg.norm(W0-E0);hum=fo*(1-smo(-.10,.10,s));fo=fo-hum
    f=.75*np.clip((s-.10)/.84,0,1)+.25*smo(.10,.94,s);f=f+.5*(r-.5)*np.clip(s*(1-s),0,1);nearu=np.exp(-(np.linalg.norm(p-UH,axis=1)/15)**2);f=np.clip(f*(1-.10*nearu),0,1)*8
    w[:,[I['ulna'],I['radius'],I['humerus']]]=0;w[:,I['humerus']]=hum;tw=[I['ulna']]+[I[f'twist{k}'] for k in range(1,8)]+[I['radius']];j=np.minimum(f.astype(int),7);a=f-j;n=np.arange(len(p))
    np.add.at(w,(n,np.array(tw)[j]),fo*(1-a));np.add.at(w,(n,np.array(tw)[j+1]),fo*a)
    def pair(P,C,H): m=np.minimum(w[:,P],w[:,C]);w[:,P]-=m;w[:,C]-=m;w[:,H]+=2*m
    # at the wrist all parts of the forearm that lie there meet the hand half way
    P=w[:,tw].sum(1);C=w[:,[I['hand'],I['mc4'],I['mc5'],I['mc1']]].sum(1);m=np.minimum(P,C)
    for g,t in ((tw,P),([I['hand'],I['mc4'],I['mc5'],I['mc1']],C)): w[:,g]*=(1-m/np.maximum(t,1e-9))[:,None]
    w[:,I['wrist5']]+=2*m
    pair(I['hand'],I['mc1'],I['cmc1h'])
    for f_ in range(2,6): pair(I['hand' if f_<4 else f'mc{f_}'],I[f'pp{f_}'],I[f'mcp{f_}h']);pair(I[f'pp{f_}'],I[f'mp{f_}'],I[f'pip{f_}h']);pair(I[f'mp{f_}'],I[f'dp{f_}'],I[f'dip{f_}h'])
    pair(I['mc1'],I['pp1'],I['mcp1h']);pair(I['pp1'],I['dp1'],I['ip1h'])
    o=np.argsort(-w,1)[:,:keep];v=np.take_along_axis(w,o,1);v/=np.maximum(v.sum(1,keepdims=True),1e-9);return o,v
ws=WR[:NS].copy();bad=~USED[:NS];ok=np.where(~bad)[0];ws[bad]=ws[ok[cKDTree(PT[ok]).query(PT[:NS][bad])[1]]]
ws=soft(ws,6);SI,SW=convert(PT[:NS],ws,4)          # what the game gets
wa=WR.copy();wa[:NS]=ws;AI,AW=convert(PT,wa,6)     # the start of the flesh's search
def skin(q,p=None,I=None,W=None,elbow=0.):
    A,t=fk(q,elbow);p=PT[:NS] if p is None else p;I=SI if I is None else I;W=SW if W is None else W;o=np.zeros_like(p)
    for k in range(I.shape[1]): i=I[:,k];o+=W[:,k:k+1]*(np.einsum('nij,nj->ni',A[i],p)+t[i])
    return o
def blend(q,I,W,elbow=0.):
    A,t=fk(q,elbow);return np.einsum('nk,nkij->nij',W,A[I]),np.einsum('nk,nkj->nj',W,t[I])
def bones(q,elbow=0.,names=None):
    A,t=fk(q,elbow);out=[]
    for k,o in BONEOF.items():
        if names and k not in names: continue
        v,f=bone(k);i=IX[o];out.append((v@A[i].T+t[i],f))
    return out
FIST={**{f'mf{f}':70 for f in range(2,6)},**{f'pf{f}':85 for f in range(2,6)},**{f'df{f}':42 for f in range(2,6)},'c4':6,'c5':14,'tcf':14,'tcs':16,'tcr':8,'tmf':22,'tif':40}
if __name__=='__main__':
    from ras import *
    ims=[]
    for nm,q in (('rest',{}),('fist',FIST),('wrist down',{'wflex':60}),('wrist up',{'wflex':-55}),('to the thumb',{'wdev':25}),('to the little finger',{'wdev':-25}),('half turn',{'pro':80}),('full turn',{'pro':160})):
        v=skin(q);c=np.array([-275,-140,850.]) if nm!='fist' else np.array([-285,-165,810.]);o=170 if nm=='fist' else 260;e=U(np.array([-.45,-.85,.0])) if 'turn' in nm or nm=='fist' else U(np.array([-.8,.55,-.2]));s=Shot(560,680,c+e*700,c,ortho=o);s.draw(v,F,light=(-.55,-.45,-.7));ims.append(s.out())
    save('p1.jpg',sheet(ims,4,['rest','fist','wrist down','wrist up','to thumb','to little','half turn','full turn']))

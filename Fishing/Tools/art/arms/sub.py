# divides a net of quads
import numpy as np
def catmull(p,q,extra=None):
    """one step of Catmull-Clark on quads with open borders. p may hold more columns than 3 (weights): they go the same way"""
    n=len(p);m=len(q);e=np.stack([q,np.roll(q,-1,1)],2).reshape(-1,2);key=np.sort(e,1);u,inv,cnt=np.unique(key,axis=0,return_inverse=True,return_counts=True);inv=inv.reshape(m,4);fp=p[q].mean(1);ne=len(u)
    fs=np.zeros((ne,p.shape[1]));np.add.at(fs,inv.reshape(-1),np.repeat(fp,4,0));mid=(p[u[:,0]]+p[u[:,1]])/2;inner=cnt==2;ep=mid.copy();ep[inner]=(p[u[inner,0]]+p[u[inner,1]]+fs[inner])/4
    F=np.zeros_like(p);nf=np.zeros(n);np.add.at(F,q.reshape(-1),np.repeat(fp,4,0));np.add.at(nf,q.reshape(-1),1);R=np.zeros_like(p);ner=np.zeros(n);[(np.add.at(R,u[:,k],mid),np.add.at(ner,u[:,k],1)) for k in(0,1)]
    nf1=np.maximum(nf,1)[:,None];vp=(F/nf1+2*R/np.maximum(ner,1)[:,None]+(nf1-3)*p)/nf1
    b=u[~inner];bs=np.zeros_like(p);bn=np.zeros(n);[(np.add.at(bs,b[:,k],p[b[:,1-k]]),np.add.at(bn,b[:,k],1)) for k in (0,1)];on=bn>0;vp[on]=p[on]*.75+bs[on]/np.maximum(bn[on],1)[:,None]*.25
    P=np.concatenate([vp,ep,fp]);Q=np.stack([np.stack([q[:,k],n+inv[:,k],np.full(m,0)+n+ne+np.arange(m),n+inv[:,(k-1)%4]],1) for k in range(4)],1).reshape(-1,4);return P,Q
def linear(p,q):
    n=len(p);m=len(q);e=np.stack([q,np.roll(q,-1,1)],2).reshape(-1,2);key=np.sort(e,1);u,inv=np.unique(key,axis=0,return_inverse=True);inv=inv.reshape(m,4);ne=len(u)
    P=np.concatenate([p,(p[u[:,0]]+p[u[:,1]])/2,p[q].mean(1)]);Q=np.stack([np.stack([q[:,k],n+inv[:,k],n+ne+np.arange(m),n+inv[:,(k-1)%4]],1) for k in range(4)],1).reshape(-1,4);return P,Q
def tris(q): return np.concatenate([q[:,[0,1,2]],q[:,[0,2,3]]])

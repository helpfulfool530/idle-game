# where the joints of the fingers turn, found on the bones themselves
import numpy as np
from scipy.optimize import least_squares
from scipy.spatial import cKDTree
from bp import *
from ras import normals
U=lambda a:a/np.linalg.norm(a)
B={k:obj(i) for k,i in BONE.items()}
NB={k:normals(*B[k]) for k in B}
def dense(v,f,n=4000,seed=0):
    r=np.random.default_rng(seed);a=np.linalg.norm(np.cross(v[f[:,1]]-v[f[:,0]],v[f[:,2]]-v[f[:,0]]),axis=1);t=r.choice(len(f),n,p=a/a.sum());u=r.random((n,2));m=u.sum(1)>1;u[m]=1-u[m];N=normals(v,f)
    w=np.stack([1-u.sum(1),u[:,0],u[:,1]],1);p=np.einsum('ij,ijk->ik',w,v[f[t]]);q=np.einsum('ij,ijk->ik',w,N[f[t]]);return p,q/np.maximum(1e-9,np.linalg.norm(q,axis=1))[:,None]
def axis(k):
    v=dense(*B[k])[0];d=np.linalg.svd(v-v.mean(0),full_matrices=False)[2][0];return d if d[2]<0 else -d      # toward the tips
def ends(k):
    v,_=B[k];d=axis(k);t=(v-v.mean(0))@d;return v.mean(0)+d*t.min(),v.mean(0)+d*t.max(),d
PALM=np.array([0,-1,0.])
def hinge(k,rough_axis,R0,zone=1.0):
    """cylinder through the head of a phalanx: centre, axis, radius"""
    p,n=dense(*B[k],9000);d=axis(k);t=(p-p.mean(0))@d;end=t.max();s=(n@d>-.15)&(t>end-2.0*R0*zone);p,n=p[s],n[s];a0=U(rough_axis-d*(rough_axis@d));c0=p.mean(0);c0=c0+d*((end-R0)-(c0-dense(*B[k],9000)[0].mean(0))@d)
    e1=np.cross(a0,d);S=np.abs((p-c0)@a0)<0.42*np.ptp((p-c0)@a0)*1.0;p,n=p[S],n[S]
    def f(q):
        a=U(a0+q[0]*d+q[1]*e1);c=c0+q[2]*d+q[3]*e1;r=p-c;r=r-np.outer(r@a,a);return np.concatenate([np.linalg.norm(r,axis=1)-q[4],[q[0]*8,q[1]*8,(q[4]-R0)*2]])
    s=least_squares(f,[0,0,0,0,R0],loss='soft_l1',f_scale=.35);q=s.x;a=U(a0+q[0]*d+q[1]*e1);c=c0+q[2]*d+q[3]*e1;w=(p-c)@a;c=c+a*(w.max()+w.min())/2;return c,a,q[4],np.median(np.abs(f(q)[:-3]))
def ball(k,R0,zone=1.5,dirs=None,floor=-.05):
    p,n=dense(*B[k],9000);d=axis(k);t=(p-p.mean(0))@d;end=t.max();s=(n@d>floor)&(t>end-zone*R0);p=p[s];c0=p.mean(0)-d*2
    f=lambda q:np.concatenate([np.linalg.norm(p-q[:3],axis=1)-q[3],[(q[3]-R0)*2]]);s=least_squares(f,[*c0,R0],loss='soft_l1',f_scale=.5);return s.x[:3],s.x[3],np.median(np.abs(f(s.x)[:-1]))
J={}
if True:
    for f in range(2,6):
        A={j:axis(f'{b}{f}') for j,b in zip('mpid',('mc','pp','mp','dp'))}
        # rough flexion axis: the fingers are bent a little, so the cross of neighbours tells it; else across the hand
        side=U(np.cross(A['p'],A['i'])) if np.linalg.norm(np.cross(A['p'],A['i']))>.12 else np.array([1,0,0.]);across=np.array([-1,0,0.]);side=side if side@across>0 else -side;side=U(side+across)
        R={2:(7.6,4.6,3.2),3:(7.8,4.8,3.3),4:(7.0,4.4,3.1),5:(6.4,3.8,2.7)}[f]
        c,r,e=ball(f'mc{f}',R[0]);J[f'mcp{f}']=(c,None,r,e);J[f'pip{f}']=hinge(f'pp{f}',side,R[1]);J[f'dip{f}']=hinge(f'mp{f}',side,R[2])
    side1=U(np.cross(axis('mc1'),np.array([0,-1,0.])));
    c,r,e=ball('mc1',7.5);J['mcp1']=(c,None,r,e)
if __name__=='__main__':
    for k,(c,a,r,e) in J.items(): print(k,c.round(1),None if a is None else a.round(2),'r',round(r,1),'err',round(e,2))
    for f in range(1,6):
        L=[f'mc{f}',f'pp{f}']+([f'mp{f}'] if f>1 else [])+[f'dp{f}'];print(f,[round(np.linalg.norm(np.subtract(*ends(k)[:2])),1) for k in L],'angles',[round(float(np.degrees(np.arccos(axis(a)@axis(b)))),1) for a,b in zip(L,L[1:])])

# no bone lies bare: where the skin comes too close over a bone it is lifted, smoothly, by what is missing
import numpy as np
from scipy.spatial import cKDTree
def deep(v,n,P,t,own=None,mates=None):
    """how deep each place lies under the skin: measured against the nearest skin that looks away from it; own=(part of each place, parts of the skin): only skin of its own finger counts"""
    if mates is not None: i=mates;d=np.linalg.norm(v[i]-P[:,None],axis=2)
    else: d,i=t.query(P,k=12)
    w=v[i]-P[:,None];h=np.einsum('nkj,nkj->nk',w,n[i]);c=np.abs(h)/np.maximum(d,1e-6);good=(c>.55)|(d<.7)
    if own is not None: good&=own[1][i]==own[0][:,None]
    e=np.where(good,d,1e9);j=e.argmin(1);a=np.arange(len(P));o=h[a,j];o[e[a,j]>1e8]=9.;o[(o>9)|(o<-3)]=9.;return o,i[a,j]
def lift(v,P,want,normals,soft,rounds=8,near=2.6,keep=None,own=None,mates=None):
    """v: skin; P: places on the bones, want: the least depth of each under the skin (mm); normals(v): outward; soft(x,n): evens a value over the skin"""
    v=v.copy();total=0
    for r in range(rounds):
        n=normals(v);t=cKDTree(v);h,i=deep(v,n,P,t,own,mates);need=np.minimum(want-h,2.5);ok=need>0;i=i[:,None]
        if not ok.any(): break
        q=np.where(ok)[0];u=np.zeros(len(v));L=t.query_ball_point(P[q],near*2.2)
        for a,l in zip(q,L):
            l=np.array(l)
            if len(l): u[l]=np.maximum(u[l],need[a]*np.exp(-(np.linalg.norm(v[l]-v[i[a,0]],axis=1)/near)**2))
        if keep is not None: u*=keep
        u=np.maximum(u*.55,soft(u,3));v+=n*u[:,None]*.9;total=max(total,float(u.max()))
    return v,deep(v,normals(v),P,cKDTree(v),own,mates)[0]

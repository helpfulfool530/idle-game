# tendons under load are straight cords: the forearm's relief is evened along the arm (not across it), between the wrist and where the muscles begin
import numpy as np,sys
def straighten(v,b,W0,FD,U):
    """b: arm_base (rows of the forearm, each a ring of 80 places)"""
    ix=b['idx'][:-1] if b['idx'].shape[0]>b['rows'].shape[0] else b['idx'];v=v.copy();P=v[ix];s=-(P-W0)@FD;m=s.mean(1);c=P.mean(1);o=np.argsort(m);P,ix,m,c=P[o],ix[o],m[o],c[o]
    ref=U(np.cross(FD,[0,1.,0]));r2=np.cross(FD,ref)
    # middle of the arm: a smooth line; each place as angle and distance from it
    from scipy.interpolate import UnivariateSpline
    C=np.stack([UnivariateSpline(m,c[:,k],k=3,s=len(m)*.35)(m) for k in range(3)],1);D=P-C[:,None];a=D@ref;h=D@r2;l=D@FD;th=np.arctan2(h,a);R=np.hypot(a,h);A=np.linspace(-np.pi,np.pi,361)[:-1]
    G=np.stack([np.interp(A,th[i][np.argsort(th[i])],R[i][np.argsort(th[i])],period=2*np.pi) for i in range(len(m))])
    K=np.exp(-((m[:,None]-m[None])/15.)**2/2);K/=K.sum(1)[:,None]
    # what is smooth around the arm stays as it is (the arm's own taper); only the fine relief is evened along it
    F_=np.fft.rfft(G,axis=1);low=F_.copy();low[:,7:]=0;Lw=np.fft.irfft(low,360,axis=1);fine=G-Lw;G2=Lw+K@fine*1.12
    dG=G2-G;w=np.clip((m-14)/22,0,1)*(1-np.clip((m-120)/50,0,1));w=w*w*(3-2*w)
    d=np.stack([np.interp(th[i],A,dG[i],period=2*np.pi) for i in range(len(m))])*w[:,None];q=(D-(l[...,None]*FD))/R[...,None];v[ix]=P+q*d[...,None];return v,float(np.abs(d).max())

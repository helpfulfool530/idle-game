# what the hands hold, by its distance (millimetres; the rod runs along z, up is y; x to the left as seen by the angler is -x). Same numbers as RodView.Handle and BoatView.Oar
import numpy as np
def cyl(p,zs,rs,c=(0,0),axis=2):
    """a turned body along an axis with flat ends"""
    o=[i for i in range(3) if i!=axis];z=p[:,axis];rho=np.hypot(p[:,o[0]]-c[0],p[:,o[1]]-c[1]);r=np.interp(z,zs,rs);sl=np.interp(z,zs,np.gradient(rs,zs)) if len(zs)>1 else 0;dr=(rho-r)/np.sqrt(1+np.clip(sl,-2,2)**2);dz=np.abs(z-(zs[0]+zs[-1])/2)-(zs[-1]-zs[0])/2;return np.where((dr>0)&(dz>0),np.hypot(np.maximum(dr,0),np.maximum(dz,0)),np.maximum(dr,dz))
def tube(p,pts,rs):
    d=np.full(len(p),1e9)
    for a,b,r,s in zip(pts,pts[1:],rs,rs[1:]): a,b=np.array(a,float),np.array(b,float);e=b-a;t=np.clip((p-a)@e/(e@e),0,1);d=np.minimum(d,np.linalg.norm(p-a-t[:,None]*e,axis=1)-(r+(s-r)*t))
    return d
def stem(p):
    """the reel's leg: a blade, thin from side to side, as on a real reel, so that two fingers find room beside it"""
    return np.min([tube(p,[(0,-12,12+d),(0,-45,18+d),(0,-75,30+d*.8)],[3.6,3.3,5.0]) for d in (-6,-2,2,6)],0)
def pole(p): return np.min([cyl(p,[-400,-390,-180,-60],[14,16.5,14.5,14.5]),cyl(p,[85,120,260,275],[14.5,15.5,12.5,9]),cyl(p,[-60.5,85.5],[12.5,12.5]),tube(p,[(0,-12,-35),(0,-12,60)],[5,5])],0)
def rod(p):
    return np.min([cyl(p,[-400,-390,-180,-60],[14,16.5,14.5,14.5]),cyl(p,[85,120,260,275],[14.5,15.5,12.5,9]),cyl(p,[-60.5,85.5],[12.5,12.5]),stem(p),cyl(p,[-22,-12,30,38],[12,23,26,20],c=(0,-85)),tube(p,[(0,-12,-35),(0,-12,60)],[5,5])],0)
def knob(p):
    """the knob of the crank, its middle at the origin; it points along -x, its arm goes up (+y) at x = +16"""
    return np.minimum(cyl(p,[-17,-13,-1,11,14,19],[6.5,9.6,9.2,9.2,7.5,4.0],axis=0),tube(p,[(17.0,44,0),(15.0,0,0)],[4.2,3.6]))
def oar(p): return OAR(p)
def outward(f):
    def g(p,e=.05):
        d=f(p);n=np.stack([(f(p+np.eye(3)[i]*e)-f(p-np.eye(3)[i]*e))/(2*e) for i in range(3)],1);return d,n/np.maximum(np.linalg.norm(n,axis=1),1e-6)[:,None]
    return g
OARZ=[0,4,30,100,155,190,400];OARR=[10,15.5,17.2,16.0,17.2,22.5,24]
def OAR(p): return cyl(p,OARZ,OARR)
def spun(p):
    """the knob with its arm in every place that it comes through while the reel is wound"""
    return np.minimum(cyl(p,[-17,-13,-1,11,14,19],[6.5,9.6,9.2,9.2,7.5,4.0],axis=0),cyl(p,[12.0,20.0],[48,48],axis=0))

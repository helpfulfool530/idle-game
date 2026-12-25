# a small renderer, for looking at the work
import numpy as np,numba as nb,cv2
@nb.njit(cache=True,fastmath=True)
def _r(p,f,W,H,z,tri,ba):
    for k in range(len(f)):
        a,b,c=f[k,0],f[k,1],f[k,2];ax,ay,bx,by,cx,cy=p[a,0],p[a,1],p[b,0],p[b,1],p[c,0],p[c,1]
        d=(bx-ax)*(cy-ay)-(cx-ax)*(by-ay)
        if abs(d)<1e-12: continue
        x0=max(0,int(np.floor(min(ax,bx,cx))));x1=min(W-1,int(np.ceil(max(ax,bx,cx))));y0=max(0,int(np.floor(min(ay,by,cy))));y1=min(H-1,int(np.ceil(max(ay,by,cy))))
        for y in range(y0,y1+1):
            for x in range(x0,x1+1):
                X=x+.5;Y=y+.5;u=((X-ax)*(cy-ay)-(cx-ax)*(Y-ay))/d;v=((bx-ax)*(Y-ay)-(X-ax)*(by-ay))/d
                if u<0 or v<0 or u+v>1: continue
                zz=p[a,2]*(1-u-v)+p[b,2]*u+p[c,2]*v
                if zz<z[y,x]: z[y,x]=zz;tri[y,x]=k;ba[y,x,0]=u;ba[y,x,1]=v
def normals(v,f):
    n=np.zeros_like(v);c=np.cross(v[f[:,1]]-v[f[:,0]],v[f[:,2]]-v[f[:,0]])
    for k in range(3): 
        for a in range(3): n[:,a]+=np.bincount(f[:,k],c[:,a],len(v))
    return n/np.maximum(1e-12,np.linalg.norm(n,axis=1))[:,None]
def view(eye,at,up=(0,0,1)):
    eye,at=np.array(eye,float),np.array(at,float);z=at-eye;z/=np.linalg.norm(z);x=np.cross(z,up);x/=np.linalg.norm(x);y=np.cross(z,x);return eye,np.stack([x,y,z])
class Shot:
    """eye camera; ortho=width in units if given, else fov"""
    def __init__(s,W,H,eye,at,up=(0,0,1),ortho=None,fov=30,ss=2):
        s.W,s.H=W*ss,H*ss;s.ss=ss;s.e,s.R=view(eye,at,up);s.o=ortho;s.f=s.W/2/np.tan(np.radians(fov)/2);s.img=np.ones((s.H,s.W,3))*0.92;s.z=np.full((s.H,s.W),1e9)
    def pro(s,v):
        q=(v-s.e)@s.R.T
        if s.o: k=s.W/s.o;return np.stack([q[:,0]*k+s.W/2,q[:,1]*k+s.H/2,q[:,2]],1)
        return np.stack([q[:,0]/q[:,2]*s.f+s.W/2,q[:,1]/q[:,2]*s.f+s.H/2,q[:,2]],1)
    def draw(s,v,f,col=(.8,.62,.53),alpha=1,flat=False,spec=.15,n=None,ghost=False,light=(-.5,-.6,-.62)):
        v=np.asarray(v,float);f=np.asarray(f);p=s.pro(v);z=np.full((s.H,s.W),1e9);tri=np.full((s.H,s.W),-1,np.int64);ba=np.zeros((s.H,s.W,2));_r(p,f.astype(np.int64),s.W,s.H,z,tri,ba)
        m=(tri>=0)&((z<s.z)|ghost);t=f[tri[m]];b=ba[m];w=np.stack([1-b.sum(1),b[:,0],b[:,1]],1)
        if n is None: n=normals(v,f)
        nn=np.einsum('ij,ijk->ik',w,n[t]) if not flat else np.cross(v[t[:,1]]-v[t[:,0]],v[t[:,2]]-v[t[:,0]])
        nn=nn/np.maximum(1e-9,np.linalg.norm(nn,axis=1))[:,None];q=nn@s.R.T;q=q*np.where(q[:,2:]>0,-1,1);L=np.array(light);L=L/np.linalg.norm(L)
        c=np.array(col) if np.ndim(col)==1 else np.einsum('ij,ijk->ik',w,np.asarray(col)[t])
        d=np.clip(q@L,0,1);h=L+[0,0,-1];h/=np.linalg.norm(h);sp=np.clip(q@h,0,1)**30*spec;sky=.5-.5*q[:,1]
        o=c*(.22+.25*sky+.72*d)[:,None]+sp[:,None]
        if ghost: a=alpha*(.12+.88*(1-np.abs(q[:,2]))**1.5);s.img[m]=s.img[m]*(1-a[:,None])+o*a[:,None]
        elif alpha<1: s.img[m]=s.img[m]*(1-alpha)+o*alpha
        else: s.img[m]=o;s.z[m]=z[m]
        s.last=(tri,ba,m);return s
    def out(s): return (np.clip(cv2.resize(s.img,(s.W//s.ss,s.H//s.ss),interpolation=cv2.INTER_AREA),0,1)*255).astype(np.uint8)
def sheet(ims,cols,names=None):
    h,w=ims[0].shape[:2];rows=(len(ims)+cols-1)//cols;o=np.full((rows*h,cols*w,3),235,np.uint8)
    for i,m in enumerate(ims):
        m=m.copy()
        if names: cv2.putText(m,names[i],(8,22),cv2.FONT_HERSHEY_SIMPLEX,.6,(20,20,20),1,cv2.LINE_AA)
        r,c=divmod(i,cols);o[r*h:r*h+h,c*w:c*w+w]=m
    return o
def save(n,im): cv2.imwrite(n,im[...,::-1],[cv2.IMWRITE_JPEG_QUALITY,88])

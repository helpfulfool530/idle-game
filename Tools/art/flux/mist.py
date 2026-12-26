"""mist.py : lets the river mist of wood_mist_v2 (seed 11) rise over the trunks, so that only crowns, wall and tower stand out of it. Its own mist colour, soft edges, no graphics card. Writes candidates16/wood_mist_v3_s11.png."""
import os,numpy as np,cv2
H=os.path.expanduser("~/AI/workflows/liber_silvae/candidates16/"); a=cv2.imread(H+"wood_mist_v2_s11.png").astype(np.float32); h,w=a.shape[:2]; r=np.random.default_rng(6)
def noise(nx,ny): return cv2.GaussianBlur(cv2.resize(r.normal(size=(ny,nx)).astype(np.float32),(w,h),interpolation=cv2.INTER_CUBIC),(0,0),6)
n=noise(22,16)*0.6+noise(60,40)*0.3; n/=n.std()
x=np.arange(w); line=np.interp(x,[0,60,170,290,410,520,640,820,960,1080,1200,w],[452,448,440,458,466,464,450,438,440,446,448,452]).astype(np.float32)
y=np.arange(h,dtype=np.float32)[:,None]; m=np.clip((y-line[None]+n*9+34)/68,0,1); m=m*m*(3-2*m)
mist=np.median(a[610:740,60:1280].reshape(-1,3),0)
grain=a[610:740,20:1324]-cv2.GaussianBlur(a[610:740,20:1324],(0,0),25); g=np.vstack([grain,grain[::-1]]*4)[:h]; g=np.pad(g,((0,0),(20,20),(0,0)),mode="reflect")
band=noise(7,26); band/=band.std(); shade=np.clip(band,0,2.2)[...,None]*np.array([-9,-10,-11],np.float32)  # long soft drifts, a little cooler and darker
veil=mist+np.array([3,1,-1],np.float32)+g*0.8+shade*0.7
inner=np.zeros((h,w),np.float32); inner[14:752,16:1328]=1; inner=cv2.GaussianBlur(inner,(0,0),1.2)
m=(m*inner)[...,None]; o=a*(1-m)+veil*m
cv2.imwrite(H+"wood_mist_v3_s11.png",np.clip(o,0,255).astype(np.uint8)); cv2.imwrite(os.path.dirname(os.path.abspath(__file__))+"/mist11.jpg",np.clip(o,0,255).astype(np.uint8),[1,88])

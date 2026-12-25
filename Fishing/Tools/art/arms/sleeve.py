# the sleeve, rolled up to just below the elbow: a shirt's cloth over the arm, its turned-up band of three layers, and the folds that it throws at the elbow
from weights import *
from ras import *
import trimesh
from scipy.spatial import cKDTree
SKIN=PT[:NS];T3=F[F.max(1)<NS];mesh=trimesh.Trimesh(SKIN,T3,process=False);tree=cKDTree(SKIN)
A_=U(E0-SH);B_=FD                                                  # the ways of the upper arm and of the forearm
def way(s,soft=45):
    """a place on the middle line of the arm, s from the elbow, positive toward the hand"""
    on=lambda q:E0+np.where(np.asarray(q)[:,None]<0,A_*np.asarray(q)[:,None],B_*np.asarray(q)[:,None]);s=np.atleast_1d(np.asarray(s,float));return np.mean([on(s+soft*k) for k in np.linspace(-1,1,9)],0)
AR=112;th=np.arange(AR)*2*np.pi/AR
G=np.arange(-300,75,2.5);c=way(G);d=np.gradient(c,axis=0);d/=np.linalg.norm(d,axis=1)[:,None];u=np.cross(d,np.array([0,1.,0]));u/=np.linalg.norm(u,axis=1)[:,None];v=np.cross(d,u)
rays=(u[:,None]*np.cos(th)[None,:,None]+v[:,None]*np.sin(th)[None,:,None])
# how far the skin is from the middle line all around; above the scan the upper arm goes on as it would
R0=np.full((len(G),AR),np.nan);I=np.where((c[:,2]<SKIN[:,2].max()-6))[0]
o=np.repeat(c[I],AR,0);r=rays[I].reshape(-1,3);loc,ir,_=mesh.ray.intersects_location(o,r,multiple_hits=False);dist=np.full(len(o),np.nan);dist[ir]=np.linalg.norm(loc-o[ir],axis=1);R0[I]=dist.reshape(-1,AR)
from scipy.ndimage import gaussian_filter
for i in I: x=R0[i];b=np.isnan(x);x[b]=np.interp(th[b],th[~b],x[~b],period=2*np.pi) if (~b).sum()>AR/2 else np.nan
good=[i for i in I if not np.isnan(R0[i]).any() and G[i]>-24];first=good[0]
up_=np.array([1+.05*np.cos(2*a) for a in th])*50.0
for i in range(first): t=np.clip((G[first]-G[i])/70,0,1);t=t*t*(3-2*t);R0[i]=R0[first]*(1-t)+up_*t
R0=gaussian_filter(R0,(2.0,2.0),mode=('nearest','wrap'))
def radius(s,j):  # skin's radius at s, column j (both arrays)
    i=np.clip((np.asarray(s)-G[0])/2.5,0,len(G)-1.001);k=i.astype(int);f=i-k;return R0[k,j]*(1-f)+R0[k+1,j]*f
rng=np.random.default_rng(5)
def noise(s,a,fs,fa,seed,n=26):
    """soft folds: waves of many directions that close around the arm"""
    g=np.random.default_rng(seed);z=np.zeros(np.broadcast(s,a).shape)
    for _ in range(n): k=g.integers(-fa,fa+1);w=g.normal(0,fs);z=z+np.cos(k*a+w*s+g.uniform(0,6.28))*g.uniform(.5,1)
    return z/np.sqrt(n/2)
HEM=47.0;BAND=52.0
def ridge(x): return 1-np.abs(x)*1.25                                  # sharp on top, wide below: how cloth folds
prof=[]                                                               # (s, how far off the skin, how loose, shade, which layer)
for s in np.arange(-296,HEM-BAND+9,3.4): prof.append((s,None,1,1,0))
n0=len(prof)
def band(s0,s1,h0,h1,seed,shade=1):
    k=[];e=3.0
    k+=[(s0+3.0,h0-1.6,0,.42,seed),(s0+.6,h0+.2,0,.6,seed),(s0-.2,(h0+h1)/2,0,.8,seed),(s0+.5,h1-.9,0,.97,seed),(s0+1.8,h1-.1,0,1.04,seed)]
    k+=[(s,h1,1,1,seed) for s in np.arange(s0+4,s1-4.5,2.8)]
    k+=[(s1-3.2,h1,0,1.03,seed),(s1-1.3,h1-.5,0,1.0,seed),(s1-.1,h1-1.9,0,.92,seed),(s1+.2,h1-3.4,0,.75,seed),(s1-.6,h0+.3,0,.5,seed),(s1-3,h0-.8,0,.36,seed)]
    return k
P=[];SHD=[];UVs=[];Tq=[];LAY=[]
def surface(prof,seed):
    row0=sum(len(p) for p in P)//1
    S=np.array([p[0] for p in prof])[:,None]*np.ones(AR);A=np.ones(len(prof))[:,None]*th[None];J=np.ones(len(prof),int)[:,None]*np.arange(AR)[None]
    if seed==0:
        near=np.exp(-((S+38)/62)**2);f=ridge(noise(S*1.0,A,.075,4,3));g=ridge(noise(S,A,.032,3,9));off=3.4+1.6*noise(S,A,.02,2,4)*.5+near*(3.6*np.clip(f+.1,-1.2,1)+2.2*np.clip(g,-1,1))+(1-near)*(1.6*np.clip(g,-1,1)+.8*np.clip(f,-1,1));off=np.maximum(off,2.2);sh=.86+.13*np.clip(f,-1.2,1)*np.maximum(near,.35)+.05*g
        end=np.clip((S-(HEM-BAND-2))/9,0,1);off=off*(1-end)+2.6*end;sh=sh*(1-.45*np.clip((S-(HEM-BAND-9))/8,0,1))
    else:
        base=np.array([p[1] for p in prof])[:,None];lo=np.array([p[2] for p in prof])[:,None];tilt=2.6*np.cos(A-1.1-seed)+1.5*np.cos(2*A+seed*2)+.6*np.cos(5*A+seed);S=S+tilt;k=noise(S,A,.05,3,20+seed);q=ridge(noise(S,A,.11,6,30+seed));puff=np.sin(np.clip((S-S[0:1])/(S[-1:]-S[0:1]+1e-6),0,1)*np.pi);off=base+(.75*k+.75*np.clip(q,-1,1))*(.45+.55*puff)*(base>1.4)+.55*puff*lo;sh=np.array([p[3] for p in prof])[:,None]*(1+.07*np.clip(q,-1,1)+.03*k)
    r=radius(S,J)+off;C=way(S.reshape(-1)).reshape(S.shape+(3,));i=np.clip((S-G[0])/2.5,0,len(G)-1.001);k=i.astype(int);f=(i-k)[...,None];ray=rays[k,J]*(1-f)+rays[k+1,J]*f;P.append((C+ray*r[...,None]).reshape(-1,3));SHD.append(np.clip(sh,.25,1.15).reshape(-1));m=len(prof)
    UVs.append(np.stack([A/(2*np.pi)*7,S/45+seed*.37],-1).reshape(-1,2))
    for a in range(m-1): j=np.arange(AR);b=(j+1)%AR;Tq.append(np.stack([row0+a*AR+j,row0+a*AR+b,row0+(a+1)*AR+b,row0+(a+1)*AR+j],1))
    LAY.extend([seed]*(m*AR))
surface(prof,0)
surface(band(HEM-BAND-7,HEM-7,1.6,4.6,1),1)       # the layer beneath, of which only an edge is seen
surface(band(HEM-BAND,HEM,2.2,8.0,2),2)
V=np.vstack(P);Q=np.vstack(Tq);UV=np.vstack(UVs);SHD=np.concatenate(SHD)
# the seam of the picture: the last column once more
n=len(V);t=Tq;j=Q%AR;wrap=(np.abs(j[:,0]-j[:,1])>1);extra={};V2=list(V);U2=list(UV);S2=list(SHD);L2=list(LAY);Q=Q.copy()
for q in np.where(wrap)[0]:
    for k in (1,2):
        a=Q[q,k]
        if a not in extra: extra[a]=len(V2);V2.append(V[a]);U2.append(UV[a]+[7,0]);S2.append(SHD[a]);L2.append(LAY[a])
        Q[q,k]=extra[a]
V=np.array(V2);UV=np.array(U2);SHD=np.array(S2);SAME=np.arange(len(V));
for a,b in extra.items(): SAME[b]=a
# it moves with the skin beneath it, and above that with the upper arm
D,I=tree.query(V,k=12);w=1/(D+4.0);w/=w.sum(1)[:,None];full=np.zeros((len(V),NB))
for k in range(12):
    for m in range(4): np.add.at(full,(np.arange(len(V)),SI[I[:,k],m]),w[:,k]*SW[I[:,k],m])
over=np.clip((V[:,2]-(SKIN[:,2].max()-14))/26,0,1)[:,None];full*=1-over;full[:,IX['humerus']]+=over[:,0]
ix=np.argsort(-full,1)[:,:4];ww=np.take_along_axis(full,ix,1);ww/=ww.sum(1)[:,None]
n=normals(V,np.vstack([Q[:,[0,1,2]],Q[:,[0,2,3]]]))
for a,b in extra.items(): n[a]=n[b]=U(n[a]+n[b])
if (n*(V-way(np.zeros(1)))).sum(1).mean()<0: n=-n
np.savez('sleeve.npz',v=V,q=Q,uv=UV,shade=SHD,ix=ix,w=ww,n=n,same=SAME)
print(len(V),'corners',len(Q),'squares; over the skin by',(radius(np.zeros(AR),np.arange(AR))).mean().round(1))
if __name__=='__main__':
    from holds import HOLDS
    import json;Hs=json.load(open('holds.json'));ims=[]
    for q,e in (({},0),(Hs['seat']['q']|{'pro':60},60),(Hs['seat']['q']|{'pro':90},95)):
        A,t=fk(q,e)
        def sk(p,i,w):
            o=np.zeros_like(p)
            for k in range(4): o+=w[:,k:k+1]*(np.einsum('nij,nj->ni',A[i[:,k]],p)+t[i[:,k]])
            return o
        a=sk(SKIN,SI,SW);b=sk(V,ix,ww);T_=np.vstack([Q[:,[0,1,2]],Q[:,[0,2,3]]]);m=A[1]@(W0-E0)+t[1]-E0;m=sk(SKIN[:1],SI[:1]*0+1,SW[:1])[0]
        ctr=E0+U(A[1]@FD)*60
        for eye in ((-1,-.7,.5),(.9,-.9,.3),(.1,1,.6)): s=Shot(560,560,ctr+U(np.array(eye))*900,ctr,up=(0,0,1),ortho=330);s.draw(a,T3);s.draw(b,T_,col=np.array([.36,.39,.28])*SHD[:,None],spec=.03);ims.append(s.out())
    save('sl.jpg',sheet(ims,3))

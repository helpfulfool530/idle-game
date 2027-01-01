# the skin's colour, its relief finer than the mesh, and how it shines: painted in the hand's own places (millimetres on the skin), so that no seam shows between the three charts
import sys,time,cv2,numba as nb
from weights import *
from ras import normals
import trimesh
from scipy.spatial import cKDTree
T0=time.time();say=lambda *a:print(f'{time.time()-T0:5.1f}s',*a,flush=True)
AW_,AH_=5376,2048;DOWN=int(sys.argv[1]) if len(sys.argv)>1 else 1;AW_//=DOWN;AH_//=DOWN;PX=9.6/DOWN
Uv=np.load('uv.npz');vi,uv,qv=Uv['vi'],Uv['uv'],Uv['qv'];Hr=np.load('hand_rest.npz');X=PT[:NS];nh=int(np.load('arm_base.npz')['nhand']);TR=np.vstack([QD[:,[0,1,2]],QD[:,[0,2,3]]]);N=normals(X,TR);N*=np.sign((N*(X-W0)).sum(1).mean())
smo=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((np.asarray(x,np.float32)-a)/(b-a),0,1))
g2=lambda x:np.exp(-np.asarray(x)**2)
# ---- what each place of the mesh knows ----
hs,hu,hb=(X-W0)@side,(X-W0)@up,(X-W0)@back
CH={}
for f in range(1,6):
    J=[JS[f'mcp{f}'][0],JS[f'pip{f}'][0] if f>1 else JS['ip1'][0]]+([JS[f'dip{f}'][0]] if f>1 else [])+[np.array(TIPS[f])];CH[f]=np.array(J)
who=np.zeros(NS,int);S_=np.zeros(NS);TH=np.zeros(NS);LAT=np.zeros(NS);R_=np.zeros(NS)
def rig_(names): return (SW*np.isin(SI,[IX[n] for n in names if n in IX])).sum(1)
W_=np.stack([rig_([f'pp{f}',f'mp{f}',f'dp{f}',f'mcp{f}h',f'pip{f}h',f'dip{f}h']+(['ip1h'] if f==1 else [])) for f in range(1,6)],1);who=np.where(W_.max(1)>.35,W_.argmax(1)+1,0)
for f in range(1,6):
    m=who==f;p=X[m];J=CH[f];ax=AX['ip1'] if f==1 else AX[f'pip{f}'];best=np.full(m.sum(),1e9);s0=0;sv=np.zeros(m.sum());th=sv.copy();la=sv.copy();rr=sv.copy()
    for k in range(len(J)-1):
        d=J[k+1]-J[k];L=np.linalg.norm(d);d/=L;t=(p-J[k])@d;tc=np.clip(t,0 if k else -30,L if k<len(J)-2 else L+20);c=J[k]+tc[:,None]*d;o=p-c;D=np.linalg.norm(o,axis=1);b=np.cross(ax,d);b=b if b@(back if f>1 else back1)>0 else -b;l=np.cross(b,d);u=D<best;best[u]=D[u];sv[u]=(s0+tc)[u];th[u]=np.degrees(np.arctan2(o@l,o@b))[u];la[u]=(o@l)[u];rr[u]=D[u];s0+=L
    S_[m]=sv;TH[m]=th;LAT[m]=la;R_[m]=rr
SEG={f:np.r_[0,np.cumsum(np.linalg.norm(np.diff(CH[f],axis=0),axis=1))] for f in CH};say('finger lengths',{f:SEG[f].round(1).tolist() for f in SEG})
fore=smo(8,-14,hu)*0+smo(0,1,(np.arange(NS)>=nh)*1.);up_f=-(X-W0)@FD                                                  # how far up the forearm
rad_=(X-W0)-((X-W0)@FD)[:,None]*FD
pal=-(N@back);pal[who==1]=-(N[who==1]@back1)
for f in range(2,6): m=who==f;pal[m]=-np.cos(np.radians(TH[m]))
m=who==1;pal[m]=-np.cos(np.radians(TH[m]))
A_=sp.csr_matrix((np.ones(QD.size*2),(np.r_[QD.ravel(),np.roll(QD,-1,1).ravel()],np.r_[np.roll(QD,-1,1).ravel(),QD.ravel()])),(NS,NS));dg=np.asarray(A_.sum(1)).ravel()
def soft(x,n):
    for _ in range(n): x=.5*x+.5*(A_@x)/dg
    return x
palm=soft(pal,6)                                           # 1 palm, -1 back of the hand
mesh=trimesh.Trimesh(X,TR,process=False);loc,ir,_=mesh.ray.intersects_location(X-N*1.0,-N,multiple_hits=False);thick=np.full(NS,40.);thick[ir]=np.minimum(40,np.linalg.norm(loc-X[ir],axis=1));thick=soft(thick,4)
# hollows and crests of the mesh itself, for shade in the folds
lap=soft(((A_@X)/dg[:,None]-X)@np.eye(3)[0]*0+(((A_@X)/dg[:,None]-X)*N).sum(1),2);curv=np.clip(lap*4,-1,1)
# Where a place lies on its finger's nail: across (-1..1), along (0 root .. 1 free edge), and how far over or under the nail's own bend. Taken from the places on the nail itself and
# carried on past its rim, so that the rim can be drawn as a line of its own and does not follow the corners of the mesh.
NAIL=np.array([[1,1],[15.2,15.5],[12.2,12.8],[12.8,13.2],[12.0,12.6],[9.8,10.6]]);NC=np.full((NS,3),9.);NC[:,2]=-99
for f in range(1,6):
    k=(who==f)&(np.abs(Hr['nc'][:NS,0])<1.2)&(np.abs(Hr['nc'][:NS,1]-.5)<.7)&(np.abs(Hr['nc'][:NS,2])<1.2);A=np.c_[X[k]-X[k].mean(0),np.ones(k.sum())];q=(who==f)&(np.linalg.norm(X-X[k].mean(0),axis=1)<17);Aq=np.c_[X[q]-X[k].mean(0),np.ones(q.sum())];ca=np.linalg.lstsq(A,Hr['nc'][:NS][k,:2],rcond=None)[0];at=Aq@ca
    B=np.cross(ca[:3,0],ca[:3,1]);B/=np.linalg.norm(B);B*=np.sign((N[k]@B).mean());form=lambda u:np.c_[np.ones(len(u)),u[:,0]**2,u[:,1],u[:,1]**2];ch=np.linalg.lstsq(form(A@ca),A[:,:3]@B,rcond=None)[0];u=np.clip(at,[-1.3,-.3],[1.3,1.3]);NC[q]=np.c_[at,Aq[:,:3]@B-form(u)@ch]
F_=np.stack([X[:,0],X[:,1],X[:,2],N[:,0],N[:,1],N[:,2],S_,TH*0+LAT,R_,palm,thick,curv,hs,hu,hb,up_f,NC[:,0],NC[:,1],NC[:,2],Hr['nail']],1).astype(np.float32)
NM=['x','y','z','nx','ny','nz','s','lat','r','palm','thick','curv','hs','hu','hb','upf','na','nt','nh','nail']
@nb.njit(parallel=True,fastmath=True,cache=True)
def raster(p,f,F,W,H,out,own,who,Fv):
    B=64
    for by in nb.prange((H+B-1)//B):
        y0b=by*B;y1b=min(H,y0b+B)
        for k in range(len(f)):
            a,b,c=f[k,0],f[k,1],f[k,2];ax,ay,bx,by_,cx,cy=p[a,0],p[a,1],p[b,0],p[b,1],p[c,0],p[c,1];lo=min(ay,by_,cy);hi=max(ay,by_,cy)
            if hi<y0b-1 or lo>y1b+1: continue
            d=(bx-ax)*(cy-ay)-(cx-ax)*(by_-ay)
            if abs(d)<1e-12: continue
            for y in range(max(y0b,int(np.floor(lo-.5))),min(y1b,int(np.ceil(hi+.5))+1)):
                for x in range(max(0,int(np.floor(min(ax,bx,cx)-.5))),min(W,int(np.ceil(max(ax,bx,cx)+.5))+1)):
                    X=x+.5;Y=y+.5;u=((X-ax)*(cy-ay)-(cx-ax)*(Y-ay))/d;v=((bx-ax)*(Y-ay)-(X-ax)*(by_-ay))/d;w=1-u-v
                    if u<-1e-4 or v<-1e-4 or w<-1e-4: continue
                    i,j,l=F[k,0],F[k,1],F[k,2]
                    for q in range(Fv.shape[1]): out[y,x,q]=Fv[i,q]*w+Fv[j,q]*u+Fv[l,q]*v
                    own[y,x]=who[i] if w>=u and w>=v else (who[j] if u>=v else who[l])
tq=np.vstack([qv[:,[0,1,2]],qv[:,[0,2,3]]]);pp=uv*[AW_,AH_];M=np.zeros((AH_,AW_,len(NM)),np.float32);own=np.full((AH_,AW_),255,np.uint8);raster(pp,tq.astype(np.int64),vi[tq].astype(np.int64),AW_,AH_,M,own,who.astype(np.int64),F_);IN=own<255;say('laid out',M.shape,f'{IN.mean():.0%} used')
ii=np.where(IN);Q={n:M[...,k][ii] for k,n in enumerate(NM)};del M;P=np.stack([Q['x'],Q['y'],Q['z']],1);NN=np.stack([Q['nx'],Q['ny'],Q['nz']],1);w=own[ii];nT=len(P)
# ---- noise in space ----
@nb.njit(fastmath=True)
def h3(i,j,k,s):
    n=(i*374761393+j*668265263+k*2147483647+s*1274126177)&0xffffffff;n=((n^(n>>13))*1274126177)&0xffffffff;n=((n^(n>>16))*2246822519)&0xffffffff;return ((n^(n>>15))&0xffffff)/16777216.0
@nb.njit(parallel=True,fastmath=True)
def noise(P,f,s,oct):
    o=np.zeros(len(P),np.float32)
    for n in nb.prange(len(P)):
        a=1.0;t=0.0;g=f;tot=0.
        for k in range(oct):
            x,y,z=P[n,0]*g+91.7*k,P[n,1]*g-37.1*k,P[n,2]*g+11.3*k;i,j,l=int(np.floor(x)),int(np.floor(y)),int(np.floor(z));u,v,w=x-i,y-j,z-l;u=u*u*(3-2*u);v=v*v*(3-2*v);w=w*w*(3-2*w)
            c=0.
            for a1 in range(2):
                for b1 in range(2):
                    for c1 in range(2): c+=h3(i+a1,j+b1,l+c1,s+k)*(u if a1 else 1-u)*(v if b1 else 1-v)*(w if c1 else 1-w)
            t+=a*(c*2-1);tot+=a;a*=.5;g*=2.03
        o[n]=t/tot
    return o
@nb.njit(parallel=True,fastmath=True)
def cells(P,f,s):
    """how near the edge between two cells is, and a number of the cell"""
    e=np.zeros(len(P),np.float32);c=np.zeros(len(P),np.float32);m=np.zeros(len(P),np.float32)
    for n in nb.prange(len(P)):
        x,y,z=P[n,0]*f,P[n,1]*f,P[n,2]*f;i,j,l=int(np.floor(x)),int(np.floor(y)),int(np.floor(z));d1=9.;d2=9.;b=0.
        for a1 in range(-1,2):
            for b1 in range(-1,2):
                for c1 in range(-1,2):
                    I,J,L=i+a1,j+b1,l+c1;dx=I+h3(I,J,L,s)-x;dy=J+h3(I,J,L,s+1)-y;dz=L+h3(I,J,L,s+2)-z;d=np.sqrt(dx*dx+dy*dy+dz*dz)
                    if d<d1: d2=d1;d1=d;b=h3(I,J,L,s+3)
                    elif d<d2: d2=d
        e[n]=d2-d1;c[n]=b;m[n]=d1
    return e,c,m
# ---- lines drawn on the skin ----
sub=np.arange(0,nT,max(1,int((PX/4.8)**2)));Ps,Ns=P[sub],NN[sub];ALL=cKDTree(Ps);FACE={}
def on(pts,step=.45,wob=0.,seed=0,face=None,flat=False):
    """a smooth line through places near the skin, laid onto the skin itself; flat: the places count as seen from in front of that face"""
    from scipy.interpolate import CubicSpline
    pts=np.array(pts,float);t=np.r_[0,np.cumsum(np.linalg.norm(np.diff(pts,axis=0),axis=1))];g=np.arange(0,t[-1],step);c=CubicSpline(t,pts)(g) if len(pts)>2 else pts[0]+(pts[1]-pts[0])*(g/t[-1])[:,None]
    if wob: r=np.random.default_rng(seed);k=max(4,int(t[-1]/11));z=CubicSpline(np.linspace(0,t[-1],k),r.normal(0,wob,(k,3)))(g);c=c+z
    if face is None: return Ps[ALL.query(c)[1]]
    key=tuple(np.round(face,3));u_=U(np.cross(face,FD));v_=np.cross(face,u_)
    if key not in FACE: ix=np.where(Ns@face>.12)[0];FACE[key]=(ix,cKDTree(np.stack([Ps[ix]@u_,Ps[ix]@v_],1)))
    ix,tr=FACE[key];o=Ps[ix[tr.query(np.stack([c@u_,c@v_],1))[1]]];
    g=np.r_[0,np.cumsum(np.linalg.norm(np.diff(o,axis=0),axis=1))]+np.arange(len(o))*1e-6;q=np.arange(0,g[-1],step);return Ps[ALL.query(np.stack([np.interp(q,g,o[:,k]) for k in range(3)],1))[1]]
def even(c,v=None,turns=14,fine=3):
    """takes the steps out of a line that was laid from place to place, and sets its points closer"""
    c=c.copy()
    for _ in range(turns): c[1:-1]=.25*c[:-2]+.5*c[1:-1]+.25*c[2:]
    q=np.linspace(0,len(c)-1,(len(c)-1)*fine+1);f=lambda a:np.interp(q,np.arange(len(c)),a);return np.stack([f(c[:,k]) for k in range(3)],1),None if v is None else f(v)
def H(a,b,z=0.): return W0+side*a+up*b+back*z
def far(lines,within,vals=None):
    """for every place of the picture: how far the nearest of these lines is, and a value that the line has there"""
    p=np.vstack(lines);v=np.concatenate(vals) if vals is not None else None;d=np.full(nT,99.,np.float32);o=np.zeros(nT,np.float32);lo,hi=p.min(0)-within,p.max(0)+within;m=np.where(((P>lo)&(P<hi)).all(1))[0];t,i=cKDTree(p).query(P[m],distance_upper_bound=within,workers=-1);k=i<len(p);d[m[k]]=t[k]
    if v is not None: o[m[k]]=v[i[k]]
    return d,o
taper=lambda n,a=.2:np.minimum(1,np.minimum(np.arange(n)+1,n-np.arange(n))/max(1,n*a))
mc={f:((JS[f'mcp{f}'][0]-W0)@side,(JS[f'mcp{f}'][0]-W0)@up) for f in range(2,6)}
val=lambda a,b,q=.5:mc[a][0]*(1-q)+mc[b][0]*q
VE=[];VR=[]                                              # veins and their half width
def vein(p,r,wob=.9,face=back): c=on(p,wob=wob,seed=len(VE)+3,face=face);VE.append(c);n=len(c);VR.append((r if np.ndim(r)==0 else np.interp(np.linspace(0,1,n),np.linspace(0,1,len(r)),r))*np.ones(n))
vein([H(val(2,3),89),H(val(2,3)-1,72),H(17,56),H(15,42),H(20,28),H(26,14),H(25,2)],[.9,1.3,1.5,1.7,1.8,1.7])
vein([H(val(3,4),86),H(val(3,4)+1,70),H(1,55),H(3,42),H(9,31),H(17,24)],[.9,1.3,1.6,1.6,1.5])
vein([H(val(4,5),82),H(val(4,5),66),H(-15,52),H(-9,43),H(3,42)],[.9,1.3,1.5,1.4])
vein([H(-15,52),H(-19,38),H(-22,24),H(-25,8),H(-26,-8)],[1.2,1.6,1.7,1.7])
vein([H(-36,72),H(-33,56),H(-28,42),H(-22,28)],[.8,1.2,1.4])
vein([H(38,70),H(33,52),H(28,36),H(26,20)],[.8,1.2,1.3]);vein([H(17,56),H(8,60),H(1,55)],[.9,1.0]);vein([H(52,42),H(43,28),H(34,15),H(29,2)],[.9,1.3,1.5],face=U(back+side))
elb=lambda s,ang,r=60.:W0-FD*s+(np.cos(np.radians(ang))*-back+np.sin(np.radians(ang))*side)*r        # up the forearm; 0 its palm side, 90 the thumb's side, 180 its back
def fv(pts,r,wob=1.6):
    # laid from outside onto the forearm: where the ray to its middle meets the skin
    out=[]
    for s,a in pts:
        c=W0-FD*s;d=U(np.cos(np.radians(a))*-back+np.sin(np.radians(a))*side);k=np.where(np.abs(-(X-W0)@FD-s)<6)[0];o=X[k]-c;o=o-(o@FD)[:,None]*FD;j=k[np.argmax((o@d)/np.linalg.norm(o,axis=1))];out.append(X[j])
    c=on(out,wob=wob,seed=len(VE)+3);VE.append(c);n=len(c);VR.append(np.interp(np.linspace(0,1,n),np.linspace(0,1,len(r)),r))
fv([(2,128),(22,122),(48,112),(80,100),(115,86),(150,70),(190,52),(235,34)],[1.7,1.8,1.9,2.0,2.1,2.1]);fv([(4,215),(30,222),(62,235),(100,250),(140,262),(185,-80),(235,-62)],[1.6,1.7,1.7,1.8,1.9])
fv([(8,8),(34,2),(66,-6),(104,-2),(142,10),(180,22),(214,34)],[.8,1.1,1.3,1.5,1.7]);fv([(80,100),(104,66),(136,42),(170,26)],[1.1,1.3,1.4]);fv([(66,-6),(96,-34),(132,-52),(176,-66)],[.9,1.2,1.4]);fv([(48,112),(74,140),(110,152),(150,150)],[1.2,1.2,.8]);fv([(18,64),(52,58),(90,62),(115,86)],[.7,1.0,1.3])
say(len(VE),'veins')
VF=[]
for k,c in enumerate(VE):
    o=np.vstack([v for j,v in enumerate(VE) if j!=k]);t=np.ones(len(c));n=len(c);g=np.arange(n)*.45
    for end,d in ((c[0],g),(c[-1],g[::-1])):
        if np.linalg.norm(o-end,axis=1).min()>4: t*=smo(0,16,d)
    VF.append(t)
vd,vr=far(VE,8.,VR);_,vf=far(VE,8.,VF)
# the lines of the palm
PC=[];PD=[]
def crease(p,deep,wob=.35,face=-back,ends=.22,vary=0.):
    c=on([H(*a) for a in p],wob=wob,seed=len(PC)+50,face=face,step=.3);gap=np.linalg.norm(np.diff(c,axis=0),axis=1)
    if deep<.2 and (len(gap)<4 or gap.max()>.9): return
    t_=smo(0,1,taper(len(c),ends));c,d_=even(c,deep*t_*(1+vary*np.interp(np.linspace(0,9,len(c)),np.arange(10),np.random.default_rng(len(PC)+9).uniform(-1,.6,10))));PC.append(c);PD.append(d_)
crease([(-41,69),(-30,73),(-17,75),(-3,78),(9,86),(16,97)],.50,ends=.4,vary=.25);crease([(34,71),(28,70),(14,65),(0,58),(-13,51),(-26,46)],.46,ends=.4,vary=.25)
# the line around the ball of the thumb: strongest near the web, and gone before the wrist
crease([(38,69),(33,68),(28,64),(20,56),(12,43),(8,29),(8,16),(11,4)],.40,ends=.5,vary=.3)
crease([(-2,70),(-4,54),(-5,38),(-3,20)],.22,.6);crease([(-20,72),(-17,58),(-19,44)],.16,.6);crease([(22,96),(12,91),(0,90),(-9,93)],.15)
# the folds of the wrist, where the hand meets the arm. They run around it, uneven and shallow: the eye sees this side only when the wrist is bent back and the skin is drawn out
for z,d,k in ((4.5,.25,1.2),(-4.5,.18,1.5),(-11.,.09,1.8)): crease([(-29,z-3),(-24,z-.5),(-14,z+.6),(-4,z+1.4),(6,z+.9),(16,z-.4),(24,z-1.2),(29,z-3.5)],d,.5*k,ends=.55,vary=.75)
r=np.random.default_rng(8)
for _ in range(64): a,b=r.uniform(-36,24),r.uniform(10,86);t=r.normal(.9 if r.random()<.55 else 2.4,.5);l=r.uniform(4,13);crease([(a,b),(a+np.cos(t)*l*.5+r.normal(0,.6),b+np.sin(t)*l*.5),(a+np.cos(t)*l,b+np.sin(t)*l)],r.uniform(.03,.085),.2)
big_=[k for k in range(len(PC)) if PD[k].max()>.28];few=[k for k in range(len(PC)) if PD[k].max()<=.28];cd,cdp=far([PC[k] for k in big_],3.2,[PD[k] for k in big_]);cd2,cdp2=far([PC[k] for k in few],3.2,[PD[k] for k in few]);say(len(PC),'lines in the palm')
hh=np.zeros(nT,np.float32);red=np.zeros(nT,np.float32);dark=np.zeros(nT,np.float32)
pk=smo(-.15,.35,Q['palm']);dk=1-pk                        # palm's skin, and the back's
line=lambda d,sig,deep:-deep*g2(d/sig)+deep*.28*g2((np.abs(d)-2.4*sig)/(1.4*sig))
palmk=smo(.05,.4,Q['palm']);hh+=(line(cd,.42,cdp)+line(cd2,.42,cdp2)*(1-g2(cd/1.2)))*palmk;dark+=np.maximum(g2(cd/.5)*np.minimum(cdp*1.5,1),g2(cd2/.5)*np.minimum(cdp2*1.5,1))*palmk
# creases of the fingers
wob=noise(P,.16,5,2);wob2=noise(P,.45,9,2);s,lat=Q['s'],Q['lat']
for f in range(1,6):
    m=np.where(w==f)[0];J=SEG[f];x=lat[m];y=s[m];rn=Q['r'][m];pm=smo(-.32,.12,Q['palm'][m]);dm=smo(.25,-.25,Q['palm'][m]);wv=wob[m]*1.1+wob2[m]*.35
    L=[(J[1]-1.2,.52,-.012),(J[1]+2.0,.40,.010),(J[1]-4.2,.12,-.02)]
    if f>1: L+=[(J[2]-.6,.46,.006),(J[2]+1.7,.14,.01),(21.5 if f in(3,4) else 19.5 if f==2 else 16.5,.46,.004),(24.3 if f in(3,4) else 22.0 if f==2 else 18.6,.20,-.004)]
    else: L+=[(3.0,.36,.016),(8.0,.22,.014)]
    h=np.zeros(len(m),np.float32);dk_=h.copy()
    for a,deep,c in L: d=y-a-c*x*x-wv;k_=(1-smo(5.4,7.6,np.abs(x))) if f>1 and a<J[1]-9 else 1.;h+=line(d,.40,deep)*k_;dk_+=g2(d/.5)*min(1,deep*1.6)*k_
    # small lines across the pads
    q=np.sin((y+wv*1.6+.03*x*x)*2*np.pi/2.9)*.012;h+=q;hh[m]+=h*pm;dark[m]+=dk_*pm
    # the back of the joints: folds that lie in the straight finger, whorled around the knuckle
    for a,ext,deep,gap in ((J[1],8.0,.26,1.75),)+(((J[2],3.8,.20,1.35),) if f>1 else ()):
        d=y-a-.3;arc=d+np.sign(d)*x*x*.045*g2(d/9)+wob[m]*1.5+wob2[m]*.7;ph=arc/gap;k=np.abs(ph-np.round(ph))*gap;big=.55+.45*np.sin(np.round(ph)*2.3+f);e=g2(d/ext*1.15)*(1-smo(4.5,8.5,np.abs(x)));h2=(-g2(k/.27)*.85+.32)*big*deep*e;hh[m]+=h2*dm;dark[m]+=g2(k/.32)*big*e*.42*dm;red[m]+=.55*g2(d/(ext*1.1))*dm
    end=smo(J[-1]-15,J[-1]-2,y);red[m]+=end*(.42*pm+.30*dm)
for f in range(2,6): d=np.linalg.norm(P-(JS[f'mcp{f}'][0]+back*9),axis=1);red+=.38*g2(d/11)*dk
say('creases')
# veins: raised, blue in the depth
vk=g2(vd/(vr*1.25+.25))*(vr>0)*vf*(.8+.35*noise(P,.09,77,2));vk*=1-.75*smo(.35,.8,Q['palm'])*(Q['upf']<0);flat=1-.5*smo(-.1,.7,np.sum(NN*(-back),1))*smo(-4,14,Q['upf']);vk*=flat;hh+=vk*(.24+.15*vr);blue=flat*g2(vd/(vr*1.45+.35))*(vr>0)*vf*(1-.8*smo(.3,.8,Q['palm'])*(Q['upf']<-6))
# nails
na,nt,nz=Q['na'],Q['nt'],Q['nh'];ra=np.abs(na);wd=NAIL[w,0];ln=NAIL[w,1];inn=np.minimum(np.minimum((1-ra)*wd/2,(nt-(.12*ra**2-.02))*ln),(.935-.14*np.minimum(ra,1.2)**3-nt)*ln);on=smo(-6.5,-5.2,nz)*(w>0);plate=smo(-.10,.16,inn)*on;lun=plate*smo(.26,.14,nt-.05+.16*na**2);free=plate*smo(.845,.875,nt+.13*ra**3);cut=np.exp(-((inn+.22)/.24)**2)*on*(nt<.98)
hh=hh*(1-plate)+plate*(.02*np.sin(na*31+2*wob2)*.4)
# the finest relief: a net of furrows on the back, ridges on the palm
PS=P+np.stack([noise(P,.7,31,1),noise(P,.7,32,1),noise(P,.7,33,1)],1)*.35;e1,c1,m1=cells(PS,.92,3);e2,c2,m2=cells(PS,2.1,17);net=-(g2(e1/.14)*.052+g2(e2/.2)*.022)
ang=noise(P,.035,41,2);phi=np.where(w>0,s+.028*lat**2+1.4*wob,(.45*Q['hu']+.88*Q['hs'])+ang*16+2*wob)
for f in range(1,6): m=np.where((w==f)&(s>SEG[f][-1]-17))[0];c=SEG[f][-1]-8.5;d=np.sqrt((lat[m]/.82)**2+(s[m]-c)**2)+.6*wob[m];k=smo(SEG[f][-1]-17,SEG[f][-1]-13,s[m]);phi[m]=phi[m]*(1-k)+(d+(phi[m]-phi[m]))*k if len(m) else phi[m]
rid=np.sin(phi*2*np.pi/.52)*.013;hh+=(net*dk*(1-.4*smo(20,60,Q['upf']))+rid*pk*(1-smo(-14,2,Q['upf'])))*(1-plate)
say('relief')
# ---- colour ----
n30=noise(P,.035,61,3);n8=noise(P,.12,71,3);n3=noise(P,.34,81,2);n1=noise(P,1.1,91,2)
C=lambda *a:np.array(a,np.float32)
inner=smo(-.95,.95,np.sum(NN*(-back*.86+side*-.15),1))       # the forearm's pale side
arm=smo(-16,36,Q['upf']+3*noise(P,.05,63,2))[:,None]        # palm and arm go over into each other within five centimetres
dors=C(.725,.535,.428);pale=C(.780,.602,.492);pcol=C(.772,.572,.482)
bk=dors[None]*(1-arm)+(C(.725,.540,.425)*(1-inner[:,None])+pale*inner[:,None])*arm
col=bk*dk[:,None]+(pcol*(1-arm)+pale*arm)*pk[:,None]
mel=.055*n30+.038*n8+.022*n3+.026*(c1-.5)*2+.016*n1+.045*g2(e1/.16)*dk-.02;col*=(1-mel[:,None]*C(.75,1.0,1.18)*(1-.45*pk[:,None]))
# blood: fuller in the palm in patches, at the knuckles and the ends of the fingers
flush=red+(.19*np.clip(n8*1.6+.1,-1,1)*(1-.65*g2((Q['upf']-4)/34))+.09*n3)*(.62+.48*pk)*(1-.5*smo(-16,40,Q['upf']))+.10*n30-.10*smo(.5,1,pk)*g2((Q['hu']-60)/30)*0
col*=1-np.clip(flush,-.5,1.15)[:,None]*C(.030,.205,.215)
col*=1-np.clip(dark,0,1)[:,None]*C(.14,.27,.29)
col=col*(1-(blue*(.50+.22*(Q['upf']>0)*inner))[:,None]*C(.235,.105,.075));col*=1+(vk*(1-blue))[:,None]*0
# freckles and a few moles where the sun comes
_,cf,mf=cells(P,.24,201);fr=.8*(cf>.88)*smo(.24,.08,mf+.1*n1)*(smo(.72,.97,dk)*(1-.75*inner*arm[:,0]))*np.clip((cf-.88)*9,.2,1)*(1-.45*smo(0,-20,Q['upf']));col*=1-fr[:,None]*C(.13,.24,.30)
_,cm,mm=cells(P,.055,301);mo=(cm>.965)*smo(.075,.045,mm)*(dk>.5)*(plate<.1);col=col*(1-mo[:,None]*.75)+C(.36,.22,.15)*mo[:,None]*.75
# pores: small darker points where hair grows on the back and the forearm
col*=1-(smo(.24,.10,m1)*dk*.055)[:,None]*(1-plate[:,None])
# nails: rosy, pale at their moon and their free edge, a darker rim of skin around them
nc=C(.835,.625,.555)*(1+.010*np.sin(na*23+3)[:,None])*(1-.05*np.abs(na)[:,None]**2);nc=nc*(1-lun[:,None]*.55)+C(.885,.745,.68)*lun[:,None]*.55;nc=nc*(1-free[:,None]*.6)+C(.87,.80,.72)*free[:,None]*.6;gr=plate*g2((nt+.13*ra**3-.845)/.022);nc*=1-.10*gr[:,None]
col=col*(1-plate[:,None])+nc*plate[:,None];col*=1-(cut*.55)[:,None]*C(.10,.24,.26)
# hair: thin strokes along the arm toward the little finger, thickest on the back of the forearm
def comb():
    r=np.random.default_rng(12);prob=np.zeros(NS);d=-Q0;prob=np.zeros(NS)
    return r
r=np.random.default_rng(12);bn=N@back;area=np.zeros(NS);np.add.at(area,QD.ravel(),1.0)
pr=smo(20,60,up_f)*(.10+.90*smo(-.35,.7,bn+.35*(N@side)))+.16*smo(-20,20,up_f)*smo(.3,.8,bn)*(who==0)+.10*smo(.55,.9,bn)*(who==0)*smo(10,-25,hs)
for f in range(2,6): m=who==f;pr[m]=.17*smo(.75,.97,-palm[m])*smo(6,12,S_[m])*smo(SEG[f][1]-6,SEG[f][1]-14,S_[m])
pr=pr.astype(np.float64);pr/=pr.sum();n_h=1900;st=r.choice(NS,n_h,p=pr);hair=np.zeros((AH_,AW_),np.float32);uvt=cKDTree(X);SC=4
canv=np.zeros((AH_,AW_),np.uint8);first=np.full(NS,-1);first[vi[::-1]]=np.arange(len(vi))[::-1]
QN=[[] for _ in range(NS)]
J2=np.zeros((NS,3,2));                                    # how a step on the skin moves the place in the picture
t_=tq;A3,B3,C3=X[vi[t_[:,0]]],X[vi[t_[:,1]]],X[vi[t_[:,2]]];a2,b2,c2_=pp[t_[:,0]],pp[t_[:,1]],pp[t_[:,2]];e1_=B3-A3;e2_=C3-A3;G11,G12,G22=(e1_**2).sum(1),(e1_*e2_).sum(1),(e2_**2).sum(1);dt=G11*G22-G12**2+1e-12;i1=(e1_*G22[:,None]-e2_*G12[:,None])/dt[:,None];i2=(e2_*G11[:,None]-e1_*G12[:,None])/dt[:,None];Jt=i1[:,:,None]*(b2-a2)[:,None,:]+i2[:,:,None]*(c2_-a2)[:,None,:];cnt=np.zeros(NS)
for k in range(3): np.add.at(J2,vi[t_[:,k]],Jt);np.add.at(cnt,vi[t_[:,k]],1)
J2/=np.maximum(cnt,1)[:,None,None]
for h in st:
    if first[h]<0: continue
    c=X[h]+r.normal(0,.6,3);on_f=who[h]>0;L=r.uniform(3,7) if on_f else r.uniform(7,17)*(.55 if up_f[h]<10 else 1);wd=U(FD*.8-side*(.55 if bn[h]>0 else -.2)+r.normal(0,.22,3)) if not on_f else U(CH[who[h]][1]-CH[who[h]][0]-side*6+r.normal(0,5,3));n_=N[h];wd=U(wd-n_*(wd@n_));q=pp[first[h]]+(c-X[h])@J2[h];turn=r.normal(0,.05);pts=[q]
    bi=np.cross(n_,wd);k=7
    for a in range(k): wd=U(wd+bi*turn*L/k*.6);q=q+(wd*L/k)@J2[h];pts.append(q)
    pts=np.array(pts)*16;v_=int(r.uniform(60,165));cv2.polylines(canv,[pts.astype(np.int32)],False,v_,1,cv2.LINE_AA,4)
hair=np.maximum(canv.astype(np.float32)/255,0)[ii]*(.8 if DOWN==1 else .5);hc=C(.24,.155,.095);col=col*(1-hair[:,None])+hc*hair[:,None];hh+=hair*.05
say('colour',n_h,'hairs')
# ---- how it shines, and how thin it is ----
rough=.60-.05*pk+.05*n3+.035*(c1-.5)-.05*np.clip(red,0,1)-.05*vk+.06*np.clip(dark,0,1);rough=rough*(1-plate)+.36*plate;rough=np.clip(rough+hair*.1,.25,.9)
def back_(v,fill):
    """the picture with its edges drawn out, so that nothing foreign comes in when it is made smaller"""
    v=np.asarray(v,np.float32);o=np.zeros((AH_,AW_)+v.shape[1:],np.float32);o[ii]=v;return o[near[0],near[1]]
from scipy.ndimage import distance_transform_edt
near=distance_transform_edt(~IN,return_distances=False,return_indices=True);HH=back_(hh,0);bl=cv2.GaussianBlur(HH,(0,0),2.2*PX/2);cav=np.clip(1-np.maximum(0,bl-HH)*1.15,.45,1)[ii]*(1-.18*np.clip(Q['curv'],0,1))
gx=(np.roll(HH,-1,1)-np.roll(HH,1,1))*.5*PX;gy=(np.roll(HH,-1,0)-np.roll(HH,1,0))*.5*PX;n=np.stack([-gx,-gy,np.ones_like(gx)],2);n/=np.linalg.norm(n,axis=2)[...,None];print('steepness: middle',np.degrees(np.arccos(np.median(n[...,2][ii]))).round(1),'99%',np.degrees(np.arccos(np.percentile(n[...,2][ii],1))).round(1))
import io,struct
def png(name,a): ok,b=cv2.imencode('.png',(np.clip(a[::-1],0,1)*255+.5).astype(np.uint8)[...,::-1],[cv2.IMWRITE_PNG_COMPRESSION,6]);open(name,'wb').write(b.tobytes());print(name,len(b)//1024,'KB')
def jpg(name,a,q): ok,b=cv2.imencode('.jpg',(np.clip(a[::-1],0,1)*255+.5).astype(np.uint8)[...,::-1],[cv2.IMWRITE_JPEG_QUALITY,q,cv2.IMWRITE_JPEG_SAMPLING_FACTOR,cv2.IMWRITE_JPEG_SAMPLING_FACTOR_444]);open(name,'wb').write(b.tobytes());print(name,len(b)//1024,'KB')
D='../../Assets/Resources/People/' if len(sys.argv)<3 else sys.argv[2]
colr=back_(col,0);jpg(D+'arm_colour.bytes',colr,93);jpg(D+'arm_relief.bytes',n*.5+.5,94);half=lambda a:cv2.resize(a,(AW_//2,AH_//2),interpolation=cv2.INTER_AREA)
jpg(D+'arm_wet.bytes',half(back_(np.stack([cav,rough,np.clip((Q['thick']-3)/16,0,1)],1),0)),90);np.savez('paint_small.npz',c=cv2.resize(colr,(AW_//2,AH_//2),interpolation=cv2.INTER_AREA));cv2.imwrite('paint.jpg',(np.clip(cv2.resize(colr[::-1],(2688,1024),interpolation=cv2.INTER_AREA),0,1)[...,::-1]*255).astype(np.uint8));say('done')

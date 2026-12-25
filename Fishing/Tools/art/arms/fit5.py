# the skin of the hand, first step: drawn onto the scan by a smooth warp
from pose0 import *
from ras import *
from sub import *
import pickle,scipy.sparse as sp,scipy.sparse.linalg as sla,sys
from fit3 import info,WEB,palm,MJ,MT,mh
H=pickle.load(open('hand.pkl','rb'));p,q,W,N=H['p'],H['q'],H['w'],H['names'];F=tris(q);tm=trimesh.Trimesh(p,F,process=False);n0=normals(p,F)
wt=lambda *s:W[:,[i for i,n in enumerate(N) if n.startswith(s)]].sum(1)
def reach(o,d,mesh=tm):
    r,_,_=mesh.ray.intersects_location([o],[d]);return np.linalg.norm(r-o,axis=1).min() if len(r) else np.nan
SIZE={'pip':(21.0,6.9,12.4),'mid':(18.6,5.3,11.7),'dip':(18.4,5.0,10.4),'end':(17.4,3.9,9.8)};BIG={2:1.0,3:1.03,4:.97,5:.86}
THUMB={'pip':(26.5,10.5,15.5),'mid':(22.0,7.6,13.6),'dip':(23.6,7.4,12.8),'end':(22.8,4.7,11.8)};PULP=3.9
LA=[];LB=[]
def add(a,b): LA.append(a);LB.append(b)
def frame(d,x): x=U(x-d*(x@d));return x,np.cross(d,x)
BK={}
for f in range(1,6):
    mj,_,md,_,mx,_=info[f]
    if f>1: o_=[JS[f'pip{f}'],JS[f'dip{f}']];bj=[o_[0][0],o_[1][0],TIPS[f]];ax=[o_[0][1],o_[1][1]];b0=U(bj[0]-JS[f'mcp{f}'][0])
    else: o_=[JS['mcp1'],JS['ip1']];bj=[o_[0][0],o_[1][0],TIPS[1]];ax=[JS['ip1'][1]]*2;b0=U(bj[0]-JS['cmc1'][0])
    bd=[b0,U(bj[1]-bj[0]),U(bj[2]-bj[1])];big=BIG.get(f,1)
    st=[('pip',mj[0],bj[0],U(md[0]+md[1]),U(bd[0]+bd[1]),ax[0]),('mid',(mj[0]+mj[1])/2,(bj[0]+bj[1])/2,md[1],bd[1],U(ax[0]+ax[1])),('dip',mj[1],bj[1],U(md[1]+md[2]),U(bd[1]+bd[2]),ax[1]),('end',mj[1]*.55+mj[2]*.45,bj[1]*.55+(bj[2]+bd[2]*PULP)*.45,md[2],bd[2],ax[1])]
    for name,o,O,d,D,X in st:
        x,b=frame(d,mx);X_,B2=frame(D,X)
        b=b if b@(-palm if f>1 else -np.array([-.308,-.778,-.547]))>0 else -b;B2=B2 if B2@(np.array([0,1.,0]) if f>1 else back1)>0 else -B2
        # both sideways so that (side, way, back) turn the same way round
        x=np.cross(d,b);X_=np.cross(D,B2);BK[f,name]=(O,D,X_,B2)
        w_,k_,p_=[v*big for v in (THUMB if f==1 else SIZE)[name]]
        for dm,db,t in ((x,X_,w_/2),(-x,-X_,w_/2),(b,B2,k_),(-b,-B2,p_)): add(o+dm*reach(o,dm),O+db*t)
        if f==1 and name=='pip': continue
        for i in (1,-1):
            for j,t in ((1,k_),(-1,p_)):
                dm=U(x*i*w_/2+b*j*t);r=reach(o,dm);e=.985 if j<0 else .97;add(o+dm*r,O+(X_*i*w_/2+B2*j*t)*np.sqrt(.5)*e*1.03)
    # the finger's own tip
    o=mj[1];add(o+md[2]*reach(o,md[2]),bj[1]+bd[2]*(np.linalg.norm(bj[2]-bj[1])+PULP*big**.5))
# the webs, 21 mm behind the middle joints
back=np.array([0,1.,0])
for f in (2,3,4):
    a=(JS[f'pip{f}'][0]+JS[f'pip{f+1}'][0])/2;b=(JS[f'mcp{f}'][0]+JS[f'mcp{f+1}'][0])/2;d=U(b-a);L_=np.linalg.norm(b-a);o=b-d*{2:24.0,3:24.5,4:21.0}[f];add(WEB[f],o-back*2.0)
from scan import S,reach as sreach
# the palm: at each knuckle the back of the hand, and the sides
sc=trimesh.proximity.ProximityQuery(S)
C2=6.0
def tps(A,B_,lam=0.0):
    A,B_=np.array(A),np.array(B_);n=len(A);k=-np.sqrt(((A[:,None]-A[None])**2).sum(2)+C2);M=np.zeros((n+4,n+4));M[:n,:n]=k+np.eye(n)*lam;M[:n,n]=1;M[:n,n+1:]=A;M[n,:n]=1;M[n+1:,:n]=A.T;s=np.linalg.solve(M,np.vstack([B_,np.zeros((4,3))]));return lambda x:-np.sqrt(((x[:,None]-A[None])**2).sum(2)+C2)@s[:n]+s[n]+x@s[n+1:]
# four places of the wrist and palm, so that the warp knows where the arm comes from
w0=MJ['wrist'];u0=U((MJ['finger3-1']+MJ['finger4-1'])/2-w0);s0=np.cross(u0,-palm);wB=JS['wrist'][0];u1=U((JS['mcp3'][0]+JS['mcp4'][0])/2-wB);s1=U(np.cross(u1,back));b1=np.cross(s1,u1)
s0=U(s0);b0_=np.cross(s0,u0);b0_=b0_ if b0_@palm<0 else -b0_
print('checks',s0@U(MJ['finger2-1']-MJ['finger5-1']),s1@U(JS['mcp2'][0]-JS['mcp5'][0]))
if s0@(MJ['finger2-1']-MJ['finger5-1'])<0: s0=-s0
if s1@(JS['mcp2'][0]-JS['mcp5'][0])<0: s1=-s1
for t0,t1 in ((-14,-14),(8,6),(40,38)):
    for dm,db in ((s0,s1),(-s0,-s1),(b0_,b1),(-b0_,-b1)):
        o,O=w0+u0*t0,wB+u1*t1;r=reach(o,dm);R=sreach(O,db)
        if np.isfinite(r) and np.isfinite(R): add(o+dm*r,O+db*R)
g=tps(LA,LB,1.0);v=np.concatenate([g(p[i:i+4000]) for i in range(0,len(p),4000)])
np.save('v_tps.npy',v);print(len(LA),'landmarks, largest miss',np.linalg.norm(g(np.array(LA))-np.array(LB),axis=1).max().round(2))
def views(v,F,name,extra=(),o=None,ortho=205,ids=(0,1,2,3)):
    o=np.array([-278,-152,790.]) if o is None else o;ims=[]
    for i in ids:
        e=[(0,-1,0),(0,1,0),(-1,-.1,0),(1,-.25,.1)][i];s=Shot(620,760,o+np.array(e)*700,o,ortho=ortho)
        for (vv,ff,c) in extra: s.draw(vv,ff,c)
        s.draw(v,F,(.80,.62,.53)) if not extra else s.draw(v,F,(.6,.5,.45),.8,ghost=True);ims.append(s.out())
    save(name,sheet(ims,len(ids)))
if __name__=='__main__':
    views(v,F,'v7.jpg');views(v,F,'v7b.jpg',[(*bone(k),(.9,.87,.76)) for k in BONE if k not in('humerus',)])

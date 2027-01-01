# the moving skeleton: joint centres and axes as measured on the bones, and what each joint may do
from pose0 import *
seg_=lambda a,b:U(np.array(b)-np.array(a))
W0=JS['wrist'][0];E0=JS['elbow'][0];up=U((JS['mcp3'][0]+JS['mcp4'][0])/2-W0);side=JS['mcp2'][0]-JS['mcp5'][0];side=U(side-up*(side@up));back=np.cross(side,up);back=back if back[1]>0 else -back     # side: to the index, back: out of the back of the hand
FD=U(W0-E0)                     # the way of the forearm
RH,UH=JS['radhead'][0],JS['ulnhead'][0]
NAMES=[];PAR=[];CEN=[];KIND=[]
def add(n,p,c,kind=None): NAMES.append(n);PAR.append(-1 if p is None else NAMES.index(p));CEN.append(np.array(c,float));KIND.append(kind);return len(NAMES)-1
SH=E0+U(ends('humerus')[0]*K-E0)*np.linalg.norm(ends('humerus')[0]*K-E0) if False else None
hv=bone('humerus')[0];top_=hv[hv[:,2]>hv[:,2].max()-45];o_=top_.mean(0)
from scipy.optimize import least_squares
# the ball of the shoulder: the round part of the humerus' upper end that faces the body
bv=top_[top_[:,0]>np.percentile(top_[:,0],55)];r_=least_squares(lambda p:np.linalg.norm(bv-p[:3],axis=1)-p[3],np.r_[bv.mean(0),24.],loss='soft_l1',f_scale=1.).x;SH=r_[:3]
add('humerus',None,SH);add('ulna','humerus',E0)
for k in range(1,8): add(f'twist{k}','ulna',RH)
add('radius','ulna',RH);add('wrist5','radius',W0);add('hand','radius',W0);add('mc4','hand',JS['cmc4'][0]);add('mc5','hand',JS['cmc5'][0])
for f in range(2,6):
    p='hand' if f<4 else f'mc{f}'
    add(f'mcp{f}h',p,JS[f'mcp{f}'][0]);add(f'pp{f}',p,JS[f'mcp{f}'][0]);add(f'pip{f}h',f'pp{f}',JS[f'pip{f}'][0]);add(f'mp{f}',f'pp{f}',JS[f'pip{f}'][0]);add(f'dip{f}h',f'mp{f}',JS[f'dip{f}'][0]);add(f'dp{f}',f'mp{f}',JS[f'dip{f}'][0])
add('cmc1h','hand',JS['cmc1'][0]);add('mc1','hand',JS['cmc1'][0]);add('mcp1h','mc1',JS['mcp1'][0]);add('pp1','mc1',JS['mcp1'][0]);add('ip1h','pp1',JS['ip1'][0]);add('dp1','pp1',JS['ip1'][0])
NB=len(NAMES);IX={n:i for i,n in enumerate(NAMES)};CEN=np.array(CEN);PAR=np.array(PAR)
# axes: a positive turn (right hand's rule) closes the joint toward the palm
def toward(ax,c,tip,pal): 
    v=np.cross(ax,U(tip-c));return ax if v@pal>0 else -ax
AX={}
for f in range(2,6):
    d=seg_(JS[f'mcp{f}'][0],JS[f'pip{f}'][0]);AX[f'pip{f}']=toward(U(JS[f'pip{f}'][1]),JS[f'pip{f}'][0],JS[f'dip{f}'][0],-back);AX[f'dip{f}']=toward(U(JS[f'dip{f}'][1]),JS[f'dip{f}'][0],TIPS[f],-back)
    # the knuckle: closes about the same way as the middle joint, but the fingers close toward the ball of the thumb
    a=U(AX[f'pip{f}']*.5+toward(side*np.sign(-1)*1.0,JS[f'mcp{f}'][0],JS[f'pip{f}'][0],-back)*.5);AX[f'mcp{f}']=U(a-d*(a@d));AX[f'mcp{f}s']=np.cross(d,AX[f'mcp{f}'])
    AX[f'mcp{f}s']=AX[f'mcp{f}s'] if np.cross(AX[f'mcp{f}s'],d)@side>0 else -AX[f'mcp{f}s']      # a positive turn moves the finger to the thumb's side
u1=seg_(JS['cmc1'][0],JS['mcp1'][0]);h1=toward(U(JS['ip1'][1]),JS['ip1'][0],TIPS[1],-back1);AX['ip1']=h1;d2=seg_(JS['mcp1'][0],JS['ip1'][0]);AX['mcp1']=U(h1-d2*(h1@d2));AX['cmc1']=U(h1-u1*(h1@u1));AX['cmc1s']=np.cross(u1,AX['cmc1']);AX['cmc1s']=AX['cmc1s'] if np.cross(AX['cmc1s'],u1)@(-back)>0 else -AX['cmc1s'];AX['cmc1r']=u1   # s: positive lifts the thumb out of the palm; r: positive rolls the pad toward the fingers
pad1=-back1;AX['cmc1r']=u1 if np.cross(u1,pad1)@(-side)>0 else -u1
AX['wrist']=toward(side,W0,JS['mcp3'][0],-back);AX['wrists']=back if np.cross(back,up)@side>0 else -back        # flexion; s: positive bends to the thumb's side
PRO=seg_(RH,UH)
# pronation: from the palm turned ahead (0) the thumb goes over the front (-y) to the inside
v=np.cross(PRO,JS['mcp1'][0]-W0);AX['pro']=PRO if v@np.array([0,-1.,0])>0 else -PRO
AX['elbow']=toward(U(JS['elbow'][1]),E0,W0,np.array([0,-1.,0]))
for k,s_ in (('mc4',1),('mc5',1)): AX[k]=toward(side,JS['cmc'+k[2]][0],JS['mcp'+k[2]][0],-back)
DOF=['pro','wflex','wdev','c4','c5']+[f'{j}{f}' for f in range(2,6) for j in ('mf','ms','pf','df')]+['tcf','tcs','tcr','tmf','tif']
DI={n:i for i,n in enumerate(DOF)}
# measured from the rest pose, in which the fingers are a little bent already: REST tells by how much, so that limits can be given as doctors give them
def ang(a,b,ax): a=U(a-ax*(a@ax));b=U(b-ax*(b@ax));return float(np.degrees(np.arctan2(np.cross(a,b)@ax,a@b)))
REST={}
for f in range(2,6):
    m=seg_(JS[f'cmc{f}'][0] if f>3 else (ends(f'mc{f}')[0]*K if np.linalg.norm(ends(f'mc{f}')[0]*K-JS[f'mcp{f}'][0])>30 else ends(f'mc{f}')[1]*K),JS[f'mcp{f}'][0]);p_=seg_(JS[f'mcp{f}'][0],JS[f'pip{f}'][0]);q_=seg_(JS[f'pip{f}'][0],JS[f'dip{f}'][0]);r=seg_(JS[f'dip{f}'][0],TIPS[f]);REST[f'mf{f}']=ang(m,p_,AX[f'mcp{f}']);REST[f'pf{f}']=ang(p_,q_,AX[f'pip{f}']);REST[f'df{f}']=ang(q_,r,AX[f'dip{f}'])
REST['tmf']=ang(u1,d2,AX['mcp1']);REST['tif']=ang(d2,seg_(JS['ip1'][0],TIPS[1]),AX['ip1']);REST['wflex']=ang(FD,up,AX['wrist']);REST['wdev']=ang(FD,up,AX['wrists'])
LIM={'pro':(0,165),'wflex':(-70,70),'wdev':(-35,22),'c4':(0,10),'c5':(0,20),'tcf':(-25,30),'tcs':(-20,45),'tcr':(-18,18),'tmf':(-10,60),'tif':(-20,80)}
for f in range(2,6): LIM[f'mf{f}']=(-20,95);LIM[f'ms{f}']=(-20,20);LIM[f'pf{f}']=(-5,110);LIM[f'df{f}']=(-10,80)
def R(ax,deg):
    a=np.radians(deg);x,y,z=ax;c,s=np.cos(a),np.sin(a);C=1-c;return np.array([[c+x*x*C,x*y*C-z*s,x*z*C+y*s],[y*x*C+z*s,c+y*y*C,y*z*C-x*s],[z*x*C-y*s,z*y*C+x*s,c+z*z*C]])
from scipy.spatial.transform import Rotation as Ro
half=lambda M:Ro.from_rotvec(Ro.from_matrix(M).as_rotvec()/2).as_matrix()
def fk(q,elbow=0.0,root=None):
    """q: turns from the rest pose in degrees by DOF (dict or array). Gives for every bone the turn and shift that carries rest places to posed ones; the ulna stays unless elbow is given"""
    if not isinstance(q,dict): q=dict(zip(DOF,q))
    g=lambda k:q.get(k,0.0);L={}
    L['humerus']=np.eye(3);L['ulna']=R(AX['elbow'],elbow)
    for k in range(1,8): L[f'twist{k}']=R(AX['pro'],g('pro')*k/8)
    L['radius']=R(AX['pro'],g('pro'));w=R(AX['wrists'],g('wdev'))@R(AX['wrist'],g('wflex'));L['hand']=w;L['wrist5']=half(w);L['mc4']=R(AX['mc4'],g('c4'));L['mc5']=R(AX['mc5'],g('c5'))
    for f in range(2,6):
        m=R(AX[f'mcp{f}s'],g(f'ms{f}'))@R(AX[f'mcp{f}'],g(f'mf{f}'));L[f'pp{f}']=m;L[f'mcp{f}h']=half(m);L[f'mp{f}']=R(AX[f'pip{f}'],g(f'pf{f}'));L[f'pip{f}h']=R(AX[f'pip{f}'],g(f'pf{f}')/2);L[f'dp{f}']=R(AX[f'dip{f}'],g(f'df{f}'));L[f'dip{f}h']=R(AX[f'dip{f}'],g(f'df{f}')/2)
    m=R(AX['cmc1s'],g('tcs'))@R(AX['cmc1'],g('tcf'))@R(AX['cmc1r'],g('tcr'));L['mc1']=m;L['cmc1h']=half(m);L['pp1']=R(AX['mcp1'],g('tmf'));L['mcp1h']=R(AX['mcp1'],g('tmf')/2);L['dp1']=R(AX['ip1'],g('tif'));L['ip1h']=R(AX['ip1'],g('tif')/2)
    A=np.zeros((NB,3,3));T=np.zeros((NB,3))
    for i,n in enumerate(NAMES):
        l=L[n];c=CEN[i]
        if PAR[i]<0: A[i]=l;T[i]=c-l@c
        else: a,t=A[PAR[i]],T[PAR[i]];A[i]=a@l;T[i]=a@(c-l@c)+t
    if root is not None: Rr,tr=root;T=T@Rr.T+tr;A=np.einsum('ij,kjl->kil',Rr,A)
    return A,T
BONEOF={'humerus':'humerus','ulna':'ulna','radius':'radius',**{k:'hand' for k in ('scaphoid','lunate','triquetral','pisiform','trapezium','trapezoid','capitate','hamate','mc2','mc3')},'mc4':'mc4','mc5':'mc5','mc1':'mc1',**{f'{k}{f}':f'{k}{f}' for f in range(1,6) for k in ('pp','mp','dp') if f'{k}{f}' in BONE}}
def full(q):
    """angles as a doctor reads them"""
    return {k:q.get(k,0)+REST.get(k,0) for k in DOF}
if __name__=='__main__':
    print(NB,'bones',len(DOF),'turns');print('rest',{k:round(v,1) for k,v in REST.items()});print('upper arm',np.linalg.norm(SH-E0).round(1),'forearm',np.linalg.norm(E0-W0).round(1),'ball',r_[3].round(1));print({k:v.round(2).tolist() for k,v in AX.items()})

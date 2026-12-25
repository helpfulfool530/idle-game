# writes the arm for the game (Resources/People/arm.bytes) and the bones for the check (Tools/check/bones.bytes). All in the game's own measure: metres, right, up, ahead, a right arm
import sys,struct,io,json
from weights import *
from holds import C_,tou,couple,PAD,FREE
from ras import normals
Z=np.load('shapes.npz');Uv=np.load('uv.npz');Hs=json.load(open('holds.json'));SQ=json.loads(str(Z['q']))
S0=tou(SH)
b=io.BytesIO();w=lambda f,*a:b.write(struct.pack('<'+f,*a))
def s_(t): e=t.encode();w('B',len(e));b.write(e)
v3=lambda v:w('3f',*np.asarray(v,float))
place=lambda p:(tou(p)-S0)/1000
turnax=lambda a:-tou(a)
b.write(b'ARM1');w('i',NB)
TERMS={'humerus':[],'ulna':[('elbow','elbow',1)],'radius':[('pro','pro',1)],'hand':[('wdev','wrists',1),('wflex','wrist',1)],'mc4':[('c4','mc4',1)],'mc5':[('c5','mc5',1)],'mc1':[('tcs','cmc1s',1),('tcf','cmc1',1),('tcr','cmc1r',1)],'pp1':[('tmf','mcp1',1)],'dp1':[('tif','ip1',1)]}
for k in range(1,8): TERMS[f'twist{k}']=[('pro','pro',k/8)]
for f in range(2,6): TERMS[f'pp{f}']=[(f'ms{f}',f'mcp{f}s',1),(f'mf{f}',f'mcp{f}',1)];TERMS[f'mp{f}']=[(f'pf{f}',f'pip{f}',1)];TERMS[f'dp{f}']=[(f'df{f}',f'dip{f}',1)]
HALF={'wrist5':'hand','cmc1h':'mc1','mcp1h':'pp1','ip1h':'dp1',**{f'{a}{f}h':f'{c}{f}' for f in range(2,6) for a,c in (('mcp','pp'),('pip','mp'),('dip','dp'))}}
DO=DOF+['elbow']
TIP={**{f'pp{f}':JS[f'pip{f}'][0] for f in range(2,6)},**{f'mp{f}':JS[f'dip{f}'][0] for f in range(2,6)},**{f'dp{f}':TIPS[f] for f in range(1,6)},'mc1':JS['mcp1'][0],'pp1':JS['ip1'][0],'mc4':JS['mcp4'][0],'mc5':JS['mcp5'][0],'hand':JS['mcp3'][0],'radius':W0,'ulna':W0,'humerus':E0}
for i,n in enumerate(NAMES):
    s_(n);w('i',PAR[i]);v3(place(CEN[i]));v3(place(TIP.get(n,CEN[i])));h=n in HALF;t=TERMS[HALF[n]] if h else TERMS[n];w('B',h);w('B',len(t))
    for d,a,k in t: w('B',DO.index(d));v3(turnax(AX[a]));w('f',k)
w('i',len(DO))
for d in DO: lo,hi=LIM.get(d,(0,150));s_(d);w('3f',REST.get(d,0),lo,hi)
# ways of the hand
for a in (side,up,back,FD): v3(tou(a))
KEYS=[k for k in Z['keys'] if k!='tense']+['tense']
w('i',len(Hs))
for n,h in Hs.items():
    s_(n);w(f'{len(DO)}f',*[h['q'].get(d,0) for d in DO]);R_=np.array(h['R']);c=(np.array(h['c'])-S0)/1000
    if h['mirror']: M_=np.diag([-1,1,1.]);R_=R_@M_          # the thing was looked at in a mirror: columns are then the axes of the thing itself, mirrored with the hand
    w('9f',*R_.reshape(-1));v3(c);w('B',h['mirror'])
drv={**{k:(list(q)[0],list(q.values())[0]) for k,q in SQ.items() if k not in('mcp','pip')},**{f'mcp{f}':(f'mf{f}',82) for f in range(2,6)},**{f'pip{f}':(f'pf{f}',95) for f in range(2,6)}}
w('i',len(KEYS))
tot=0
for k in KEYS:
    d=tou(Z[k])*1000;m=np.where(np.abs(d).max(1)>25)[0];s_(str(k));dv=drv.get(k);w('Bf',DO.index(dv[0]) if dv else 255,dv[1] if dv else 0);w('i',len(m));b.write(m.astype('<u2').tobytes());b.write(np.clip(d[m],-32000,32000).astype('<i2').tobytes());tot+=len(m)
b_=np.load('arm_base.npz');ring=b_['idx'];w('iiii',NS,len(Uv['vi']),len(Uv['qv']),int((Uv['qv'].max(1)<Uv['qv'][int((QD.max(1)<int(b_['nhand'])).sum()):].min()).sum()));b.write(place(PT[:NS]).astype('<f4').tobytes());b.write(SI.astype('u1').tobytes());q=np.round(SW*255).astype(int);q[:,0]+=255-q.sum(1);b.write(q.astype('u1').tobytes());b.write(Uv['vi'].astype('<u2').tobytes());b.write((Uv['uv'].astype('<f4')).tobytes())
Q=Uv['qv'];x=place(PT[:NS]);n=normals(x,np.vstack([QD[:,[0,1,2]],QD[:,[0,2,3]]]));out=(n*(x-place(W0))).sum(1).mean()>0        # the game turns its triangles clockwise seen from outside
if not out: Q=Q[:,::-1]
b.write(Q.astype('<u2').tobytes())
# parts of the skin that take hold
w('i',len(PAD))
for k,v in PAD.items(): s_(k);w('i',len(v));b.write(v.astype('<u2').tobytes())
Sl=np.load('sleeve.npz');Qs=Sl['q'];vs=place(Sl['v']);fn=np.cross(vs[Qs[:,2]]-vs[Qs[:,0]],vs[Qs[:,3]]-vs[Qs[:,1]]);sn=tou(Sl['n']);Qs=Qs[:,::-1] if (fn*sn[Qs[:,0]]).sum(1).mean()<0 else Qs
qs=np.round(Sl['w']*255).astype(int);qs[:,0]+=255-qs.sum(1);w('ii',len(vs),len(Qs));b.write(vs.astype('<f4').tobytes());b.write(sn.astype('<f4').tobytes());b.write(Sl['uv'].astype('<f4').tobytes());b.write(np.clip(Sl['shade']*200,0,255).astype('u1').tobytes());b.write(Sl['ix'].astype('u1').tobytes());b.write(qs.astype('u1').tobytes());b.write(Qs.astype('<u2').tobytes())
D='../../Assets/Resources/People/arm.bytes' if len(sys.argv)<2 else sys.argv[1];open(D,'wb').write(b.getvalue());print('arm',len(b.getvalue())//1024,'KB',tot,'shape places; turned round',out)
# bones for the check: places on their surface, about 1.5 mm apart
b=io.BytesIO();b.write(b'BON1');w('i',len(BONEOF));from tets import thin
from joints import dense
for k,o in BONEOF.items(): v,f=bone(k);m=trimesh.Trimesh(v,f,process=False);p=thin(dense(v,f,int(m.area*2.2))[0],1.7 if k not in('humerus','radius','ulna') else 3.0);s_(k);s_(o);w('i',len(p));b.write(place(p).astype('<f4').tobytes())
open('../../Tools/check/bones.bytes','wb').write(b.getvalue());print('bones',len(b.getvalue())//1024,'KB')

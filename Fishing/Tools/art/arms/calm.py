# a quieter arm: the relief that the muscles and tendons gave the skin is a dissected body's, a living forearm at rest shows broad soft forms and hardly a tendon.
# Runs after the holds are found, and touches nothing that holds: the forearm, the back of the hand, and the palm side of the wrist when it is bent back.
from weights import *
from ras import normals
smo=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((np.asarray(x,float)-a)/(b-a),0,1))
import scipy.sparse.linalg as sla
Z=dict(np.load('tets.npz'));v0=Z['skin0'] if 'skin0' in Z else PT[:NS].copy();H=dict(np.load('shapes.npz'));up0=H['up0'] if 'up0' in H else H['up'].copy()
def out(v): n=normals(v,F);return n*np.sign((n*(v-W0)).sum(1).mean())
s=-(v0-W0)@FD;c=v0-W0+s[:,None]*FD;ax=np.arctan2(c@side,-(c@back))*180/np.pi       # up the arm; around it: 0 the palm's side, 90 the thumb's, 180 the back, -90 the little finger's
n=out(v0);fing=np.clip(sum((SW*(SI==IX[k])).sum(1) for k in IX if k[:2] in('pp','mp','dp') or k[:3]in('pip','dip','mcp','ip1')),0,1)
def bands(v,a,b):
    """the relief finer than one width, and that between it and a second"""
    n=out(v);r=((v-soft(v,a))*n).sum(1);r=r-soft(r,a*5);q=((v-soft(v,b))*n).sum(1);q=q-soft(q,b*4);return r,q-r
fore=smo(-6,14,s);v=v0.copy()
# the ulna's head stays where it belongs, on the back of the arm
head=np.exp(-(np.linalg.norm(v0-UH,axis=1)/19)**4)*smo(-60,-125,np.where(ax>60,ax-360,ax));keep=1-.75*head
for r_,q_ in ((.92,.50),(.85,0.),(.85,0.)): r,q=bands(v,18,150);v=v-out(v)*((r*r_+q*q_*(1.2-.6*smo(40,110,s)))*fore*keep)[:,None]
# the back of the hand: tendons a quarter lower, the knuckles stay
kn=np.exp(-(np.min([np.linalg.norm(v-JS[f'mcp{f}'][0],axis=1) for f in range(1,6)],0)/17)**4);dors=smo(-.05,.45,n@back)*(1-smo(.05,.4,fing))*(1-kn)*(1-fore);r,_=bands(v,60,70);v=v-out(v)*(r*.27*soft(dors,6))[:,None]
# no bone comes nearer to the surface than a living hand lets it
from cover import lift
from joints import dense
NB_=('scaphoid','lunate','triquetral','pisiform','trapezium','trapezoid','capitate','hamate','mc1','mc2','mc3','mc4','mc5','ulna','radius');SP={k:dense(*bone(k),2500)[0] for k in NB_}
THICK={'pisiform':4.2,'hamate':4.2,'triquetral':3.2,'ulna':2.0}       # the heel of the hand is a thick pad
def covered(q,x):
    A_,t_=fk(q);P_=np.vstack([SP[k]@A_[IX[BONEOF[k]]].T+t_[IX[BONEOF[k]]] for k in NB_]);return lift(x,P_,np.concatenate([np.full(len(SP[k]),THICK.get(k,1.6)) for k in NB_]),out,lambda u,n:soft(u,n*8),near=11.)
v,h_=covered({},v);print('rest: bones at least',h_.min().round(2),'mm deep')
print('rest: moved by up to',np.linalg.norm(v-v0,axis=1).max().round(2),'mm')
# bent back, the skin on the palm's side is pulled smooth: one long shallow line from the heel of the hand into the forearm
L=sp.diags(1/DG)@AD-sp.eye(NS);BI=(L.T@L).tocsc()
def fair(p,m,stiff=1.):
    W=(1-m)**2+2e-6;lu=sla.splu((BI*30*stiff+sp.diags(W)).tocsc());return np.stack([lu.solve(p[:,k]*W) for k in range(3)],1)
wt=lambda x:np.clip(x,0,1.15)*(.35+.65*np.minimum(1,np.clip(x,0,1.15)))
def around(lo,hi,e=28.): return smo(lo-e,lo,ax)*(1-smo(hi,hi+e,ax))
zone=smo(-36,-6,s)*(1-smo(46,90,s))*around(-140,62);zone=np.maximum(zone,smo(-52,-20,s)*(1-smo(46,90,s))*around(-125,-75,25))*(1-smo(.05,.3,fing));zone=np.clip(soft(zone,10),0,1)
bend=-49.;q_={'wflex':bend,'wdev':-9.};A,_=blend(q_,SI,SW);Ai=np.linalg.inv(A);k_=wt(-bend/60)
aside=H['uln']*wt(9/28);p=skin(q_,v+up0*k_+aside);t=fair(p,zone*.9995)
def vol(x): return trimesh.Trimesh(x,F,process=False).volume/1000
# it gives up nothing of its volume, and where it folded in beside the ulna it is filled
notch=np.exp(-((s-4)/17)**2)*around(-125,-45,30);t=t+out(t)*(soft(notch,12)*1.3)[:,None]
full=soft(zone*smo(-14,12,s),40);area=(vol(t+out(t)*(full*.5)[:,None])-vol(t))/.5;add=np.clip((vol(p)-3-vol(t))/area,-1,1.6);t=t+out(t)*(full*add)[:,None]
# two faint cords stay: they are there in every wrist
cord=np.load('hand_rest.npz');cord=soft(np.maximum(cord['r_PL'],cord['r_FCR']*.8),2)*smo(4,22,s)*(1-smo(60,100,s))*zone;t=t+out(t)*(cord*.34)[:,None]
up=up0+np.einsum('nij,nj->ni',Ai,t-p)/k_
for a_,b_ in ((-49,-9),(-49,-30),(-40,12),(-28,-15),(-49,-9),(-40,-30)):
    q2={'wflex':a_,'wdev':b_};w2=wt(-a_/60);o_=H['uln']*wt(-b_/28)+H['rad']*wt(b_/20);p2=skin(q2,v+up*w2+o_);t2,h_=covered(q2,p2);A2,_=blend(q2,SI,SW);up=up+np.einsum('nij,nj->ni',np.linalg.inv(A2),t2-p2)/w2*(1. if w2>.5 else .7);print(q2,'bones at least',h_.min().round(2),'mm deep, lifted by up to',np.linalg.norm(t2-p2,axis=1).max().round(2))
print('bent back: moved by up to',np.linalg.norm(t-p,axis=1).max().round(2),'mm; volume of the wrist',end=' ')
print(round(vol(skin(q_,v+up*k_+aside))-vol(p),2),'cm3 more, filled by',np.round(add,2),'mm')
Z['skin0']=v0;Z['pts'][:NS]=v;np.savez('tets.npz',**Z);H['up0']=up0;H['up']=up.astype(np.float32);np.savez('shapes.npz',**H)

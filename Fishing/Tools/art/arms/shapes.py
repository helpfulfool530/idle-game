# the shapes the skin takes: one for every fixed hold, one for each way a joint can bend, one for a firm grip
from flesh import *
from holds import HOLDS,tou,C_,couple,rigid_of,PAD,Fs,NR
from things import outward
smo=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((np.asarray(x,float)-a)/(b-a),0,1));g_=lambda x:np.exp(-np.asarray(x)**2)
import json,time,sys
Hs=json.load(open('holds.json'))
def held(n):
    h=HOLDS[n];h.z=np.array(Hs[n]['z']);h.Q=Hs[n]['q'];return h
def way_out(h):
    """distance from the held thing and the way out of it, in the body's own measure"""
    f=outward(lambda p:h.dist(p,h.z))
    def g(x): d,n=f(tou(x));return d,n@C_          # tou is a turn with a mirror: its inverse is its own transpose
    return g
def settle(S_,q,d,thing,n=3,out=.0,hover=None):
    """after smoothing: nothing stays inside the thing"""
    A,t=fk(q);B=np.einsum('nk,nkij->nij',SW,A[SI])
    for _ in range(n):
        v=skin(q,PT[:NS]+d);e,g=thing(v);k=e<out;u=np.zeros_like(d);u[k]=((out-e)[:,None]*g)[k];u=np.einsum('nji,nj->ni',B,u);u=np.where(k[:,None],u,soft(u,2)*1.0);d=d+u
    return d
if __name__=='__main__':
    t0=time.time();S1=Flesh(W0[2]+75);print('set up',round(time.time()-t0,1));D={}
    for n in ('seat','butt','oar','knob'):
        h=held(n);g=way_out(h);x,u=S1.solve(ramp(h.Q,5),thing=g,iters=200,every=10);d=S1.delta(x,h.Q);d=settle(S1,h.Q,d,g);D[n]=d;v=skin(h.Q,PT[:NS]+d);e,_=g(v);print(n,round(time.time()-t0,1),'s deepest',e.min().round(2),'pads',{k:round(float(np.sort(e[PAD[k]])[:max(4,len(PAD[k])//8)].mean()),2) for k in h.touch},'moved',np.linalg.norm(d,axis=1).max().round(1))
    J={'mcp':({**{f'mf{f}':82 for f in range(2,6)}},4),'pip':(couple({**{f'pf{f}':95 for f in range(2,6)}}),5),'tcs':({'tcs':35},3),'tcf':({'tcf':28},3),'tmf':({'tmf':45},3),'tif':({'tif':70},4),'down':({'wflex':60},4),'up':({'wflex':-60},4),'rad':({'wdev':20},2),'uln':({'wdev':-28},3)}
    for k,(q,n) in J.items(): x,u=S1.solve(ramp(q,n),iters=140,every=10);D[k]=S1.delta(x,q);print(k,round(time.time()-t0,1),'s moved',np.linalg.norm(D[k],axis=1).max().round(1))
    # shared among the fingers
    m=np.stack([rigid_of([f'{b}{f}' for b in ('pp','mp','dp')]+[f'{b}{f}h' for b in('mcp','pip','dip')]) for f in range(2,6)],1);m=soft(m,25);m/=np.maximum(m.sum(1,keepdims=True),1e-3);m*=np.minimum(1,soft(m.sum(1),5))[:,None]
    for i,f in enumerate(range(2,6)):
        for k in ('mcp','pip'): D[f'{k}{f}']=D[k]*m[:,i:i+1]
    np.savez('shapes_raw.npz',keys=np.array([k for k in D ]),q=json.dumps({k:v[0] for k,v in J.items()}),**{k:v.astype(np.float32) for k,v in D.items()})

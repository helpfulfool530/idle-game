# the hand of the template from the wrist on, divided twice: hand.pkl
from ring import *
import pickle
L=[r for r in sorted(res) if abs(r[0]+16.1)<.5][0][4]
# everything beyond that ring, by walking from a finger tip without crossing it
adj=defaultdict(list)
for k_,v_ in E.items():
    if len(v_)==2: adj[v_[0][0]].append((v_[1][0],k_));adj[v_[1][0]].append((v_[0][0],k_))
cut={tuple(sorted(x)) for x in zip(L,L[1:]+L[:1])};start=int(np.argmax(W[Q][:,:,N.index('finger3-3.R')].mean(1)));seenq={start};st=[start]
while st:
    a=st.pop()
    for b,k_ in adj[a]:
        if k_ not in cut and b not in seenq: seenq.add(b);st.append(b)
keep=np.array(sorted(seenq));q=Q[keep];u=UQ[keep]
vi,q=np.unique(q,return_inverse=True);q=q.reshape(-1,4);ui,u=np.unique(u,return_inverse=True);u=u.reshape(-1,4)
A=np.concatenate([P[vi],W[vi]],1);uv=UV[ui]
for _ in range(2): A,q=catmull(A,q);uv,u=linear(uv,u)
H=dict(p=A[:,:3],q=q,uv=uv,u=u,w=A[:,3:],names=[n[:-2] if n.endswith('.R') else n for n in N]);pickle.dump(H,open('hand.pkl','wb'))
e_=np.linalg.norm(H['p'][q[:,0]]-H['p'][q[:,1]],axis=1);print('hand',len(A),'verts',len(q),'quads; mean edge',e_.mean().round(2),np.percentile(e_,[5,95]).round(2),'euler',len(A)-len(np.unique(np.sort(np.stack([q,np.roll(q,-1,1)],2).reshape(-1,2),1),axis=0))+len(q))

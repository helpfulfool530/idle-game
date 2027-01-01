# finds rings of quads around the forearm of the template
from fit2 import *
e=MJ['lowerarm01'];wr=MJ['wrist'];d=U(wr-e);t=(P-wr)@d
# rings of the forearm: follow quads strip by strip
from collections import defaultdict
E=defaultdict(list)
for i,q in enumerate(Q):
    for k in range(4): E[tuple(sorted((q[k],q[(k+1)%4])))].append((i,k))
def loop(a,b):
    """follows an edge loop: at every regular corner the edge opposite"""
    nb=defaultdict(set)
    for (x,y) in E: nb[x].add(y);nb[y].add(x)
    out=[a,b]
    while True:
        x,y=out[-2],out[-1];used=set([x])
        for (i,k) in E[tuple(sorted((x,y)))]: used|=set(Q[i])
        c=[z for z in nb[y] if z not in used]
        if len(c)!=1 or c[0]==out[0]: return out,(len(c)==1)
        out.append(c[0])
        if len(out)>200: return out,False
f=w('lowerarm','wrist')>.5;seen=set();res=[]
for (a,b) in list(E):
    if not(f[a] and f[b]) or abs((P[a]-P[b])@d)>0.35*np.linalg.norm(P[a]-P[b]): continue
    if (a,b) in seen: continue
    L,ok=loop(a,b)
    for x,y in zip(L,L[1:]+L[:1]): seen.add((min(x,y),max(x,y)))
    if ok: res.append((t[L].mean(),t[L].min(),t[L].max(),len(L),L))
for r in sorted(res)[-14:]: print([round(float(x),1) for x in r[:3]],r[3])

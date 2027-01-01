# after the flesh was found: no bone may come near the outside in any bend, and what a bend squeezes away on its inner side has to swell out beside it
from weights import *
from cover import lift
from joints import dense as _dense
from ras import normals as _nr
F3=np.vstack([QD[:,[0,1,2]],QD[:,[0,2,3]]]);_sg=np.sign((_nr(PT[:NS],F3)*(PT[:NS]-W0)).sum(1).mean());nor=lambda v:_nr(v,F3)*_sg
if _sg<0: F3=F3[:,::-1]
_k=[k for k in BONEOF if k[:2] in('pp','mp','dp','mc') or k in('ulna','radius','scaphoid','lunate','triquetral','trapezium','hamate','pisiform')];_v=[]
for k in _k:
    p=_dense(*bone(k),1200)[0];_v.append(p[(-(p-W0)@FD)<200])
BP=np.vstack(_v);BI=np.concatenate([np.full(len(p),IX[BONEOF[k]]) for k,p in zip(_k,_v)]);BW=np.concatenate([np.full(len(p),1.2 if k[:2]=='dp' else 1.5) for k,p in zip(_k,_v)])
# which finger a place belongs to: 0 is the hand, 6 the forearm
_pf=np.array([6 if n in('humerus','ulna','radius') or n[:5]=='twist' or n=='wrist5' else 1 if n in('mc1','pp1','dp1') or n[:4]=='cmc1' or n[:4]=='mcp1' or n[:3]=='ip1' else int(n[2]) if n[:2] in('pp','mp','dp') else int(n[3]) if n[:3] in('pip','dip','mcp') else 0 for n in NAMES]);_w=np.stack([(SW*(_pf[SI]==k)).sum(1) for k in range(7)],1);SOWN=_w.argmax(1);SOWN[SOWN==6]=0;BOWN=_pf[BI];BOWN[BOWN==6]=0
_md,MATES=cKDTree(PT[:NS]).query(BP,k=40)          # the skin that lies over each place of a bone at rest: it is what covers it in every pose
def turns(q): A,t=fk(q);return np.einsum('nk,nkij->nij',SW,A[SI])
def bonesat(q): A,t=fk(q);return np.einsum('nij,nj->ni',A[BI],BP)+t[BI]
def covered(q,d,rounds=8):
    """lifts the skin where a bone comes too near in this pose; the change is given back as seen at rest"""
    v=skin(q,PT[:NS]+d);w,h=lift(v,bonesat(q),BW,nor,soft,rounds,mates=MATES);B=turns(q);return d+np.linalg.solve(B,(w-v)[...,None])[...,0],h.min(),np.linalg.norm(w-v,axis=1).max()
def least(q,d): return lift(skin(q,PT[:NS]+d),bonesat(q),BW*0-9,nor,soft,1,mates=MATES)[1].min()
# ---- parts of the skin around joints, and their volume ----
def ring_edges(t):
    e=np.vstack([t[:,[0,1]],t[:,[1,2]],t[:,[2,0]]]);S={(a,b) for a,b in e.tolist()};nx={a:b for a,b in S if (b,a) not in S};out=[]
    while nx:
        a=next(iter(nx));r=[]
        while a in nx: r.append(a);a=nx.pop(a)
        out.append(np.array(r))
    return out
class Part:
    def __init__(s,on): on=np.asarray(on);s.on=on;s.t=F3[on[F3].all(1)];s.r=ring_edges(s.t)
    def __call__(s,v):
        o=v[s.t[0,0]];p=v[s.t]-o;V=np.einsum('ni,ni->n',p[:,0],np.cross(p[:,1],p[:,2])).sum()/6
        for r in s.r: q=v[r]-o;m=q.mean(0);V+=np.einsum('ni,ni->n',np.roll(q,-1,0),np.cross(q,m[None])).sum()/6
        return abs(V)
X0=PT[:NS];_fw={f:rig for f,rig in ((f,(SW*np.isin(SI,[IX[n] for n in NAMES if n[-1]==str(f) and n[:2] in('pp','mp','dp') or n in(f'mcp{f}h',f'pip{f}h',f'dip{f}h',f'ip{f}h')])).sum(1)) for f in range(1,6))}
_ax={'pip':('pip','mcp','dip'),'dip':('dip','pip',None)}
def along(f,j):
    """how far along the finger from one of its joints, and how far from the bone's line"""
    J=[JS[f'mcp{f}'][0],JS[f'pip{f}'][0],JS[f'dip{f}'][0],np.array(TIPS[f])] if f>1 else [JS['mcp1'][0],JS['ip1'][0],np.array(TIPS[1])];k=j;h=J[k];d1=U(J[k+1]-h);d0=U(h-J[k-1]);v=X0-h;s=np.where(v@U(d0+d1)>0,v@d1,v@d0);return s,np.linalg.norm(v-(v@d1)[:,None]*d1,axis=1)
def joint(f,j,back,ahead): s,r=along(f,j);on=(_fw[f]>.6)&(s>-back)&(s<ahead)&(r<20);return Part(on),s
HS,HU,_fo=(X0-W0)@side,(X0-W0)@up,-(X0-W0)@FD
_th=(SW*np.isin(SI,[IX[n] for n in NAMES if n in('mc1','pp1','dp1') or n[:3] in('cmc','ip1') or n[:4]=='mcp1'])).sum(1);_fa=(SW*np.isin(SI,[IX[n] for n in NAMES if n[:2] in('mp','dp') or n[:3]=='pip'])).sum(1)
KNUCK=Part((HU>36)&(_th<.5)&(_fa<.3));WRIST=Part((_fo<45)&(HU<30))
def swell(q,d,part,field,to,most=2.6):
    """lets the skin out by a field (0..1) until the part has a share "to" of its volume at rest"""
    V0=part(X0);v=skin(q,PT[:NS]+d);n=nor(v);a0,v0=0.,part(v)/V0;h=soft(field,4);h/=max(h.max(),1e-6);a=0.
    if v0>=to: return d,v0,0.
    a1=.6
    for _ in range(6):
        v1=part(v+n*(h*a1)[:,None])/V0;g=(v1-v0)/(a1-a0) if a1!=a0 else 1;a0,v0,a1=a1,v1,np.clip(a1+(to-v1)/max(g,1e-4),0,most)
    w=v+n*(h*a1)[:,None];B=turns(q);return d+np.linalg.solve(B,(w-v)[...,None])[...,0],part(w)/V0,a1
bend_side=lambda f,j:(X0-(JS[f'{["mcp","pip","dip"][j]}{f}'][0] if f>1 else JS['ip1'][0]))

# bends the template's hand to the pose of the bones
from joints2 import *
from ras import *
from sub import *
import mh,sys
K=1.07
# everything from here on in millimetres of the finished hand: the scan's man, 7 per cent larger
JJ={k:(c*K,a,r*K,e) for k,(c,a,r,e) in J.items()};TIP={f:ends(f'dp{f}')[1]*K for f in range(1,6)}
P,Q,UV,UQ,W,N,MJ,ME=mh.arm();P=P*[-1,1,1];Q=Q[:,::-1];UQ=UQ[:,::-1]
fl=np.array([-1,1,1.]);MJ={k[:-2]:v*fl for k,v in MJ.items()};ME={k[:-2]:v*fl for k,v in ME.items()}
w=lambda *s:W[:,[i for i,n in enumerate(N) if n.startswith(s)]].sum(1)
M=trimesh.Trimesh(P,tris(Q),process=False);nP=normals(P,tris(Q))
def tipof(f):
    v=P[w(f'finger{f}-3')>.5];h=MJ[f'finger{f}-3'];d=U(ME[f'finger{f}-3']-h);t=(v-h)@d;return h+d*t.max()
MT={f:tipof(f) for f in range(1,6)}
MWEB={}
for f in (2,3,4):
    d2=U(MJ[f'finger{f}-2']-MJ[f'finger{f}-1']);d3=U(MJ[f'finger{f+1}-2']-MJ[f'finger{f+1}-1'])
    def off(p,o,d): q=p-o;return np.linalg.norm(q-np.outer(q@d,d),axis=1)
    a,b=MJ[f'finger{f}-2'],MJ[f'finger{f+1}-2'];x=U(b-a);mid=(a+b)/2;far=off(P,a,d2)>6;s=np.abs((P-mid)@x-0)<4.5
    c=far&(off(P,b,d3)>6)&(w(f'finger{f}-1',f'finger{f+1}-1','meta','wrist')>.9);t=(P-mid)@U(d2+d3);s1=(off(P,a,d2)-off(P,b,d3));c&=np.abs(s1)<4;i=np.where(c)[0];i=i[np.argsort(-t[i])[:4]];MWEB[f]=P[i].mean(0);print('web',f,i,P[i[0]].round(1),'spread',np.ptp(P[i],0).round(1),'to pips',round(-t[i].mean(),1))
if __name__=='__main__':
    h=MJ['finger3-1'];wr=MJ['wrist'];d=U(h-wr);c=U(np.cross(d,MJ['finger2-1']-MJ['finger5-1']));ims=[]
    for s_ in (1,-1):
        s=Shot(700,760,h+d*20+c*600*s_,h+d*20,up=d,ortho=170);s.draw(P,tris(Q),alpha=1);s.z[:]=1e9
        for k,q in [*MJ.items(),*[(f'w{f}',q) for f,q in MWEB.items()],*[(f't{f}',q) for f,q in MT.items()]]:
            if k.startswith(('finger','w','t','meta')): b=trimesh.creation.icosphere(1,1.3);s.draw(b.vertices+q,b.faces,(.9,.1,.1) if k[0]=='f' else (.1,.2,.9))
        ims.append(s.out())
    save('v5.jpg',sheet(ims,2))

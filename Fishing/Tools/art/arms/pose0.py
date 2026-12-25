# the skeleton as it is modelled: the scan's, with the thumb set into the middle of its flesh
from joints2 import *
K=1.07
def rot_to(a,b):
    a,b=U(a),U(b);v=np.cross(a,b);c=a@b;X=np.array([[0,-v[2],v[1]],[v[2],0,-v[0]],[-v[1],v[0],0]]);return np.eye(3)+X+X@X/(1+c)
class Rigid:
    def __init__(s,R=np.eye(3),t=np.zeros(3)): s.R,s.t=R,t
    def __call__(s,p): return p@s.R.T+s.t
    @staticmethod
    def about(R,c): return Rigid(R,c-R@c)
    def then(s,o): return Rigid(o.R@s.R,o.R@s.t+o.t)
back1=U(np.array([-.74,.66,.1]));x1=J['ip1'][1];d1=axis('pp1');x1=U(x1-d1*(x1@d1))
side1=-x1 if x1@np.array([1,0,0])>0 else x1      # away from the fingers
c=J['cmc1'][0]*K;m=J['mcp1'][0]*K;i=J['ip1'][0]*K;tp=ends('dp1')[1]*K
m2=m+back1*4.0+side1*2.0;R1=Rigid.about(rot_to(m-c,m2-c),c);i1=R1(i[None])[0];want=i+back1*3.2+side1*2.6;R2=Rigid.about(rot_to(i1-R1(m[None])[0],want-R1(m[None])[0]),R1(m[None])[0]);T1=R1;T2=R1.then(R2)
THUMBSET={'mc1':T1,'pp1':T2,'dp1':T2}
def bone(k):
    v,f=B[k];v=v*K;return (THUMBSET[k](v) if k in THUMBSET else v),f
JS={}
for k,(c_,a,r,e) in J.items():
    c_=c_*K;T=THUMBSET.get({'mcp1':'mc1','ip1':'pp1'}.get(k))
    if T: c_=T(c_[None])[0];a=None if a is None else T.R@a
    JS[k]=(c_,a,r*K)
TIPS={f:ends(f'dp{f}')[1]*K for f in range(2,6)};TIPS[1]=T2(ends('dp1')[1][None]*K)[0]
if __name__=='__main__':
    print('thumb turned by',[round(float(np.degrees(np.arccos((np.trace(T.R)-1)/2))),1) for T in (T1,R2)])
    print({k:(v[0].round(1).tolist()) for k,v in JS.items()})

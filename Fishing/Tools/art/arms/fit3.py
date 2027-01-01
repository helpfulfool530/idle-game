# what the fit needs: distances from bones and from the scanned skin
from fit2 import *
import trimesh
# --- the template's landmarks -------------------------------------------------
h=MJ['finger3-1'];wr=MJ['wrist'];up=U(h-wr);pn=U(np.cross(up,MJ['finger2-1']-MJ['finger5-1']))
s=Shot(700,760,h+up*20+pn*600,h+up*20,up=up,ortho=170,ss=1);s.draw(P,tris(Q));tri=s.last[0]
F=tris(Q)
def pick(x,y):
    while tri[y,x]<0: y+=1
    return P[F[tri[y+2,x]]].mean(0)
WEB={2:pick(303,430),3:pick(404,430),4:pick(486,470),1:pick(176,590)}
palm=-pn
print('palm side',palm.round(2),'webs',{k:v.round(0) for k,v in WEB.items()})
ray=trimesh.Trimesh(P,F,process=False)
def reach(o,d,mesh=ray):
    p,_,_=mesh.ray.intersects_location([o],[d]);r=np.linalg.norm(p-o,axis=1) if len(p) else np.array([np.nan]);return r.max() if len(p) else np.nan
def section(o,x,b,mesh=ray): return reach(o,x,mesh),reach(o,-x,mesh),reach(o,b,mesh),reach(o,-b,mesh)      # sides, back, palm
# --- what a hand of the 50th percentile measures there, in mm: width, from the joint's middle to the back, and to the palm's side
SIZE={'base':(20.0,6.6,13.6),'pip':(21.0,7.0,12.4),'mid':(18.4,5.4,11.6),'dip':(18.4,5.2,10.3),'end':(17.2,3.9,9.6)};BIG={2:1.0,3:1.02,4:.96,5:.85}
THUMB={'base':(22.0,8.0,14.0),'pip':(23.0,7.8,12.6),'end':(22.0,4.6,11.6)}
A=[];B_=[]    # landmarks: on the template, on the hand
def frame(d,x): x=U(x-d*(x@d));b=np.cross(d,x);return x,b
info={}
for f in range(1,6):
    n=[f'finger{f}-{j}' for j in (1,2,3)]
    if f>1: mj=[MJ[n[1]],MJ[n[2]],MT[f]];bj=[JJ[f'pip{f}'][0],JJ[f'dip{f}'][0],TIP[f]];ax=[JJ[f'pip{f}'][1],JJ[f'dip{f}'][1]];md0=U(MJ[n[1]]-MJ[n[0]]);bd0=U(bj[0]-JJ[f'mcp{f}'][0])
    else: mj=[MJ[n[1]],MJ[n[2]],MT[1]];bj=[JJ['mcp1'][0],JJ['ip1'][0],TIP[1]];ax=[JJ['ip1'][1]]*2;md0=U(MJ[n[1]]-MJ[n[0]]);bd0=U(bj[0]-JJ['cmc1'][0])
    md=[md0,U(mj[1]-mj[0]),U(mj[2]-mj[1])];bd=[bd0,U(bj[1]-bj[0]),U(bj[2]-bj[1])]
    # the template's sideways: across the finger and in the plane of the nails, taken from the bend of its joints and from the palm
    if f>1: mx=U(np.cross(md[1],palm))
    else:
        c=[N.index('finger1-3.R')];v=P[W[:,c[0]]>.6];d=md[2];q=v-v.mean(0);q=q-np.outer(q@d,d);mx=np.linalg.svd(q,full_matrices=False)[2][0]
    info[f]=(mj,bj,md,bd,mx,ax)
if __name__=='__main__':
    for f in range(1,6):
        mj,bj,md,bd,mx,ax=info[f]
        for name,o,d in (('pip',mj[0],U(md[0]+md[1])),('mid',(mj[0]+mj[1])/2,md[1]),('dip',mj[1],U(md[1]+md[2])),('end',(mj[1]*.55+mj[2]*.45),md[2])):
            x,b=frame(d,mx);b=b if b@palm<0 else -b;print(f,name,np.round(section(o,x,b),1),end=' | ')
        print('mx',mx.round(2))

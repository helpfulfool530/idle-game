from shapes import *
from ras import *
from skimage.measure import marching_cubes
Z=np.load('shapes.npz');ims=[]
def thingmesh(h,n=111,w=100.):
    R_,o=h.place(h.z);st=2*w/(n-1);g=np.stack(np.meshgrid(*[np.arange(n)*st-w]*3,indexing='ij'),-1).reshape(-1,3);p=g@R_.T+o;d=h.dist(p,h.z).reshape((n,)*3);tv,tf,_,_=marching_cubes(d,0);return (tv*st-w)@R_.T+o,tf
if __name__=='__main__':
    from holds import at,sideU,upU,backU
    for n in ('seat','butt','oar','knob'):
        h=held(n);v=tou(skin(h.Q,PT[:NS]+Z[n]));tv,tf=thingmesh(h)
        for e in ((-.5,.3,1.),(.9,.3,.6),(-.1,.4,-1.)): e=sideU*e[0]+upU*e[1]-backU*e[2];c_=at(5,80,-20);s=Shot(700,700,c_+U(e)*700,c_,up=upU*.99+sideU*.1,ortho=140);s.draw(tv,tf,(.45,.5,.55));s.draw(v,F,light=(-.55,-.45,-.7));ims.append(s.out())
    save('h2.jpg',sheet(ims,3))

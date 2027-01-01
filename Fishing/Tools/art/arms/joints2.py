# the other joints: thumb, wrist, elbow, and what lies between them
from joints import *
def contact(a,b,mm=2.5):
    """the middle and the normal of the place where two bones meet"""
    pa,na=dense(*B[a],9000);pb,nb=dense(*B[b],9000);d,i=cKDTree(pb).query(pa);m=d<max(mm,np.percentile(d,1.5));return (pa[m].mean(0)+pb[i[m]].mean(0))/2,U(na[m].mean(0)),m.sum()
def ballfit(p,R0,c0,fs=.5):
    f=lambda q:np.concatenate([np.linalg.norm(p-q[:3],axis=1)-q[3],[(q[3]-R0)*1]]);s=least_squares(f,[*c0,R0],loss='soft_l1',f_scale=fs);return s.x[:3],s.x[3],np.median(np.abs(f(s.x)[:-1]))
if True:
    v,_=B['radius'];z=v[:,2]
    # The radius's head: the round disc at its upper end. The ulna's head: the round lower end.
    p,n=dense(*B['radius'],20000);h=p[:,2]>z.max()-9;rh=np.r_[ (lambda q:least_squares(lambda c:np.hypot(q[:,0]-c[0],q[:,1]-c[1])-c[2],[*q[:,:2].mean(0),11],loss='soft_l1',f_scale=.4).x)(p[h&(np.abs(n[:,2])<.5)])];RH=np.array([rh[0],rh[1],z.max()-1]);
    v,_=B['ulna'];z=v[:,2];p,n=dense(*B['ulna'],20000);uz=z.min()+9;s=(np.abs(p[:,2]-uz)<4)&(np.abs(n[:,2])<.6);uh=least_squares(lambda c:np.hypot(p[s][:,0]-c[0],p[s][:,1]-c[1])-c[2],[*p[s][:,:2].mean(0),8],loss='soft_l1',f_scale=.4).x;UH=np.array([uh[0],uh[1],uz])
    J['radhead']=(RH,None,rh[2],0);J['ulnhead']=(UH,None,uh[2],0)
    p,n=dense(*B['capitate'],9000);top=p[:,2]>p[:,2].max()-7;c,r,e=ballfit(p[top&(n[:,2]>-.1)],6.5,p[top].mean(0)-[0,0,4]);J['wrist']=(c,None,r,e)
    # elbow: a line through the middle of the trochlea and of the capitellum
    p,n=dense(*B['humerus'],40000);lo=p[:,2].min();s=(p[:,2]<lo+26);q=p[s];nq=n[s];
    def f(x):
        a=U(np.array([1,x[0],x[1]]));c=np.array([-215,x[2],x[3]]);r=q-c;w=r@a;r=r-np.outer(w,a);return np.linalg.norm(r,axis=1)-x[4]-x[5]*w
    m=(nq[:,2]<.3);q,nq=q[m],nq[m];s=least_squares(f,[0,0,-70,lo+12,10,0],loss='soft_l1',f_scale=.6);x=s.x;a=U(np.array([1,x[0],x[1]]));J['elbow']=(np.array([-215,x[2],x[3]]),-a,x[4],np.median(np.abs(f(x))))
    c,n1,k=contact('mc1','trapezium');J['cmc1']=(c,None,0,0)
    for f_,a_ in ((4,'hamate'),(5,'hamate')): J[f'cmc{f_}']=(contact(f'mc{f_}',a_)[0],None,0,0)
    s0=U(np.cross(axis('mc1'),J['mcp1'][0]-J['cmc1'][0]+np.array([0,0,1e-9])))
    # thumb: width of the head of the first phalanx gives its hinge
    p,n=dense(*B['pp1'],9000);d=axis('pp1');t=(p-p.mean(0))@d;hd=p[t>t.max()-8];e=hd-hd.mean(0);e=e-np.outer(e@d,d);wide=np.linalg.svd(e,full_matrices=False)[2][0];wide=wide if wide@[0,-1,0]<0 else -wide
    J['ip1']=hinge('pp1',wide,4.4)
    p,n=dense(*B['mc1'],9000);d=axis('mc1');t=(p-p.mean(0))@d;hd=p[t>t.max()-9];e=hd-hd.mean(0);e=e-np.outer(e@d,d);wide1=np.linalg.svd(e,full_matrices=False)[2][0]
if __name__=='__main__':
    for k in ('radhead','ulnhead','wrist','elbow','cmc1','cmc4','cmc5','mcp1','ip1'): c,a,r,e=J[k];print(k,c.round(1),None if a is None else a.round(2),'r',round(r,1),'err',round(e,2))
    print('width of mc1 head',wide1.round(2),'pp1 head',wide.round(2),'axis pp1',axis('pp1').round(2),'dp1',axis('dp1').round(2))
    print('forearm',np.linalg.norm(J['elbow'][0]-J['wrist'][0]),'radhead-ulnhead',np.linalg.norm(RH-UH),'upper arm',B['humerus'][0][:,2].max()-J['elbow'][0][2])
    s=[np.linalg.norm(J['wrist'][0]-J['mcp3'][0]),np.linalg.norm(J['mcp3'][0]-J['pip3'][0]),np.linalg.norm(J['pip3'][0]-J['dip3'][0]),np.linalg.norm(J['dip3'][0]-ends('dp3')[1])];print('middle finger chain',np.round(s,1),sum(s))
    from ras import *
    ims=[]
    for e,at,o in (((-262,-900,745),(-262,-140,745),190),((-900,-150,745),(-262,-140,745),190),((-222,-900,1040),(-222,-70,1040),130),((-222,-70,300),(-222,-70,1040),130)):
        s=Shot(560,640,e,at,ortho=o,up=(0,0,1) if e[2]!=300 else (0,1,0))
        for k,(v,f) in B.items(): s.draw(v,f,(.9,.87,.76),.45,ghost=True)
        for k,(c,a,r,e) in J.items():
            q=trimesh.creation.icosphere(1,1.6);s.z[:]=1e9;s.draw(q.vertices+c,q.faces,(.9,.1,.1))
            if a is not None: q=trimesh.creation.cylinder(.5,40,segment=[c-a*14,c+a*14]);s.draw(np.array(q.vertices),q.faces,(.1,.3,.9))
        ims.append(s.out())
    save('v3.jpg',sheet(ims,4))

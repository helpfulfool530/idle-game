# one sheet that shows what lies in the arm: its skin, its muscles and its bones, from the back, from the palm and in three holds
import sys
from look_holds import *
from joints import dense
import cv2
smo=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((np.asarray(x,float)-a)/(b-a),0,1))
seg=lambda p,a,b:(lambda d:(lambda t:(np.linalg.norm(p-a-t[:,None]*d,axis=1),t))(np.clip(((p-a)@d)/(d@d),0,1)))(b-a)
def thumbwarp(v):      # as in relief.py: the thumb's flesh goes with its bones
    r=[np.array(a) for a in (ends('mc1')[0]*K,ends('mc1')[1]*K,ends('dp1')[1]*K)];d1,t1=seg(v,r[0],r[1]);d2,t2=seg(v,r[1],r[2]);d=np.minimum(d1,d2);near=1-smo(9,24,d);k1=near*smo(0,.5,np.where(d1<d2,t1,1));k2=near*np.where(d2<d1,smo(-.05,.2,t2),smo(.85,1.1,t1))
    a,b=T1(v),T2(v);k1,k2=k1[:,None],k2[:,None];return v*(1-k1)+(a*(1-k2)+b*k2)*k1
tree=cKDTree(PT[USED]);WU=WR[USED];BV=np.vstack([bone(k)[0] for k in BONE if k!='humerus']);BT=cKDTree(BV)
MUS=[]
for k in MUSCLE:
    if k in('BBl','BBs','TRl','TRo','TRm','IOM'): continue
    v,f=obj(MUSCLE[k]);v=thumbwarp(v*K);d,i=tree.query(v,6);w=1/np.maximum(d,.3)**2;w/=w.sum(1,keepdims=True);W_=np.einsum('nk,nkj->nj',w,WU[i]);I_,G_=convert(v,W_,4)
    # thin parts are tendon, thick ones flesh
    n=normals(v,f);p,q_=v,n
    c,ci=cKDTree(p).query(v,60);opp=(q_[ci]*n[:,None]).sum(2)<-.5;th=np.where(opp,c,99).min(1);th=np.where(th>90,12,th)
    from scipy.sparse import csr_matrix
    e=np.vstack([f[:,[0,1]],f[:,[1,2]],f[:,[2,0]]]);A_=csr_matrix((np.ones(len(e)*2),(np.r_[e[:,0],e[:,1]],np.r_[e[:,1],e[:,0]])),(len(v),)*2);g=np.maximum(np.asarray(A_.sum(1)).ravel(),1)
    for _ in range(12): th=.5*th+.5*(A_@th)/g
    red=smo(3.4,6.5,th)[:,None]
    if k in('FR','PTh','PTu','SUP','PQ','APB','OP','DI','PI','ADPo','ADPt','FPBa','FPBb','ADM','FDMB','ODM'): red=np.maximum(red,.85)
    MUS.append((v,f,I_,G_,np.array([.90,.86,.76])*(1-red)+np.array([.66,.22,.19])*red))
Uv=np.load('uv.npz');vi,uv,qv=Uv['vi'],Uv['uv'],Uv['qv'];TV=np.vstack([qv[:,[0,1,2]],qv[:,[0,2,3]]]);TX=np.load('paint_small.npz')['c']**.92
LIGHT=(-.55,-.45,-.7)
def painted(s,v):
    n=normals(v,F)[vi];x=v[vi];s.draw(x,TV,(1,1,1),n=n,light=LIGHT,spec=0);tri,ba,m=s.last;t=TV[tri[m]];b=ba[m];w=np.stack([1-b.sum(1),b[:,0],b[:,1]],1);u=np.einsum('ij,ijk->ik',w,uv[t]);h,wd=TX.shape[:2]
    x_,y_=u[:,0]*wd-.5,u[:,1]*h-.5;i0,j0=np.floor(x_).astype(int),np.floor(y_).astype(int);fx,fy=(x_-i0)[:,None],(y_-j0)[:,None];G=lambda j,i:TX[np.clip(j,0,h-1),np.clip(i,0,wd-1)];c=(G(j0,i0)*(1-fx)+G(j0,i0+1)*fx)*(1-fy)+(G(j0+1,i0)*(1-fx)+G(j0+1,i0+1)*fx)*fy
    s.img[m]*=c*1.12
def three(q,shape,e,at_,W,H,o,up_,thing=None,flip=False):
    v=skin(q,PT[:NS]+shape);out=[]
    for kind in range(3):
        s=Shot(W,H,at_+U(e)*900,at_,up=up_,ortho=o,ss=2);s.img[:]=np.array([.965,.955,.93])
        if thing is not None: s.draw(thing[0],thing[1],(.40,.44,.47),light=LIGHT)
        if kind==0: painted(s,v)
        else:
            for bv,bf in bones(q): s.draw(bv,bf,(.93,.89,.79),light=LIGHT)
            if kind==1:
                for mv,mf,I_,G_,c in MUS: s.draw(skin(q,mv,I_,G_),mf,c,light=LIGHT)
            s.z[:]=1e9;s.draw(v,F,(.80,.60,.50),ghost=True,alpha=.42 if kind==2 else .30,light=LIGHT)
        im=s.out();out.append(im[:,::-1].copy() if flip else im)
    return out
if __name__=='__main__':
    zero=np.zeros((NS,3));big=[];c=W0+up*18;o=205
    for e in (back,-back): big+=three({},zero,e,c-FD*28,440,900,190,up)
    mid=W0+up*62-back*22;small=[]
    for n,e,fl in (('seat',side*.62-back*.55+up*.12,False),('knob',side*.75+back*.45-up*.1,True),('oar',back*.8+side*.45-up*.15,False)):
        h=held(n);tv,tf=thingmesh(h);small+=three(h.Q,Z[n],e,mid,880,640,190,up,(tv@C_,tf),fl)
    f_=cv2.FONT_HERSHEY_DUPLEX;put=lambda im,t,x,y,s=.8,c=(40,36,32):(cv2.rectangle(im,(x-8,y-24),(x+cv2.getTextSize(t,f_,s,1)[0][0]+8,y+10),(246,243,237),-1),cv2.putText(im,t,(x,y),f_,s,c,1,cv2.LINE_AA))
    top=np.hstack(big);rows=[np.hstack(small[i:i+3]) for i in range(0,9,3)]
    for i,t in enumerate(('Back: skin','muscles, tendons','bones','Palm: skin','muscles, tendons','bones')): put(top,t,i*440+14,34)
    for r,t in zip(rows,('Rod: the foot of the reel between middle and ring finger','Reel: the knob between thumb and first finger','Oar')): put(r,t+': skin',14,34);put(r,'muscles, tendons',894,34);put(r,'bones',1774,34)
    all_=np.vstack([top]+rows);foot=np.full((54,all_.shape[1],3),245,np.uint8);put(foot,'Bones and muscles: BodyParts3D, (c) The Database Center for Life Science licensed under CC Attribution 4.0 International. Scaled 1.07 to a man of middle height.',14,34,.62)
    all_=np.vstack([all_,foot]);cv2.imwrite('xray.jpg',all_[...,::-1],[cv2.IMWRITE_JPEG_QUALITY,86]);import os;print(all_.shape,os.path.getsize('xray.jpg')//1024,'KB')

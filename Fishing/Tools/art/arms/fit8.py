# fourth step: evened
from fit7 import *
# --- round finger ends, soft joints
x=np.load('v_shape.npy');CH={f:chain(f) for f in range(1,6)}
def ends_(t,c,T,X,B,s): return t
def pure(x):
    """every finger as sections along its bones, with a round end; only how the net of places lies on it comes from the template"""
    x=x.copy()
    for f in range(1,6):
        ch=CH[f];(fw,fk,fp),t0,t1=sizes(f,ch[5]);s=ch[5];end=s[-1];tc=end-float(fw(t1))/2*(1.25 if f>1 else 1.2)
        for _ in range(8):      # the end begins where its round fits the last section
            tc=end-float(fw(np.clip(tc,t0,t1)))/2*(1.25 if f>1 else 1.2)
        tt,C,Xx,Bb=local(x,ch);m=(who==f)&(tt>t0-6)&((wt(f'finger{f}')>.3)|(tt>t0+12));i=np.where(m)[0];q_=x[i]-C[i];a=(q_*Xx[i]).sum(1);b=(q_*Bb[i]).sum(1);th=np.arctan2(b,a);tc_=np.clip(tt[i],t0,min(tc,t1));sec=lambda t:1/((np.abs(np.cos(th))/(fw(t)/2))**2.25+(np.abs(np.sin(th))/np.where(b>0,fk(t),fp(t)))**2.25)**(1/2.25)
        y=C[i]+(np.cos(th)*sec(tc_))[:,None]*Xx[i]+(np.sin(th)*sec(tc_))[:,None]*Bb[i]
        j=min(int(round(tc/.5)),len(ch[0])-1);O=ch[1][j];T_=ch[2][j];X_=ch[3][j];B2=ch[4][j];w_=float(fw(min(tc,t1)))/2;hk=float(fk(min(tc,t1)));hp=float(fp(min(tc,t1)));q2=x[i]-O;l=(end-tc)*1.0;c=np.stack([q2@X_/w_,np.where(q2@B2>0,q2@B2/hk,q2@B2/hp),np.maximum(0,q2@T_)/l],1);r=(np.abs(c)**2.25).sum(1)**(1/2.25);y2=O+q2/np.maximum(r,1e-6)[:,None];e=smo(tc-.5,tc+.5,tt[i])[:,None];y=y*(1-e)+y2*e
        z=np.zeros(nv);z[i]=smo(t0-6,t0+10,tt[i]);z=np.where(z>.999,1,soften(z,12));d=np.zeros((nv,3));d[i]=y-x[i];x=x+d*z[:,None]
    return x
Lp=sp.diags(1/dg)@A_-sp.eye(nv);Bi=(Lp.T@Lp).tocsc()
def bridge(u,known,weak=1e-6):
    """carries a movement smoothly over all places where it is not known"""
    f_=np.where(~known)[0];c_=np.where(known)[0];M_=(Bi+sp.eye(nv)*weak).tocsr();A1=M_[f_][:,f_].tocsc();r=-M_[f_][:,c_]@u[c_];lu=sla.splu(A1);u=u.copy();u[f_]=np.stack([lu.solve(r[:,i]) for i in range(3)],1);return u
x0=np.load('v_fit.npy');far=np.zeros(nv)-99
xp=x0.copy();
def own(x):
    o=np.zeros(nv,bool)
    for f in range(1,6):
        tt,_,_,_=local(x,CH[f]);s=CH[f][5];o|=(who==f)&(tt>(s[2]-10.5 if f>1 else s[1]+11))&((wt(f'finger{f}')>.6))
    return o
def strip(x,xf,own_):
    """the back of each finger from its knuckle on: skin and tendon lie close on the bone"""
    for f in range(1,6):
        ch=CH[f];s=ch[5];b_=BIG.get(f,1);tt,C,Xx,Bb=local(x,ch);q_=x-C;a=(q_*Xx).sum(1);b=(q_*Bb).sum(1);th=np.degrees(np.arctan2(b,a))
        if f>1: r=np.array([(s[1]-7,23*b_,11.2*b_),(s[1],22.6*b_,11.0*b_),(s[1]+9,21.8*b_,9.2*b_),(s[1]+18,20.6*b_,7.6*b_),(s[2]-12,20.0*b_,6.6*b_),(s[2]-6,20.6*b_,6.7*b_)]);t0,t1=s[1]-5,s[2]-10
        else: r=np.array([(s[1]-28,25,10.5),(s[1]-14,24,9.6),(s[1],25,10.8),(s[1]+6,24,9.4),(s[1]+12,22.8,8.1)]);t0,t1=s[1]-12,s[1]+11.2
        w_,k_=[PchipInterpolator(r[:,0],r[:,i]) for i in (1,2)];m=(who==f)&(np.abs(th-90)<42)&(tt>t0)&(tt<t1)&~own_&(b>0);tc=np.clip(tt[m],r[0,0],r[-1,0]);c_,s_=np.cos(np.radians(th[m])),np.sin(np.radians(th[m]));R=1/((np.abs(c_)/(w_(tc)/2))**2.1+(np.abs(s_)/k_(tc))**2.1)**(1/2.1);xf[m]=C[m]+Xx[m]*(c_*R)[:,None]+Bb[m]*(s_*R)[:,None];own_|=m
fk_=own(vt);pk=k>.985
xf=pure(vt);xf=pure(xf)
for _ in range(3): xf=np.where(fk_[:,None],pure(soften(xf,3)),xf)
own0=fk_.copy();strip(vt,xf,fk_);st_=(fk_&~own0).astype(float);fk_=own0
def inner(m,n): 
    """0 at the edge of a mask, growing to 1 inside it"""
    k=soften(m.astype(float),n);return np.clip((k-.55)/.4,0,1)*m
wf=np.where(own0,1.,0);wf=np.where(own0,.02+.98*inner(own0|(st_>0),6),0);ws=inner(st_>0,14)**2*.02;back_=np.zeros(nv)
for f in range(1,6): m_=who==f;_,C_,X_,B_=local(vt,CH[f]);back_[m_]=smo(-1,5,((vt-C_)*B_).sum(1))[m_]
wp=inner(k>.45,10)**2*.05*(1-np.clip(soften(st_,60)*30,0,1)*back_)
W=wf*2+ws+wp;tg=np.where((st_>0)[:,None]|own0[:,None],xf,x0);A1=(Bi+sp.diags(W+1e-7)).tocsc();lu=sla.splu(A1);rh=(tg-vt)*W[:,None];u=np.stack([lu.solve(rh[:,i]) for i in range(3)],1);x=vt+u
# the outer side of the index knuckle: head of the bone, its bands, the first muscle between the bones
a_,b_=JS['mcp2'][0],JS['mcp5'][0];o_=(a_+b_)/2;X_=U(a_-b_);n1=U(np.cross(X_,np.cross(U(JS['wrist'][0]-(JS['mcp3'][0]+JS['mcp4'][0])/2),X_)));tq=(x-o_)@n1;xq=(x-o_)@X_
g_=np.exp(-np.abs((tq-5)/15)**2.6)*smo(20,42,xq)*(wt('finger1')<.05);g_=soften(g_,30);x=x+X_*(4.6*g_)[:,None]
def taubin(x,n,a=1.0,b=-.53):
    for i in range(n): x=soften(x,1,a);x=x+b/.5*(soften(x,1)-x)
    return x
x=taubin(x,24);print('miss own',np.percentile(np.linalg.norm(x-tg,axis=1)[own0],[50,95,100]).round(2),'strip',np.percentile(np.linalg.norm(x-tg,axis=1)[st_>0],[50,95,100]).round(2),'palm',np.percentile(np.linalg.norm(x-tg,axis=1)[wp>.03],[50,95,100]).round(2))
np.save('v_smooth.npy',x)
if __name__=='__main__':
    views(x,F,'v10.jpg');views(x,F,'v10b.jpg',o=np.array([-300,-175,745.]),ortho=95);import cv2;cv2.imwrite('v7c.jpg',np.vstack([cv2.imread('v10.jpg')[80:700],cv2.imread('v10b.jpg')]))

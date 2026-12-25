# third step: fingers, webs, and pads
from fit6 import *
from scipy.interpolate import PchipInterpolator
vt=np.load('v_tps.npy');x=np.load('v_fit.npy')
A_=sp.csr_matrix((np.ones(len(E_)*2),(np.r_[E_[:,0],E_[:,1]],np.r_[E_[:,1],E_[:,0]])),(nv,nv));dg=np.asarray(A_.sum(1)).ravel()
def soften(u,n,m=1.0):
    m=np.broadcast_to(m,nv)[:,None] if u.ndim>1 else np.broadcast_to(m,nv)
    for _ in range(n): u=u*(1-.5*m)+.5*m*((A_@u)/(dg[:,None] if u.ndim>1 else dg))
    return u
k=follow(vt);band=np.clip(4*k*(1-k)*1.6,0,1);band=np.maximum(band,.0);u=soften(x-vt,260,band);x=vt+u
# --- the fingers: sections of known size along the bones, over which the template's small forms are laid
def chain(f):
    """points, ways, sidewards and backs along a finger, every half millimetre from behind the knuckle to the tip"""
    r=[np.array(a) for a in RAY[f]];r[-1]=r[-1]+U(r[-1]-r[-2])*PULP;s=np.r_[0,np.cumsum([np.linalg.norm(b-a) for a,b in zip(r,r[1:])])];n=len(r)
    t=np.arange(0,s[-1],.5);c=np.stack([np.interp(t,s,np.array(r)[:,i]) for i in range(3)],1)
    from scipy.ndimage import gaussian_filter1d as g1;c2=g1(c,11,axis=0,mode='nearest');c2[:4]=c[:4];c2[-10:]=c[-10:]*1;c2=g1(c2,2,axis=0,mode='nearest');T=np.gradient(c2,axis=0);T/=np.linalg.norm(T,axis=1)[:,None]
    ks=[(BK[f,'pip'],s[-3] if f==1 and False else (s[1] if f==1 else s[2])),(BK[f,'dip'],s[2] if f==1 else s[3])];X0=np.stack([np.interp(t,[a[1] for a in ks],[a[0][2][i] for a in ks]) for i in range(3)],1);X0-=T*(X0*T).sum(1)[:,None];X0/=np.linalg.norm(X0,axis=1)[:,None];return t,c2,T,X0,np.cross(X0,T),s
#            place along: behind the middle joint, at it, ... ; width, back, palm's side
def sizes(f,s):
    b=BIG.get(f,1)
    if f==1: rows=[(s[1]-2,26.0,10.5,15.5),(s[1]+9,23.0,8.4,14.6),((s[1]+s[2])/2+1,21.8,7.4,13.6),(s[2],23.8,7.6,12.8),(s[2]+7,23.4,6.2,12.6),(s[2]+14,22.6,5.0,11.9),(s[2]+22,20.4,4.0,10.2)]
    else: L_=s[4]-s[3];rows=[(s[2]-23,21.4*b,7.8*b,14.6*b),(s[2]-12,20.0*b,6.6*b,13.9*b),(s[2]-1,21.2*b,7.0*b,12.6*b),((s[2]+s[3])/2,18.7*b,5.5*b,11.9*b),(s[3],18.5*b,5.1*b,10.5*b),(s[3]+L_*.34,17.9*b,4.5*b,10.5*b),(s[3]+L_*.62,16.8*b,3.9*b,9.6*b)]
    r=np.array(rows);return [PchipInterpolator(r[:,0],r[:,i],extrapolate=False) for i in (1,2,3)],r[0,0],r[-1,0]
def local(x,ch):
    t,c,T,X0,B0,s=ch;d,i=cKDTree(c).query(x);i=np.clip(i,1,len(t)-2);d_=x-c[i];sh=(d_*T[i]).sum(1);tt=t[i]+sh;f_=np.clip(tt/.5,0,len(t)-1.001);j=f_.astype(int);h=(f_-j)[:,None];C=c[j]*(1-h)+c[j+1]*h;Xx=X0[j]*(1-h)+X0[j+1]*h;Bb=B0[j]*(1-h)+B0[j+1]*h;return tt,C,Xx,Bb
who,t_,_=rays(x)
from scipy.ndimage import gaussian_filter
from scipy.ndimage import map_coordinates
n_=normals(x,F);n_=n_*np.sign((n_*(x-np.array([-290,-150,790.]))).sum(1).mean())
for f in range(1,6):
    ch=chain(f);(fw,fk,fp),t0,t1=sizes(f,ch[5]);tt,C,Xx,Bb=local(x,ch);fing=(who==f)&(tt>t0-6)&((wt(f'finger{f}')>.3)|(tt>t0+12));i=np.where(fing)[0];q_=x[i]-C[i];a=(q_*Xx[i]).sum(1);b=(q_*Bb[i]).sum(1);r=np.hypot(a,b);th=np.arctan2(b,a);tc=np.clip(tt[i],t0,t1);Tn=np.cross(Xx[i],Bb[i]);Tn=np.abs((n_[i]*Tn).sum(1))
    W_=fw(tc)/2;Hh=np.where(b>0,fk(tc),fp(tc));e=np.where(b>0,2.25,2.15);want=1/((np.abs(np.cos(th))/W_)**e+(np.abs(np.sin(th))/Hh)**e)**(1/e)
    nt,na=int((tt[i].max()-tt[i].min())/1)+3,72;ti=(tt[i]-tt[i].min())/1;ai=(th+np.pi)/(2*np.pi)*na;S1=np.zeros((nt,na));S0=np.zeros((nt,na));u_=(Tn<.55)&(tt[i]<t1+1.5);np.add.at(S1,(ti.astype(int)[u_],ai.astype(int)[u_]%na),(want/r)[u_]);np.add.at(S0,(ti.astype(int)[u_],ai.astype(int)[u_]%na),1)
    g=lambda z:gaussian_filter(z,(2.4,4),mode=('nearest','wrap'));R=g(S1)/np.maximum(g(S0),1e-9);R=np.where(g(S0)>1e-5,R,1);R=np.clip(R,.72,1.35);R=gaussian_filter(R,(1.5,2),mode=('nearest','wrap'))
    ed=int(t1-tt[i].min());R[ed+1:]=R[ed:ed+1]      # the round end keeps the measure of the last section
    k_=map_coordinates(np.pad(R,((0,0),(1,1)),mode='wrap'),[ti,ai+.5],order=1,mode='nearest');z=np.zeros(nv);z[i]=smo(t0-6,t0+10,tt[i]);z=soften(z,12);d=np.zeros((nv,3));d[i]=q_*(k_-1)[:,None];x=x+d*z[:,None];print(f,'scale',np.percentile(k_,[2,50,98]).round(3))
who,t_,_=rays(x);zone=np.exp(-((t_-10)/14)**2)*(who>1)*.6;x=x+ (soften(x,10,zone)-x)
np.save('v_shape.npy',x)
if __name__=='__main__':
    views(x,F,'v9.jpg');views(x,F,'v9b.jpg',[(*bone(k),(.9,.87,.76)) for k in BONE if k not in('humerus',)])

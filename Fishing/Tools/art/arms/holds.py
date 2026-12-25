# how the hand lies on each thing that it holds: found by the skin's own distance from it
from weights import *
from things import *
import json,time
C_=np.array([[-1,0,0],[0,0,1.],[0,-1,0]])         # from the body's own measure to the game's: right, up, ahead
tou=lambda p:np.asarray(p)@C_.T
sideU,upU,backU=tou(side),tou(up),tou(back)
hub=np.array([IX['hand']]);DN=np.argmax(np.eye(NB)[SI].transpose(0,2,1)@SW[...,None],1)[:,0] if False else SI[np.arange(NS),np.argmax(SW,1)]
N_=normals_=None
from ras import normals
Fs=F[F.max(1)<NS];NR=normals(PT[:NS],Fs);NR*=np.sign((NR*(PT[:NS]-W0)).sum(1).mean())
def rigid_of(names):
    m=np.zeros(NS)
    for n in names: m+=(SW*(SI==IX[n])).sum(1)
    return m
def patch(bones,way,least=.72,cond=None):
    """places of the skin that belong to these bones and look one way"""
    m=(rigid_of(bones)>.6)&(NR@U(way)>least)
    if cond is not None: m&=cond(PT[:NS])
    return np.where(m)[0]
DIRS={}
for f in range(2,6): DIRS[f'pp{f}']=seg_(JS[f'mcp{f}'][0],JS[f'pip{f}'][0]);DIRS[f'mp{f}']=seg_(JS[f'pip{f}'][0],JS[f'dip{f}'][0]);DIRS[f'dp{f}']=seg_(JS[f'dip{f}'][0],TIPS[f])
DIRS['pp1']=d2;DIRS['dp1']=seg_(JS['ip1'][0],TIPS[1]);DIRS['mc1']=u1
JO={'pp':'mcp','mp':'pip','dp':'dip'}
PAD={}
for f in range(2,6):
    for k in ('pp','mp','dp'): PAD[f'{k}{f}']=patch([f'{k}{f}'],np.cross(AX[f'{JO[k]}{f}'],DIRS[f'{k}{f}']))
PAD['pp1']=patch(['pp1'],np.cross(AX['mcp1'],d2));PAD['dp1']=patch(['dp1'],np.cross(AX['ip1'],DIRS['dp1']))
hs=lambda p:(p-W0)@side;hu=lambda p:(p-W0)@up
PAD['heads']=patch(['hand','mc4','mc5'],-back,.7,lambda p:(hu(p)>55)&(hu(p)<88));PAD['heel']=patch(['hand','mc4','mc5'],-back,.6,lambda p:(hu(p)<48)&(hs(p)<-4));PAD['ball']=patch(['mc1','hand'],-back,.3,lambda p:(hu(p)<45)&(hu(p)>5)&(hs(p)>6))
SUB=np.where((PT[:NS,2]<W0[2]+30))[0][::3]
PAD['ix']=patch(['mp2','dp2','dip2h','pip2h'],AX['pip2'],.8)
ALLP=np.unique(np.concatenate([SUB]+list(PAD.values())));POS={v:i for i,v in enumerate(ALLP)};PADI={k:np.array([POS[a] for a in v]) for k,v in PAD.items()}
pA,iA,wA=PT[ALLP],SI[ALLP],SW[ALLP]
DEF={}          # the hand at ease: what a joint would like, measured from the rest pose, and how much it minds
for f in range(2,6): DEF[f'ms{f}']=(0,4.0);DEF[f'mf{f}']=(35,22);DEF[f'pf{f}']=(45,24)
DEF.update({'c4':(3,3),'c5':(7,5),'tcf':(5,12),'tcs':(12,14),'tcr':(0,7),'tmf':(12,16),'tif':(18,20)})
FREE=['c4','c5']+[f'{j}{f}' for f in range(2,6) for j in ('mf','ms','pf')]+['tcf','tcs','tcr','tmf','tif']
def couple(q):
    for f in range(2,6): q[f'df{f}']=min(78,.62*(q[f'pf{f}']+REST[f'pf{f}'])-REST[f'df{f}']+q.get(f'dx{f}',0))
    return q
# places on the bones of fingers and palm: they keep off the held thing by the flesh between
from joints import dense as _dense
_bk=[k for k in BONEOF if k[:2] in('pp','mp','dp') or k in('mc1','mc2','mc3','mc4','mc5')];_bv=[_dense(*bone(k),70)[0] for k in _bk];BPT=np.vstack(_bv);BIX=np.concatenate([np.full(len(v),IX[BONEOF[k]]) for k,v in zip(_bk,_bv)]);BGAP=2.6
def bonepts(A,t): return np.einsum('nij,nj->ni',A[BIX],BPT)+t[BIX]
RAD={'pp':9.6,'mp':8.9,'dp':8.2};SZ={2:1,3:1.03,4:.97,5:.86}
def segs(A,t):
    o={}
    for f in range(2,6):
        J_=[JS[f'mcp{f}'][0],JS[f'pip{f}'][0],JS[f'dip{f}'][0],TIPS[f]]
        for a,k in enumerate(('pp','mp','dp')):
            i=IX[f'{k}{f}'];p=np.array([J_[a]+(J_[a+1]-J_[a])*s for s in (.25,.5,.75,1.)]);o[k,f]=p@A[i].T+t[i]
    return o
class Hold:
    def __init__(s,name,thing,R0,c0,touch,q0={},mirror=False,free=(8,8,8,14,14,14),comfort={},deep=.9,along=None,gap=None,meet=None,core=None):
        s.core=core or thing;s.hard=.35 if name!='knob' else .8;s.along,s.gap,s.meet=along,gap,meet
        """thing in its own space (game's measure, mm); R0,c0: how that space lies in the hand's (columns: its axes); touch: {part: wanted distance}"""
        s.name,s.thing,s.R0,s.c0,s.touch,s.q0,s.mirror,s.free,s.deep=name,thing,np.array(R0,float),np.array(c0,float),touch,q0,mirror,np.array(free,float),deep;s.want={**{k:DEF[k] for k in FREE},**comfort}
    def place(s,z): return Ro.from_rotvec(np.radians(z[3:6])).as_matrix()@s.R0,s.c0+z[:3]
    def dist(s,pU,z,core=False):
        R_,c=s.place(z);p=(pU-c)@R_
        if s.mirror: p=p*[-1,1,1]
        return (s.core if core else s.thing)(p)
    def gapres(s,z,A,t):
        R_,c=s.place(z);p,a,b=s.gap;p=np.array(p,float)*([-1,1,1] if s.mirror else 1);P=R_@p+c;k=IX['hand'];w=lambda x:tou(np.array(x)@A[k].T+t[k]);ga=(w(JS[f'mcp{a}'][0])+w(JS[f'mcp{b}'][0]))/2;d_=U((w(JS[f'pip{a}'][0])+w(JS[f'pip{b}'][0]))/2-ga);n=U(np.cross(d_,backU));return np.array([(P-ga)@n])*.5
    def q(s,z): return couple({k:float(v) for k,v in zip(FREE,z[6:])})
    def res(s,z):
        q=s.q(z);A,t=fk(q);v=np.zeros_like(pA)
        for k in range(4): i=iA[:,k];v+=wA[:,k:k+1]*(np.einsum('nij,nj->ni',A[i],pA)+t[i])
        d=s.dist(tou(v),z);r=[]
        for k,w in s.touch.items():
            w,kk=(w if isinstance(w,tuple) else (w,1.0));e=np.sort(d[PADI[k]]);n=max(4,int(len(e)*.12));r.append([kk*(e[:n].mean()-w)*2.2])
        r.append(np.minimum(0,d+s.deep)*s.hard);r.append(np.minimum(0,s.dist(tou(bonepts(A,t)),z)-BGAP)*.8);r.append([(q[k]-s.want[k][0])/s.want[k][1] for k in FREE]);lim=[LIM[k] for k in FREE];r.append([(min(0,q[k]-a)+max(0,q[k]-b))*.8 for k,(a,b) in zip(FREE,lim)]);r.append(z[:6]/s.free)
        o=segs(A,t);g=[]
        for f in range(2,5):
            for k in RAD:
                for l in RAD:
                    if abs('pmd'.index(k[0])-'pmd'.index(l[0]))>1: continue
                    h=np.linalg.norm(o[k,f][:,None]-o[l,f+1][None],axis=2).min();g.append(min(0,h-(RAD[k]*SZ[f]+RAD[l]*SZ[f+1])*.94)*1.2)
        tt=np.array([(JS['mcp1'][0]+(JS['ip1'][0]-JS['mcp1'][0])*u)@A[IX['pp1']].T+t[IX['pp1']] for u in (.3,.6,1)]+[(JS['ip1'][0]+(TIPS[1]-JS['ip1'][0])*u)@A[IX['dp1']].T+t[IX['dp1']] for u in (.4,.7,1)])
        g+=[min(0,np.linalg.norm(tt[:,None]-o[k,f][None],axis=2).min()-RAD[k]*SZ[f]-10.0)*1.2 for f in (2,3,4) for k in RAD]
        if s.along is not None: g.append((1-tou(U(tt[5]-tt[2]))@(s.place(z)[0]@np.array(s.along)))*30)
        if s.gap: g+=list(s.gapres(z,A,t))
        if s.meet: g.append(max(0,np.linalg.norm(tt[4]-o['dp',s.meet[0]][1])-s.meet[1])*.5)
        # neighbouring fingers lie together, not spread, when they do the same
        r.append(g);r.append([(q[f'mf{f}']+q[f'pf{f}']-q[f'mf{f+1}']-q[f'pf{f+1}'])/40 for f in range(2,5)]);return np.concatenate([np.ravel(a) for a in r])
    def pts(s,q,I):
        A,t=fk(q);p,i_,w=PT[I],SI[I],SW[I];v=np.zeros_like(p)
        for k in range(4): i=i_[:,k];v+=w[:,k:k+1]*(np.einsum('nij,nj->ni',A[i],p)+t[i])
        return tou(v)
    def solve(s,tries=1):
        z=np.r_[np.zeros(6),[s.q0.get(k,s.want[k][0]) for k in FREE]];n0=6;fi={k:n0+i for i,k in enumerate(FREE)}
        if 'heads' in s.touch:
            # first the palm on the thing, with the fingers held straight; then each finger closes till it touches; then the thumb; then all together
            for f in range(2,6): z[fi[f'mf{f}']]=-8;z[fi[f'pf{f}']]=-2
            z[fi['tcs']]=38;z[fi['tcf']]=-5;pal=np.where(rigid_of(['hand','mc4','mc5','mcp2h','mcp3h','mcp4h','mcp5h'])[:NS]>.5)[0][::3]
            def r1(y):
                zz=z.copy();zz[:6]=y;q=s.q(zz);r=[np.minimum(0,s.dist(s.pts(q,pal),zz)+.6)*.5]
                for k in ('heads','heel'):
                    if k in s.touch: d=np.sort(s.dist(s.pts(q,PAD[k]),zz));r.append([(d[:max(4,len(d)//8)].mean()+.6)*3])
                r.append(y/s.free*2)
                if s.gap: r.append(s.gapres(zz,*fk(q))*2)
                return np.concatenate(r)
            z[:6]=least_squares(r1,z[:6],diff_step=1e-3,x_scale=np.r_[np.ones(3)*2,np.ones(3)*4]).x
            for f in (3,4,2,5):
                for j,bs,most in (('mf',[f'pp{f}'],92),('pf',[f'mp{f}',f'dp{f}'],112)):
                    I=np.where(rigid_of([f'{b}' for b in bs]+[f'{ {"pp":"pip","mp":"dip"}[b[:2]]}{f}h' for b in bs if b[:2]!='dp'])>.6)[0][::2]
                    for a_ in np.arange(z[fi[f'{j}{f}']],most,2.5):
                        z[fi[f'{j}{f}']]=a_
                        if s.dist(s.pts(s.q(z),I),z,True).min()<-1.0 or s.dist(tou(bonepts(*fk(s.q(z)))),z,True)[np.isin(BIX,[IX[b] for b in bs])].min()<BGAP: break
            I=np.where(rigid_of(['mc1','pp1','dp1','mcp1h','ip1h'])>.6)[0][::3];tk=['tcf','tcs','tcr','tmf','tif'];best=None
            def r2(y):
                zz=z.copy()
                for k,v in zip(tk,y): zz[fi[k]]=v
                q=s.q(zz);d=s.dist(s.pts(q,I),zz);r=[np.minimum(0,d+.8)*.6]
                for k in ('dp1','pp1'):
                    if k in s.touch: w=s.touch[k];w,kk=w if isinstance(w,tuple) else (w,1.);d=np.sort(s.dist(s.pts(q,PAD[k]),zz));r.append([(d[:max(4,len(d)//8)].mean()-w)*3*kk])
                r.append([(v-s.want[k][0])/s.want[k][1] for k,v in zip(tk,y)]);r.append([(min(0,v-LIM[k][0])+max(0,v-LIM[k][1])) for k,v in zip(tk,y)]);A,t=fk(q);o=segs(A,t);tp=[np.array(JS['mcp1'][0]+(JS['ip1'][0]-JS['mcp1'][0])*u) for u in (.3,.6,1)];tt=[p@A[IX['pp1']].T+t[IX['pp1']] for p in tp]+[ (JS['ip1'][0]+(TIPS[1]-JS['ip1'][0])*u)@A[IX['dp1']].T+t[IX['dp1']] for u in (.4,.7,1)]
                tt=np.array(tt);r.append([min(0,np.linalg.norm(tt[:,None]-o[k,f][None],axis=2).min()-RAD[k]*SZ[f]-10.5)*1.2 for f in (2,3,4) for k in RAD]);
                if s.meet: r.append([max(0,np.linalg.norm(tt[4]-o['dp',s.meet[0]][1])-s.meet[1])*.6])
                if s.along is not None: R_,c=s.place(zz);w=R_@np.array(s.along);r.append([ (1-tou(U(tt[5]-tt[2]))@w)*30])
                return np.concatenate([np.ravel(x) for x in r])
            for st in ((0,10,0,12,15),(15,30,5,20,20),(-15,20,0,10,10),(20,0,5,30,30)):
                g=least_squares(r2,st,diff_step=1e-2,x_scale=8,max_nfev=40)
                if best is None or g.cost<best.cost: best=g
            for k,v in zip(tk,best.x): z[fi[k]]=v
            s.r2=r2
        r=least_squares(s.res,z,method='trf',x_scale=np.r_[np.ones(3)*3,np.ones(3)*5,np.ones(len(FREE))*8],diff_step=1e-3,max_nfev=40);s.z=r.x;s.Q=s.q(r.x);s.cost=r.cost;return s
    def report(s):
        v=tou(skin(s.Q));d=s.dist(v,s.z);print(s.name,'bones off the thing',s.dist(tou(bonepts(*fk(s.Q))),s.z).min().round(1),'cost',round(s.cost,1),'deepest',d[PT[:NS,2]<W0[2]+40].min().round(1),{k:round(float(np.sort(d[PAD[k]])[:max(4,len(PAD[k])//8)].mean()),1) for k in s.touch});print('   as a doctor reads:',{k:round(v) for k,v in full(s.Q).items() if k in FREE or k[:2]=='df'})
def frame_(z,y): z=U(np.array(z,float));y=np.array(y,float);y=U(y-z*(y@z));return np.stack([np.cross(y,z),y,z],1)
wU=tou(W0)
def at(s_,u_,b_): return wU+sideU*s_+upU*u_+backU*b_
rad=np.radians
def seat(lean=44,phi=57):
    """rod: its way ahead goes over the index' side, its lower side (the reel) comes out between middle and ring finger"""
    z=sideU*np.cos(rad(lean))+upU*np.sin(rad(lean));p=U(upU-z*(upU@z));down=-backU*np.cos(rad(phi))+p*np.sin(rad(phi));return frame_(z,-down)
GRIP={**{f'mf{f}':(45,30) for f in range(2,6)},**{f'pf{f}':(60,30) for f in range(2,6)},'mf2':(35,25),'pf2':(45,25)}
SEAT=(-3,74,-27)
KQ={'mf2':40,'pf2':52,'mf3':50,'pf3':64,'mf4':56,'pf4':70,'mf5':58,'pf5':72,'tcs':18,'tcf':6,'tmf':16,'tif':22,'c5':5}
ka=upU*np.cos(rad(52))-backU*np.sin(rad(52));ka=U(ka*np.cos(.2)+sideU*np.sin(.2));KN=np.stack([-ka,U(sideU-ka*(sideU@ka)),np.cross(-ka,U(sideU-ka*(sideU@ka)))],1)
_i=PAD['ix'];_v=tou(skin(couple(dict(KQ)))[_i]).mean(0);KC=_v+U(sideU-ka*(sideU@ka))*8.6
HOLDS={
 'seat':Hold('seat',rod,seat(40,62),at(*SEAT),{'heads':-.5,'heel':(-.4,.5),'pp2':(-.6,.6),'pp3':-.6,'pp4':-.6,'pp5':-.5,'mp2':(-.6,.7),'mp3':-.6,'mp4':-.6,'mp5':-.6,'dp2':-.7,'dp3':-.7,'dp4':-.7,'dp5':-.7,'dp1':-.7,'pp1':(-.2,.4)},comfort={**GRIP,'ms3':(4,4),'ms4':(-5,4),'ms2':(4,4)},along=(0,0,1),free=(5,5,5,8,10,10),gap=((0,-20,13),3,4),core=pole),
 'butt':Hold('butt',lambda p:rod(p+np.array([0,0,-240.])),frame_(sideU*np.cos(rad(28))+upU*np.sin(rad(28)),backU),at(-2,70,-28),{'heads':-.5,'heel':(-.4,.5),**{f'{k}{f}':-.6 for f in range(2,6) for k in ('pp','mp','dp')},'dp1':-.6},mirror=True,free=(8,8,8,8,8,40),comfort=GRIP),
 'oar':Hold('oar',lambda p:oar(p+np.array([0,0,82.])),frame_(-(sideU*np.cos(rad(22))+upU*np.sin(rad(22))),backU),at(-2,72,-28),{'heads':-.5,**{f'{k}{f}':-.6 for f in range(2,6) for k in ('pp','mp','dp')},'dp1':-.6},free=(6,6,6,8,8,40),comfort=GRIP,meet=(3,25)),
 # the knob is held as one holds a key: on the side of the half closed first finger, the thumb on top; it points into the hand. Mirrored, because it is the left hand's
 'knob':Hold('knob',spun,KN,KC,{'dp1':-.6,'ix':-.6},q0=KQ,mirror=True,free=(12,12,12,14,14,14),comfort={k:(v,10) for k,v in KQ.items()}),
}
if __name__=='__main__':
    from ras import *
    import sys;names=sys.argv[1:] or list(HOLDS);ims=[]
    from concurrent.futures import ProcessPoolExecutor
    def go(n): t=time.time();h=HOLDS[n].solve();return n,h.z,h.cost,time.time()-t
    with ProcessPoolExecutor(4) as ex: got=list(ex.map(go,names))
    from skimage.measure import marching_cubes
    out={}
    for n,z,c,t in got:
        h=HOLDS[n];h.z=z;h.Q=h.q(z);h.cost=c;h.report();print('   ',round(t,1),'s');v=tou(skin(h.Q));R_,o=h.place(z);out[n]=dict(z=z.tolist(),q=h.Q,R=R_.tolist(),c=o.tolist(),mirror=h.mirror);g=np.stack(np.meshgrid(*[np.arange(-90,91,2.)]*3,indexing='ij'),-1).reshape(-1,3);d=h.dist(g@R_.T+o,z).reshape((91,)*3);tv,tf,_,_=marching_cubes(d,0);tv=(tv*2-90)@R_.T+o
        for e in ((-.5,.3,1.),(.9,.3,.6),(-.9,.2,.3),(-.1,.4,-1.)): e=sideU*e[0]+upU*e[1]-backU*e[2];c_=at(5,70,-20);s=Shot(560,560,c_+U(e)*700,c_,up=upU*.99+sideU*.1,ortho=190);s.draw(tv,tf,(.45,.5,.55));s.draw(v,F,light=(-.55,-.45,-.7));ims.append(s.out())
    json.dump(out,open('holds.json','w'));save('h1.jpg',sheet(ims,4,[f'{n}' for n in names for _ in range(4)]))

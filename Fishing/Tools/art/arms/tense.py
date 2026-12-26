# the arm that pulls: muscle bellies swell and part from each other, the tendons at the wrist stand out. One more way of the skin, "tense", added to shapes.npz
from relief import *
from weights import SI,SW,IX,PT,NS,W0,FD
from ras import normals
v=PT[:NS];n=normals(v,F);n*=np.sign((n*(v-W0)).sum(1).mean());z_=np.load('hand_rest.npz')
R=Rays([k for k in SUP if k not in('PTh','PTu','BBl','BBs','brachialis','TRl','TRo','TRm','PQ')],[]);d,w=R(v,n,14.);s=-(v-W0)@FD;fa=smo(-4,10,s)
# how much muscle, and how little tendon, stands under each place: the thickness of the flesh along the ray, from the clouds of the muscles
names=[k for k in SUP if k not in('PTh','PTu','BBl','BBs','brachialis','TRl','TRo','TRm','PQ')];who=w.copy()
Cs={k:cKDTree(cloud(k,24000)) for k in names};D_=np.stack([Cs[k].query(v-n*3,workers=-1)[0] for k in names],1);o=np.sort(D_,1)
belly={'BR':1.0,'ECRL':1.0,'ECRB':.8,'ED':.9,'EDM':.6,'ECUa':.9,'ECUb':.9,'FCR':.9,'PL':.6,'FDSa':.9,'FDSb':.7,'FCUh':1.0,'FCUu':1.0,'FDP':.6,'FPL':.4,'APL':.5,'EPB':.4,'anconeus':.5}
am=np.array([belly.get(k,0.) for k in names]);wt=1/(D_+.8)**3;wt/=wt.sum(1)[:,None];sw_=(wt*am).sum(1)
part=np.exp(-((o[:,1]-o[:,0])/1.6)**2)*(o[:,0]<7)                           # 1 where two muscles meet under the skin
up_=smo(70,125,s)*(1-smo(235,268,s));groove=soften(part,3)*smo(45,100,s)*(1-smo(225,260,s))
# a living arm: the bellies swell, but broad and soft, and what parts them hardly shows
u=2.3*soften(sw_,14)*up_-.8*soften(groove-soften(groove,60)*.6,14)
ten=sum(c*z_['r_'+k] for k,c in dict(PL=2.0,FCR=1.5,FCUh=1.1,FCUu=1.1,ED=.9,EDM=.7,EI=.6,EPL=1.5,EPB=1.0,APL=.9,ECRL=1,ECUa=.8,ECUb=.8,FDSa=.35).items());hand=np.clip(sum((SW*(SI==IX[k])).sum(1) for k in ('hand','mc4','mc5') if k in IX),0,1)
near=smo(-75,-40,s);u+=soften(ten,2)*(1.0*(1-hand)+.75*hand)*near*(1-smo(70,125,s))
# the thumb pressing: its ball, and the muscle between thumb and first finger
for k,c in (('APB',1.3),('FPBa',1.1),('OP',.8),('DI',1.5),('ADM',.9),('ADPt',.8)):
    q=np.exp(-(Cs[k].query(v,workers=-1)[0]/5.5)**2);u+=c*soften(q,8)*(1-fa)*(.0 if k!='DI' else 1.)*smo(-.1,.5,n@back)+c*soften(q,8)*(1-fa)*(k!='DI')*smo(-.1,.5,-(n@back))
fingers=np.clip(sum((SW*(SI==IX[k])).sum(1) for k in IX if k[:2] in('pp','mp','dp') or k[:3]in('pip','dip','mcp','ip1')),0,1);u*=1-smo(.15,.7,fingers);u=soften(u,2);u*=1-smo(262,276,s);u=np.where((s<20)&(u<0),u*.15,u)
from straight import straighten
u*=1.15;dv=(straighten(v+n*u[:,None],np.load('arm_base.npz'),W0,FD,U)[0]-v).astype(np.float32);Z=dict(np.load('shapes.npz'));Z['tense']=dv;np.savez('shapes.npz',**Z);print('tense: out to',u.max().round(2),'in to',u.min().round(2),'mm; volume of the forearm changes by',round(float((trimesh.Trimesh(v+dv,F,process=False).volume/trimesh.Trimesh(v,F,process=False).volume-1)*100),2),'%')
ims=[]
for V in (v,v+dv):
    for e in ((0,-1,-.15),(0,1,-.35),(1,-.25,.1),(-.7,.7,-.2)):
        s_=Shot(520,1000,W0+FD*-70+U(np.array(e,float))*900,W0-FD*70,ortho=400);s_.draw(V,F,(.8,.62,.53),light=(-.75,-.3,-.45) if e[1]<0 else (.75,.3,-.45));ims.append(s_.out())
save('tense.jpg',sheet(ims,4))

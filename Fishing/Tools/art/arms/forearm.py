# the forearm: rings from the hand's open edge up over the elbow, on the scan's skin; joined to the hand into one net
from fit8 import *
sv,sf=obj(SKIN);m_=(sv[:,0]<-120)&(sv[:,2]<1170)&(sv[:,2]>780);S=trimesh.Trimesh(sv*K,sf[m_[sf].all(1)],process=False);S.remove_unreferenced_vertices()
from scipy.sparse.csgraph import connected_components
ne_=len(S.vertices);ed=S.edges_unique;_,lab=connected_components(sp.csr_matrix((np.ones(len(ed)),(ed[:,0],ed[:,1])),(ne_,ne_)),directed=False);i_=cKDTree(S.vertices).query(JS['wrist'][0])[1];S=trimesh.Trimesh(S.vertices,S.faces[(lab==lab[i_])[S.faces].all(1)],process=False);S.remove_unreferenced_vertices();S.vertices=trimesh.smoothing.filter_taubin(S,iterations=30).vertices;print('scan arm',S.bounds.round(0).tolist())
def border(q_):
    e=np.stack([q_,np.roll(q_,-1,1)],2).reshape(-1,2);k_,inv,c=np.unique(np.sort(e,1),axis=0,return_inverse=True,return_counts=True);b=e[c[inv.reshape(-1)]==1];nx=dict(b.tolist());L=[b[0,0]]
    while nx[L[-1]]!=L[0]: L.append(nx[L[-1]])
    assert len(L)==len(b);return np.array(L)
x=np.load('v_smooth.npy');ringi=border(q);R0=x[ringi];W0=JS['wrist'][0];E0=JS['elbow'][0];d=U(E0-W0);ax_=U(np.cross(d,[0,1.,0]));ay_=np.cross(d,ax_)      # ax_ to one side, ay_ to the back or palm
if ay_[1]<0: ax_,ay_=-ax_,-ay_
TOP=np.linalg.norm(E0-W0)+22;sr=(R0-W0)@d;s0=sr.max()
rows=[s0+2.0];h=2.2
while rows[-1]<TOP: h=min(h*1.03,3.4);rows.append(rows[-1]+h)
rows=np.array(rows);cen=[]
for s in np.arange(0,TOP+6,3.0):
    sec=S.section(plane_origin=W0+d*s,plane_normal=d);l=min(sec.discrete,key=lambda l:np.linalg.norm(l.mean(0)-W0-d*s));P_=trimesh.path.polygons if False else None
    qx=np.stack([(l-W0)@ax_,(l-W0)@ay_],1);a_=qx[:-1,0]*qx[1:,1]-qx[1:,0]*qx[:-1,1];cx=((qx[:-1]+qx[1:])*a_[:,None]).sum(0)/(3*a_.sum());cen.append(cx)
from scipy.ndimage import gaussian_filter1d as g1
cen=g1(np.array(cen),5,axis=0,mode='nearest');ss=np.arange(0,TOP+6,3.0);C_=lambda s:np.stack([np.interp(s,ss,cen[:,i]) for i in (0,1)],-1)
cr=C_(np.maximum(sr,0));q0=np.stack([(R0-W0)@ax_,(R0-W0)@ay_],1)-cr;ph0=np.unwrap(np.arctan2(q0[:,1],q0[:,0]));sg=np.sign(ph0[-1]-ph0[0]);n=len(ringi)
# columns spread evenly by length of skin further up: angles even in arc
ph1=ph0[0]+(np.arange(n)/n)*2*np.pi*sg;ph1+= (ph0-ph1).mean()
def cast(s,ph,mesh,far=None):
    c=C_(s);o=W0+d*s[...,None]+ax_*c[...,:1]+ay_*c[...,1:];e=ax_*np.cos(ph)[...,None]+ay_*np.sin(ph)[...,None];sh=ph.shape;o_=np.broadcast_to(o,sh+(3,)).reshape(-1,3);e_=e.reshape(-1,3)
    r=np.full(len(o_),np.nan);
    if far: l,ir,_=mesh.ray.intersects_location(o_+e_*far,-e_,multiple_hits=False)
    else: l,ir,_=mesh.ray.intersects_location(o_,e_,multiple_hits=False)
    r[ir]=((l-o_[ir])*e_[ir]).sum(1);return r.reshape(sh),o_.reshape(sh+(3,)),e
sg_=np.repeat(rows[:,None],n,1);k=smo(0,45,rows-s0)[:,None];ph=ph0*(1-k)+ph1*k;R,o_,e_=cast(sg_,ph,S);R=np.where(np.isfinite(R),R,np.nanmedian(R))
from scipy.ndimage import gaussian_filter
R=gaussian_filter(R,(1.6,1.0),mode=('nearest','wrap'));G=o_+e_*R[...,None]
# where the ring lies on the scan, and how far the hand's skin stands from it: that difference fades out
Rr,oo,ee=cast(np.maximum(sr,0),ph0,S);off=(np.linalg.norm(q0,axis=1)-Rr);print('ring to scan',np.percentile(off,[0,50,100]).round(2));fade=1-smo(0,28,rows-s0);G=G+e_*(off[None]*fade[:,None])[...,None]
# first rows ease from the ring's wavy height to flat rings
z=(1-smo(0,14,rows-s0))[:,None]*(sr-s0)[None];z=np.minimum(z,0);G=G+d*z[...,None]*.9
V=np.vstack([x,G.reshape(-1,3)]);idx=np.vstack([ringi[None],len(x)+np.arange(len(rows)*n).reshape(len(rows),n)]);a=idx[:-1];b=idx[1:];qn=np.stack([np.roll(a,-1,1),a,b,np.roll(b,-1,1)],2).reshape(-1,4);Q_=np.vstack([q,qn])
np.savez('arm_base.npz',v=V,q=Q_,ring=ringi,nhand=len(x),rows=rows,ph=ph,idx=idx);print('arm',len(V),'vertices',len(Q_),'quads',len(rows),'rows; edge',np.linalg.norm(G[40,1:]-G[40,:-1],axis=1).mean().round(2))

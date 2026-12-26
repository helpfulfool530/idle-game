# the shapes as the flesh gave them, mended: bones covered, volume kept, nothing inside what is held
from shapes import *
from mend import *
from ras import Shot,sheet,save
t0=time.time();R_=np.load('shapes_raw.npz');J=json.loads(str(R_['q']));J={k:(v,) for k,v in J.items()};D={k:R_[k].astype(float) for k in R_['keys']}
from concurrent.futures import ProcessPoolExecutor
def one(n):
    say=[];h=held(n);g=way_out(h);d=D[n];say.append(f'{n}: bones {least(h.Q,d):.2f}')
    for _ in range(3): d,hb,mv=covered(h.Q,d,4);d=settle(None,h.Q,d,g)
    say.append(f'covered {least(h.Q,d):.2f}');v=skin(h.Q,PT[:NS]+d);e,_=g(v);free=smo(1.5,5,e)
    # what the hold squeezes out of a finger's joints swells out on its free side
    for f in range(2,6):
        for j,(bk,ah) in ((1,(14,13)),(2,(11,11))): pt,s_=joint(f,j,bk,ah);v0=pt(skin(h.Q,PT[:NS]+d))/pt(X0);d,w_,a_=swell(h.Q,d,pt,pt.on*free*g_(s_/9),.985);say.append(f'{f}{"pd"[j-1]} {v0:.2f}>{w_:.2f}')
    d=settle(None,h.Q,d,g);v=skin(h.Q,PT[:NS]+d);e,_=g(v);say.append(f'end: bones {least(h.Q,d):.2f}, into it {e.min():.2f}, pads '+' '.join(f'{k} {np.sort(e[PAD[k]])[:max(4,len(PAD[k])//8)].mean():.1f}' for k in h.touch));return n,d,' '.join(say)
def finger(f):
    say=[];q={f'pf{e}':0 for e in range(2,6)};q=couple({**q,f'pf{f}':95});d=C_['pip']*M_[:,f-2:f-1]
    for j,(bk,ah),wd in ((1,(14,13),9),(2,(11,11),8)): pt,s_=joint(f,j,bk,ah);v0=pt(skin(q,PT[:NS]+d))/pt(X0);d,w_,a_=swell(q,d,pt,pt.on*g_(s_/wd),1.005);say.append(f'{v0:.3f}>{w_:.3f} by {a_:.2f}')
    return f,d,C_['mcp']*M_[:,f-2:f-1],f'finger {f}: volume when the middle joint bends {say}'
# all four fingers bent together, as the flesh was found
C_={}
for k,q in (('mcp',{f'mf{f}':82 for f in range(2,6)}),('pip',couple({f'pf{f}':95 for f in range(2,6)}))): C_[k]=covered(q,D[k],10)[0];print(k,'bones',least(q,D[k]).round(2),'>',least(q,C_[k]).round(2)) if __name__=='__main__' else None
def bend(k):
    q=J[k][0];b0=least(q,D[k]);d,_,mv=covered(q,D[k]);w_,a_=1,0
    if k in('down','up','rad','uln'): d,w_,a_=swell(q,d,WRIST,WRIST.on*g_(HU/22),.99)
    elif k=='tif': pt,s_=joint(1,1,14,12);d,w_,a_=swell(q,d,pt,pt.on*g_(s_/9),.99)
    return k,d,f'{k}: bones {b0:.2f}>{least(q,d):.2f} volume {w_:.3f} by {a_:.2f}'
m=np.stack([rigid_of([f'{b}{f}' for b in ('pp','mp','dp')]+[f'{b}{f}h' for b in('mcp','pip','dip')]) for f in range(2,6)],1);m=soft(m,25);m/=np.maximum(m.sum(1,keepdims=True),1e-3);m*=np.minimum(1,soft(m.sum(1),5))[:,None];M_=m
if __name__=='__main__':
    O={}
    with ProcessPoolExecutor(8) as ex:
        a=[ex.submit(one,n) for n in ('seat','butt','oar','knob')];b=[ex.submit(finger,f) for f in range(2,6)];c=[ex.submit(bend,k) for k in ('tcs','tcf','tmf','tif','down','up','rad','uln')]
        for x in a+c: n,d,s_=x.result();O[n]=d;print(s_)
        for x in b: f,d,c_,s_=x.result();O[f'pip{f}']=d;O[f'mcp{f}']=c_;print(s_)
    q={f'mf{f}':82 for f in range(2,6)};tot=sum(O[f'mcp{f}'] for f in range(2,6));v0=KNUCK(skin(q,PT[:NS]+tot))/KNUCK(X0);back_=np.clip((nor(X0)@back)*.8+.5,.15,1);fld=KNUCK.on*g_((HU-78)/16)*back_;d2_,w_,a_=swell(q,tot,KNUCK,fld,.985);print('knuckles, volume',round(v0,3),'>',w_.round(3),'by',np.round(a_,2));ex_=d2_-tot;sh=np.stack([g_((HS-(JS[f'mcp{f}'][0]-W0)@side)/11) for f in range(2,6)],1);sh/=np.maximum(sh.sum(1,keepdims=True),.05)
    for i,f in enumerate(range(2,6)): O[f'mcp{f}']=O[f'mcp{f}']+ex_*sh[:,i:i+1]
    K_=[k for k in R_['keys'] if k not in('mcp','pip') and k in O]+[f'{a}{f}' for f in range(2,6) for a in('mcp','pip')];K_=list(dict.fromkeys(K_));np.savez('shapes.npz',keys=np.array(K_),q=str(R_['q']),**{k:O[k].astype(np.float32) for k in K_});print('moved at most',{k:np.linalg.norm(O[k],axis=1).max().round(1) for k in K_},round(time.time()-t0,1),'s')

# the net of the hand's skin comes from MakeHuman's body (CC0); its form is then fitted to the bones and the scanned skin
import sys,os,numpy as np
sys.path.insert(0,os.path.join(os.path.dirname(os.path.abspath(__file__)),'..'))
WHO={'sex': 'male', 'race': 'caucasian', 'age': 0.42, 'weight': 0.2, 'muscle': 0.35, 'tall': -0.08}
import person as pe
def arm(side='R'):
    pe.fetch();who=dict(WHO);b=pe.Body(who);a=b.a;w=b.weights();names=[x['name'] for x in b.meta['bones']]
    sizes=a['faceSizes'].astype(int) if 'faceSizes' in a else np.full(len(a['faceVerts'])//4,4);assert (sizes==4).all()
    q=a['faceVerts'].astype(int).reshape(-1,4);u=a['faceUVs'].astype(int).reshape(-1,4);uv=a['uvs'].reshape(-1,2)
    on=w[:,[i for i,n in enumerate(names) if n.endswith('.'+side) and n.startswith(('upperarm','lowerarm','wrist','metacarpal','finger'))]].sum(1)>.5;on[13380:]=False
    k=on[q].all(1);q,u=q[k],u[k];T=np.array([-100,100,100.]);p=b.p*T   # mm, x right y up z ahead
    J={n:p[b.meta['joints'][x['head']]].mean(0) if False else b.joint(x['head'])*T for x,n in zip(b.meta['bones'],names) if n.endswith('.'+side)}
    E={n:b.joint(x['tail'])*T for x,n in zip(b.meta['bones'],names) if n.endswith('.'+side)}
    vi,qi=np.unique(q,return_inverse=True);ui,uq=np.unique(u,return_inverse=True);cols=[i for i in range(len(names)) if w[vi,i].max()>0]
    return p[vi],qi.reshape(-1,4)[:,::-1],uv[ui],uq.reshape(-1,4)[:,::-1],w[np.ix_(vi,cols)],[names[i] for i in cols],J,E
if __name__=='__main__':
    P,Q,UV,UQ,W,N,J,E=arm();print(len(P),len(Q),N)
    for n in J:
        if n.startswith(('lower','upper','wrist','meta','finger')): print(n,J[n].round(1),np.linalg.norm(E[n]-J[n]).round(1))
    from ras import *
    f=np.concatenate([Q[:,[0,1,2]],Q[:,[0,2,3]]]);h=J['finger3-1.R'];w=J['wrist.R'];d=(h-w)/np.linalg.norm(h-w);c=np.cross(d,J['finger2-1.R']-J['finger5-1.R']);c/=np.linalg.norm(c);print('dir',d,'palm normal',c)
    ims=[]
    for s_ in (1,-1):
        s=Shot(560,640,h-d*0+c*600*s_,h,up=d,ortho=190,ss=2);s.draw(P,f);e=Q
        ims.append(s.out())
    g=J['lowerarm01.R'];
    for s_ in (1,-1):
        s=Shot(560,640,(h+g)/2+c*900*s_,(h+g)/2,up=d,ortho=420);s.draw(P,f);ims.append(s.out())
    save('v2.jpg',sheet(ims,4))
    import json;print(np.ptp(UV,0),UV.min(0),UV.max(0))

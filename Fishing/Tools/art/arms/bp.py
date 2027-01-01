# reads one bone or muscle of BodyParts3D out of its zip
import zipfile,numpy as np,os,trimesh
from ids import *
Z=None
def obj(i):
    f=f'bp3d/obj/{i}.npz'
    if os.path.exists(f): d=np.load(f);return d['v'],d['f']
    global Z
    if Z is None: Z=zipfile.ZipFile('bp3d/isa_BP3D_4.0_obj_99.zip')
    os.makedirs('bp3d/obj',exist_ok=True);v=[];t=[]
    for l in Z.read(f'isa_BP3D_4.0_obj_99/{i}.obj').decode('latin1').splitlines():
        if l.startswith('v '): v.append([float(x) for x in l.split()[1:4]])
        elif l.startswith('f '):
            q=[int(x.split('/')[0])-1 for x in l.split()[1:]]
            for k in range(1,len(q)-1): t.append((q[0],q[k],q[k+1]))
    m=trimesh.Trimesh(np.array(v),np.array(t),process=True);np.savez(f,v=m.vertices,f=m.faces);return np.array(m.vertices),np.array(m.faces)
if __name__=='__main__':
    for D in (BONE,MUSCLE):
        for k,i in D.items():
            try: v,f=obj(i);print(k,len(v),len(f),v.min(0).round(1),v.max(0).round(1),'len',round(np.linalg.norm(np.ptp((v-v.mean(0))@np.linalg.svd(v-v.mean(0),full_matrices=False)[2].T,axis=0)[:1]),1))
            except Exception as e: print(k,i,'ERR',e)

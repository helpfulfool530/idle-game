# the skin of the scan around the arm
from joints2 import *
K=1.07
sv,sf=obj(SKIN);m=(sv[:,0]<-190)&(sv[:,2]<1125)&(sv[:,2]>600);k=m[sf].all(1);S=trimesh.Trimesh(sv*K,sf[k],process=False);S.remove_unreferenced_vertices();S.vertices=trimesh.smoothing.filter_taubin(S,iterations=30).vertices
def reach(o,d):
    p,_,_=S.ray.intersects_location([o],[d]);return round(float(np.linalg.norm(p-o,axis=1).min()),1) if len(p) else np.nan
if __name__=='__main__':
    for f in range(1,6):
        ax=(J[f'pip{f}'][1] if f>1 else J['ip1'][1]);jo=[('mcp',f'mcp{f}'),('pip',f'pip{f}'),('dip',f'dip{f}')] if f>1 else [('mcp','mcp1'),('ip','ip1')]
        for n,j in jo:
            d=axis({'mcp':f'pp{f}','pip':f'mp{f}','dip':f'dp{f}','ip':'dp1'}[n]);x=U(ax-d*(ax@d));b=np.cross(d,x);b=b if b@(np.array([0,1,0]) if f>1 else np.array([-.74,.66,.1]))>0 else -b
            print(f,n,'back',reach(J[j][0]*K,b),'palm',reach(J[j][0]*K,-b),'sides',reach(J[j][0]*K,x),reach(J[j][0]*K,-x),end=' | ')
        print()
    for n,o,b in (('wrist',J['wrist'][0],[0,1,0]),('ulna head',J['ulnhead'][0],[.5,.8,0]),('mc3 mid',(J['wrist'][0]+J['mcp3'][0])/2,[0,1,0]),('mc1 mid',(J['cmc1'][0]+J['mcp1'][0])/2,[-.74,.66,.1])): b=U(np.array(b,float));print(n,'back',reach(o*K,b),'palm',reach(o*K,-b))

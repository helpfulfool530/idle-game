# measures how far tendons and muscle edges stand out: heights of the ridges across the forearm, at rest and under full load, in mm
import sys
from weights import *
from scipy.signal import find_peaks,peak_prominences
def ridges(v,wide=20.):
    """for each ring of the forearm: how far up the arm it lies, and the highest ridge over the lower of its two sides within that width"""
    b=np.load('arm_base.npz');ix=b['idx'][:-1] if b['idx'].shape[0]>b['rows'].shape[0] else b['idx'];P=v[ix];ref=U(np.cross(FD,[0,1.,0]));r2=np.cross(FD,ref);out=[]
    for p in P:
        c=p.mean(0);d=p-c;a,h=d@ref,d@r2;th=np.arctan2(h,a);o=np.argsort(th);R=np.interp(np.linspace(-np.pi,np.pi,361)[:-1],th[o],np.hypot(a,h)[o],period=2*np.pi);f=np.fft.rfft(R);f[:4]=0;x=np.fft.irfft(f,360);mm=R.mean()*np.pi/180;x3=np.r_[x,x,x];k,_=find_peaks(x3);k=k[(k>=360)&(k<720)]
        # the ulna's head is bone, not tendon: it is left out
        pr=peak_prominences(x3,k,wlen=int(wide/mm)|1)[0] if len(k) else np.zeros(1);out.append((-(p.mean(0)-W0)@FD,pr.max() if len(pr) else 0,np.sort(pr)[-2] if len(pr)>1 else 0))
    return np.array(sorted(out))
def tell(name,v):
    r=ridges(v);w=ridges(v,60.)
    for a,b_ in ((12,60),(60,120),(120,230)): m=(r[:,0]>=a)&(r[:,0]<b_);print(f'  {name}, {a} to {b_} mm above the wrist: highest ridge {r[m,1].max():.2f}, on average {r[m,1].mean():.2f}; muscle edges {w[m,1].max():.2f}, on average {w[m,1].mean():.2f} mm')
if __name__=='__main__':
    d=sys.argv[1]+'/' if len(sys.argv)>1 else '';p=np.load(d+'tets.npz')['pts'][:NS];S=np.load(d+'shapes.npz')
    tell('at rest',p);tell('full load',p+S['tense'])

"""python3 build32.py part parts [clips]: every piece on the new frames only; the 16 fps overlays stay for the finished frames -> ov32/<item>/<clip>.png in playing order"""
import sys,os,json,time,math,numpy as np
from PIL import Image
import build2 as B
import tween as TW, newdog as W, wearfix, allw, sel, dress as DR, items as I, items2 as I2, items3, items4
J=allw.J['clips']; PD=DR.PAD; IT=[i.key for i in I.ITEMS]+['glasses_r','sixseven_r']; L=lambda p:np.array(Image.open(p).convert('RGBA'))
class Half(float):
    """halfway between two frames: counts as x.5 in sums, and picks the frame before it out of a list"""
    def __index__(s): return int(math.floor(float(s)))
def _w(n):
    f=getattr(float,n)
    def g(s,o): r=f(s,o); return Half(r) if r is not NotImplemented else r
    return g
for _n in('add','sub','mul','mod','floordiv','radd','rsub','rmul'): setattr(Half,f'__{_n}__',_w(f'__{_n}__'))
_fw=I2.flip_wind
def flip_wind(f):
    i=int(math.floor(f)); a=_fw(i)
    if f==i or a is None: return a
    b=_fw(i+1); return a if b is None else [(p+q)/2 if abs(p-q)<181 else p for p,q in zip(a,b)]
for m in(I2,items3,items4):
    if hasattr(m,'flip_wind'): m.flip_wind=flip_wind
import inspect
TOL=[0.]                                                              # turning back to standing, his bow and tags stay in sight on the one frame between
_o=I.neck_point; I.TOL=TOL; exec(inspect.getsource(_o).replace('(2.5 if z < 5 else 4.5)','(2.5 if z < 5 else 4.5) - TOL[0]'),I.__dict__); assert 'TOL' in I.neck_point.__code__.co_names
for m in(I2,items3,items4):
    if getattr(m,'neck_point',None) is _o: m.neck_point=I.neck_point
def main(names):
    for n in names:
        if all(os.path.exists(f'ov32/{k}/{n}.png') for k in IT): print(n,'already made',flush=True); continue
        c=J[n]; ts,fr,ms,sm,su=TW.doubled(n,c); N=len(ts); up=c.get('moveUpPxPerFrame'); LF=[0,*np.cumsum(up)[:-1].tolist()] if up else []; pl=np.load(f'mid/{n}.npy'); old=c.get('loop')
        # how the tag swings on the finished frames; halfway on the new ones
        it=I.BYKEY['collar']; it.swing=None; it.log=[]; DR.LIFT=LF; DR.CLIP=(n,N,16); DR.FRAME={}; DR.SWING={}; DR.MIRRORED={i for i,t in enumerate(ts) if ('mirror',) in t.ps}; DR.EXTRA.clear(); DR.ITEM=it
        for i,t in enumerate(ts): DR.CALL=i; t.draw()
        DR.ITEM=None; log,it.log=it.log,None; sw=B.swing(n,log,N); half={i:(sw[i]+sw[(i+1)%N if old else min(i+1,N-1)])/2 for i in range(N)}
        plain=[None]*N
        for i,m in enumerate(ms):
            if m is not None: DR.LIFT=[]; DR.CLIP=(n,N,16); DR.CALL=0; plain[i]=m.draw(); assert np.array_equal(plain[i][...,3],pl[i][...,3]),(n,i)
        for k in IT:
            if os.path.exists(f'ov32/{k}/{n}.png'): continue
            it=I.BYKEY[k]; a=L(f'ov/{k}/{n}.png'); w=a.shape[1]//N; assert w==96+2*PD; out=[]
            pal=[v[0]*65536+v[1]*256+v[2] for q in('pal','brass','vel') for v in getattr(it,q,{}).values()]+[3*65536+4*256+5]
            for i,m in enumerate(ms):
                fo=a[:,i*w:i*w+w].copy(); out.append(fo)
                if m is None: out.append(fo); continue
                DR.CLIP=(n,N,16); DR.CALL=i; DR.FRAME={i:Half(i+.5)}; DR.SWING={i:half[i]}; DR.MIRRORED={i} if ('mirror',) in m.ps else set(); lf=(LF[i]+su[i][0]) if LF else 0; DR.LIFT=[lf]*N if LF else []
                if hasattr(it,'swing'): it.swing=DR.SWING
                DR.EXTRA.clear(); DR.ITEM=it; TOL[0]=5. if (n,i)==('happy_turn',6) else 0.
                try: d=m.draw()
                finally: DR.ITEM=None
                p=plain[i]; mk=(d!=p).any(-1); assert not (mk&(d[...,3]==0)).any(),(n,k,i); big=np.zeros((w,w,4),np.uint8); e=DR.EXTRA[-1][0]
                kinds=[q[0] for q in m.ps]
                if e is not None and 'squash' not in kinds: h=('mirrored' if 'mirror' in kinds else 'upside' if 'upside' in kinds else 'as is',next((q[1] for q in m.ps if q[0]=='shift'),0)); big=B.moved(e,h,PD).copy(); big[93+int(math.floor(lf))+PD:]=0
                q=big[PD:-PD,PD:-PD]; q[(p[...,3]>0)|mk]=0; o=np.where(mk[...,None],d,0).astype(np.uint8); code=o[...,0].astype(int)*65536+o[...,1].astype(int)*256+o[...,2]; bad=mk&np.isin(code,W.OLDPAL)&~np.isin(code,pal); o[bad]=0; q[mk]=o[mk]; out.append(I2.real(big))
            os.makedirs(f'ov32/{k}',exist_ok=True); Image.fromarray(np.concatenate(out,1)).save(f'ov32/{k}/{n}.png')
        print(n,'done',flush=True)
if __name__=='__main__':
    ns=sys.argv[3].split(',') if len(sys.argv)>3 else sel.ALL; ns=[n for n in ns if n.startswith('bone_')==bool(os.environ.get('NOSNACK'))]; ns.sort(key=lambda n:-J[n]['frames']); t=time.time(); main(ns[int(sys.argv[1])::int(sys.argv[2])]); print('part finished',round(time.time()-t))

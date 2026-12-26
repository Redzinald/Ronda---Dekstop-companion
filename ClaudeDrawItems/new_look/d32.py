"""python3 d32.py part parts [clips]: new frames in the new coat -> mid/<clip>.npy, and the parts for the clothes and checks -> mid/<clip>.pkl-free json"""
import sys,os,json,traceback,numpy as np
import tween as TW, newdog as W, allw, sel
J=allw.J['clips']
def coat(t,name,i):
    W.DR.ITEM=W.Coat(); W.DR.CLIP=(name,12,8); W.DR.CALL=0; W.DR.LIFT=[]
    try: return t.draw()
    finally: W.DR.ITEM=None
if __name__=='__main__':
    os.makedirs('mid',exist_ok=True); ns=sys.argv[3].split(',') if len(sys.argv)>3 else sel.ALL; ns=[n for n in ns if n.startswith('bone_')==bool(os.environ.get('NOSNACK'))]; ns.sort(key=lambda n:-J[n]['frames'])
    for n in ns[int(sys.argv[1])::int(sys.argv[2])]:
        try:
            ts,fr,ms,sm,su=TW.doubled(n,J[n]); o=np.load(f'out16/{n}.npy')
            bad=[i for i,t in enumerate(ts) if not np.array_equal(coat(t,n,i),o[i])]
            if bad: print(n,'replay differs',bad)
            np.save(f'mid/{n}.npy',np.stack([o[i] if m is None else coat(m,n,i) for i,m in enumerate(ms)]))
        except Exception as e: print(n,'ERR',repr(e)[:200],[(f.name,f.lineno) for f in traceback.extract_tb(e.__traceback__)[-3:]])

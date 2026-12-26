"""the kiss close-up in the new look: kissface.py and kiss.py with the new colours (written here as copies), then export_kiss.py into kissout/"""
import where
import os,sys,re
G=where.GEN+'/'
s=open(G+'kissface.py').read(); a=s.index("MIX = {"); b=s.index("\n\n\ndef px(p)")
s=s[:a]+"""_M = [(14, 21, 28), (19, 27, 35), (28, 34, 43), (37, 41, 52), (50, 58, 68), (67, 77, 86)]
_W = [(117, 128, 137), (134, 146, 154), (156, 166, 173), (175, 183, 186), (194, 201, 207), (214, 220, 225)]
_T = [(110, 66, 44), (145, 99, 67), (168, 116, 76), (188, 136, 94), (203, 155, 116), (220, 176, 138)]
_E = [(87, 48, 30), (107, 66, 48), (145, 99, 67), (178, 126, 84)]
_mx = lambda r, w: [(c, k) for c, k in zip(r, w) if k]
MIX = {'mask': _mx(_M, (18, 26, 24, 18, 10, 6)), 'white': _mx(_W, (0, 3, 10, 24, 40, 26)), 'grey': _mx(_W, (10, 18, 24, 26, 18, 6)),
       'cream': _mx(_W[2:] + _T[3:], (8, 14, 26, 16, 6, 12, 20)), 'tan': _mx(_T, (3, 14, 24, 32, 20, 8)), 'tan_dk': _mx(_T, (30, 40, 22, 8, 0, 0)), 'earin': _mx(_E, (22, 32, 28, 18))}"""+s[b:]
s=s.replace("if r < w: return C[ch][:3]","if r < w: return ch").replace("return C[MIX[mix][0][0]][:3]","return MIX[mix][0][0]")
s=s.replace("dark = fr[..., :3].astype(int).sum(-1) < 90","dark = (fr[..., :3] == (3, 4, 5)).all(-1)").replace("else C['o'][:3]","else (74, 84, 96)")
open('kissface.py','w').write(s)
s=open(G+'kiss.py').read()
s=s.replace("FUR = np.array([v[:3] for k, v in C.items() if k.isalpha() and k not in 'PMmu'] + [(52, 28, 22)], np.float32)",
"import fur as NF, heads3b as NB\nFUR = np.array(sorted({tuple(v) for r in (*NF.RAMP.values(), NB.RM['mask'], NB.RM['cheek'], NB.RM['blaze'], NB.RM['ear']) for v in r} | {tuple(int(q) for q in C[k][:3]) for k in 'aDip'} | {(52, 28, 22)}), np.float32)")
assert 'NF.RAMP' in s; open('kiss.py','w').write(s)
import newdog as W, numpy as np, importlib
sys.path.insert(0,where.HERE)
for m in('kissface','kiss'): sys.modules.pop(m,None)
import kissface; sys.path.insert(0,where.HERE); import kiss
assert 'new_look' in kiss.__file__ and 'new_look' in kissface.__file__
W.DR.CLIP=('kiss_wag',68,16)
spec=__import__('importlib.util').util.spec_from_file_location('export_kiss',G+'clothes/export_kiss.py'); X=__import__('importlib.util').util.module_from_spec(spec); spec.loader.exec_module(X)
sys.path[:0]=[where.HERE]
X.OUT=where.HERE+'/kissout/kiss'; X.TMP=where.HERE+'/kissout/tmp'
if __name__=='__main__':
    m=sys.argv[1]
    if m=='test':
        from PIL import Image
        W.DR.ITEM=W.Coat(); fr=[]; ks=[]
        for i,f in enumerate(kiss.frames()):
            if i>=48 and (i-48)%9==0 and len(fr)<20: fr.append(f)
            if len(fr)>=20: break
        o=Image.new('RGB',(5*480,4*270),(178,212,150))
        for i,f in enumerate(fr): im=Image.fromarray(f).resize((480,270),0); o.paste(im,(i%5*480,i//5*270),im)
        o.save('z.png')
    elif m=='dog': W.DR.ITEM=W.Coat(); X.dog()
    elif m=='wear': W.DR.ITEM=None; X.wear(int(sys.argv[2]),int(sys.argv[3]))
    else: X.write()

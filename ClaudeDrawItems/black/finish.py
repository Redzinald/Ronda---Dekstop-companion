"""out16 + mid + dout -> black/strips/<clip>.png, checked against the app's strips on every frame"""
import os,json,numpy as np, collections
from PIL import Image
import sel, newdog as W
A=W.where.APP+'Sprites/'; J=json.load(open(A+'ronda_anim.json'))['clips']; L=lambda p:np.array(Image.open(p).convert('RGBA')); os.makedirs('black/strips',exist_ok=True)
def ink(f): f=f.copy(); f[(f[...,:3]==(22,24,30)).all(-1)&(f[...,3]>0)]=(3,4,5,255); f[f[...,3]==0]=0; return f
fr=0; old=collections.Counter(); fur=set(int(v) for v in W.BLUECODES)-{W._cd(tuple(W._LT[k])) for k in 'aDmuPMbci'}-{W._cd(v) for r in(W.COATB,W.SOCKB,W.PALEB,W.EARB) for v in r}; fur=np.array(sorted(fur))
for n,c in J.items():
    b=n[:-4] if n.endswith('_zzz') else n
    if b.startswith('duck_'): f=np.load(f'dout/{b}.npy')
    elif b in sel.ALL: a,m=np.load(f'out16/{b}.npy'),np.load(f'mid/{b}.npy'); f=np.stack([a,m],1).reshape(2*len(a),96,96,4)
    else: f=np.load(f'out16/{b}.npy')
    im=np.concatenate(ink(f),1); r=L(A+f'strips/{n}.png'); rb=L(A+f'strips/{b}.png')
    if b!=n: z=(r!=rb).any(-1); im[z]=r[z]
    assert im.shape==r.shape,(n,im.shape,r.shape); assert np.array_equal(im[...,3],r[...,3]),n; d=((im[...,:3]==(3,4,5)).all(-1)!=(r[...,:3]==(3,4,5)).all(-1)).sum()
    if d: print(n,'ink',d)
    q=im[...,0].astype(int)*65536+im[...,1].astype(int)*256+im[...,2]; k=(im[...,3]>0)&np.isin(q,fur)
    if k.any(): old[n]=int(k.sum())
    # the toys, hands, hearts, tongue: the same colours as in the app
    Image.fromarray(im).save(f'black/strips/{n}.png'); fr+=c['frames']
print(len(J),'clips',fr,'frames, outline the same on all'); print('leftover',old.most_common(20))

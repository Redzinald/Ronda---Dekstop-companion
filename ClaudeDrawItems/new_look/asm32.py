"""out16 + mid + meta + ov32 -> final32/: strips (the doubled ones; the rest as they were), ronda_anim.json, sounds.json, ov_all/ for atlas"""
import where
import os,json,shutil,copy,numpy as np
from PIL import Image
import sel
A=where.APP; D=json.load(open(where.BASE+'ronda_anim.json')); S=json.load(open(where.BASE+'sounds.json')); old=copy.deepcopy(D['clips'])
if not os.path.isdir('final32'): shutil.copytree('final16','final32')
for n in sel.ALL:
    c=D['clips'][n]; N=c['frames']; m=json.load(open(f'meta/{n}.json')); a,b=np.load(f'out16/{n}.npy'),np.load(f'mid/{n}.npy'); f=np.stack([a,b],1).reshape(2*N,96,96,4).copy(); f[(f[...,:3]==(22,24,30)).all(-1)&(f[...,3]>0)]=(3,4,5,255); f[f[...,3]==0]=0
    im=np.concatenate(f,1); was=np.array(Image.open(f'final16/strips/{n}.png').convert('RGBA')); assert np.array_equal(np.concatenate(f[::2],1),was),n
    Image.fromarray(im).save(f'final32/strips/{n}.png'); done=set()
    for k,v in list(c.items()):
        if k=='frames': c[k]=2*N
        elif k=='fps': c[k]=32
        elif k=='catchFrame': c[k]=2*v
        elif k=='movePxPerFrame': c[k]=m['move']; assert sum(m['move'])==sum(v)
        elif k=='moveUpPxPerFrame': c[k]=m['up']; assert sum(m['up'])==sum(v)
        elif isinstance(v,list): c[k]=m[k]; assert m[k][::2]==v,(n,k)
        elif k in('file','loop','flipFacingAtEnd'): pass
        else: raise SystemExit((n,k,v))
        assert not isinstance(c[k],list) or len(c[k])==2*N,(n,k)
    for e in S['clipEvents'].get(n,[]): e['frame']*=2
open('final32/ronda_anim.json','w',encoding='utf-8',newline='\n').write(json.dumps(D,indent=2)); os.makedirs('final32/Sounds',exist_ok=True); open('final32/Sounds/sounds.json','w',encoding='utf-8',newline='\n').write(json.dumps(S,indent=2)+'\n')
for n,c in D['clips'].items(): assert abs(c['frames']/c.get('fps',8)-old[n]['frames']/old[n].get('fps',8))<1e-9; assert Image.open(f'final32/strips/{n}.png').size==(96*c['frames'],96),n
ns=os.listdir('ov'); shutil.rmtree('ov_all',ignore_errors=True)
for k in ns:
    os.makedirs(f'ov_all/{k}')
    for f in os.listdir(f'ov/{k}'): shutil.copyfile(os.path.abspath(f'ov32/{k}/{f}' if f[:-4] in sel.ALL else f'ov/{k}/{f}'),f'ov_all/{k}/{f}')
s=open('atlas2.py').read(); s=s.replace("J = json.load(open(where.BASE + 'ronda_anim.json'))","J = json.load(open('final32/ronda_anim.json'))").replace("'final/'","'final32/'").replace("f'ov/","f'ov_all/"); assert s.count('final32')>=3 and 'ov_all' in s; open('atlas32.py','w').write(s)
print('frames',sum(old[n]['frames'] for n in sel.ALL),'->',sum(D['clips'][n]['frames'] for n in sel.ALL),'whole set',sum(c['frames'] for c in D['clips'].values()))

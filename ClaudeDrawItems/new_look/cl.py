"""clean leftover fur pixels out of ov/"""
import where
import json,glob,os,sys,numpy as np
from PIL import Image
L=lambda p:np.array(Image.open(p).convert('RGBA'))
if 'clean' in sys.argv:
    import newdog as W, wearfix, items as I, items2,items3,items4
    n=0
    for f in glob.glob('rep_*.json'):
        for q in json.load(open(f)):
            k,c=q.split('/'); it=I.BYKEY[k]; pal={tuple(v) for a in('pal','brass','vel') for v in getattr(it,a,{}).values()}; p=f'ov/{k}/{c}.png'; a=L(p); code=a[...,0].astype(int)*65536+a[...,1].astype(int)*256+a[...,2]
            bad=(a[...,3]>0)&np.isin(code,W.OLDPAL)&~np.isin(code,[v[0]*65536+v[1]*256+v[2] for v in pal]+[3*65536+4*256+5]); 
            if bad.any(): a[bad]=0; Image.fromarray(a).save(p); n+=int(bad.sum())
    print('cleaned',n,'px')

"""out/ -> final/strips/*.png, the menu pictures that show him -> final/Menu/ ; python3 mk.py"""
import where
import os,sys,json,importlib.util
import numpy as np
from PIL import Image
import kiss_make as KM
W=KM.W; G=KM.G; A=G+'../src/App/Assets/'; J=json.load(open(where.BASE+'ronda_anim.json'))['clips']; os.makedirs('final/strips',exist_ok=True); os.makedirs('final/Menu',exist_ok=True)
L=lambda p:np.array(Image.open(p).convert('RGBA'))
def strip(n):
    a=np.concatenate(np.load(f'out/{n}.npy'),1); a[(a[...,:3]==(22,24,30)).all(-1)&(a[...,3]>0)]=(3,4,5,255); return a
for n in J:
    b=n[:-4] if n.endswith('_zzz') else n; a=strip(b)
    if b!=n: o=L(A+f'Sprites/strips/{n}.png'); z=(o!=L(A+f'Sprites/strips/{b}.png')).any(-1); a[z]=o[z]
    a[a[...,3]==0]=0; assert a.shape==(96,96*J[n]['frames'],4),n; Image.fromarray(a).save(f'final/strips/{n}.png')
print(len(os.listdir('final/strips')),'strips')
import export_tricks as X, export_kiss_menu as XK
f=lambda n,i:(lambda a:np.stack(np.split(a,a.shape[1]//96,1))[i])(L(f'final/strips/{n}.png'))
ph=[X.photo(f('trick_paw',12),60,top=3),X.photo(f('happy_spin',4),60,top=3,spin=True),X.photo(f('trick_roll',13),46),X.photo(f('high_five_hit',2),60,top=3),X.photo(f('trick_flip',15),51,top=0)]
Image.fromarray(np.concatenate(ph,1)).save('final/Menu/trick_photos.png'); sys.modules['kiss']=KM.kiss; XK.X.MENU=os.path.abspath('final/Menu'); W.DR.ITEM=W.Coat(); XK.photo(); W.DR.ITEM=None
old=f0=L(A+'Sprites/strips/idle_loop.png')[:,:96]; new=L('final/strips/idle_loop.png')[:,:96]
for d in('day','night'):
    g=L(A+f'Menu/grown_shape_{d}.png'); cols,c=np.unique(g.reshape(-1,4),axis=0,return_counts=True); q=cols[cols[:,3]>0]
    m=g[...,3]>0; same=[(m==v).mean() for v in(old[...,3]>0,old[:,::-1,3]>0)]; n=new if same[0]>same[1] else new[:,::-1]; print(d,len(q),same)
    o=np.zeros_like(g); o[n[...,3]>0]=q[np.argmax([c[list(map(tuple,cols)).index(tuple(v))] for v in q])]; Image.fromarray(o).save(f'final/Menu/grown_shape_{d}.png')

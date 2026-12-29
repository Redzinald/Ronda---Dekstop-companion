"""The user's hug picture (2048 x 2048, one of its pixels is 8 wide) for the Bond page: python3 cut_hug.py <picture> [width]. It is 214 of its pixels wide, too big for the page, so it goes into fewer, 2 screen px each like the book's own art.
Each new pixel takes the colour most of it has; the dark outline wins where it covers a good part."""
import sys,os
import numpy as np
import scipy.ndimage as nd
from PIL import Image
def cut(f,cells,ink=.4):
    a=np.array(Image.open(f).convert('RGBA')).astype(np.float32); n=a.shape[0]//8; s=np.zeros((n,n,4),np.float32)
    for y in range(n):
        for x in range(n): c=a[y*8+2:y*8+6,x*8+2:x*8+6].reshape(-1,4); s[y,x]=[*np.median(c[:,:3],0),255*(np.median(c[:,3])>127)]
    ys,xs=np.nonzero(s[...,3]); s=s[ys.min():ys.max()+1,xs.min():xs.max()+1]
    l,k=nd.label(s[...,3]>0,np.ones((3,3))); z=nd.sum(np.ones_like(l),l,range(1,k+1)); thin=np.isin(l,[i+1 for i,v in enumerate(z) if v<50])      # the lines of his wagging tail: one pixel wide, so they're kept sooner
    K=12; T=np.repeat(np.repeat(thin,K,0),K,1); b=np.repeat(np.repeat(s,K,0),K,1); q=b.shape[1]/cells; H=int(np.ceil(b.shape[0]/q)); o=np.zeros((H,cells,4),np.uint8)
    for y in range(H):
        for x in range(cells):
            c=b[int(y*q):int((y+1)*q),int(x*q):int((x+1)*q)].reshape(-1,4)
            if not len(c): continue
            i=c[:,3]>127
            if i.mean()<(.34 if T[int(y*q):int((y+1)*q),int(x*q):int((x+1)*q)].any() else .5): continue
            p=c[i,:3]; d=p.max(1)<62
            if d.mean()>ink: v=np.median(p[d],0)
            else:
                p=p[~d][::3] if (~d).sum()>8 else p[::3]; u,k=np.unique(p,axis=0,return_counts=True); near=[(k[((u-w)**2).sum(1)<30**2]).sum() for w in u]; r=u[int(np.argmax(near))]; m=((p-r)**2).sum(1)<30**2; v=p[m].mean(0)
            o[y,x]=[*v.round(),255]
    return Image.fromarray(o)
if __name__=='__main__':
    im=cut(sys.argv[1],int(sys.argv[2]) if len(sys.argv)>2 else 142); im.save(sys.argv[3] if len(sys.argv)>3 else os.path.dirname(os.path.abspath(__file__))+'/pictures/hug.png'); print(im.size)

"""The book with the user's own ten pictures (pictures/sheet.png and roll.png). They go in unchanged: one of their pixels is 3 on the screen, the book's own art is 2. Writes WORK/outw/, assets.py goes on from there."""
from paths import *
import pages; from pages import *
CWID,CHEI=196,234
N=['cover','contents','about','feed','energy','mood','grow','clothing','shop']; Z=3
SH=np.array(Image.open(HERE+'/pictures/sheet.png'))
def pic(n):
    if n=='tricks': return Image.open(HERE+'/pictures/roll.png')      # from his third sheet, cut by new/cut3.py
    if n=='bond': return Image.open(HERE+'/pictures/hug.png')      # his fourth picture, cut by cut_hug.py
    i=N.index(n); y=(i//3)*133; c=SH[y:y+134,(i%3)*100:(i%3)*100+100].copy()
    if n!='cover': c[...,3]=np.where(c[...,3]<100,0,255)
    ys,xs=np.nonzero(c[...,3]>0); return Image.fromarray(c[ys.min():ys.max()+1,xs.min():xs.max()+1]) if n!='cover' else Image.fromarray(c)
big=lambda im:im.resize((im.width*Z,im.height*Z),0)
pages.ART=lambda n,A=pages.ART:A(n) if n.startswith('stall') else Image.new('RGBA',(1,1))   # the old dog stays out
def put(page,n,cx,bottom):
    im=Image.open(f'outw/{page}.png').convert('RGBA'); p=big(pic(n)) if n!='bond' else pic(n).resize([v*2 for v in pic(n).size],0); im.alpha_composite(p,(round(cx-p.width/2),bottom-p.height)); im.save(f'outw/{page}.png'); print(n,p.size,'x',round(cx-p.width/2),round(cx+p.width/2),'top',bottom-p.height)
def cover7():
    im=Image.new('RGBA',(CWID,CHEI),CLEAR); w,h=170,212; S=168                                    # S: top of the strap
    bk=leather(w,h,5).im; 'b' in BARE or drop(im,edged(bk,'2a1a10'),12,13,0,4,70); pg=Art(w-6,h-6); pg.rect(0,0,w-6,h-6,'2a1a10'); pg.rect(0,0,w-7,h-7,'f8edda')
    for x in range(w-14,w-7,2): pg.rect(x,0,1,h-7,'cdb78f')
    for y in range(h-14,h-7,2): pg.rect(0,y,w-7,1,'cdb78f')
    'b' in BARE or im.alpha_composite(pg.im,(12,13)); f=leather(w-6,h-8,4); W2,H2=f.w,f.h; f.rect(0,0,13,H2,'8f2423'); f.rect(13,0,1,H2,'6d1a1a'); f.rect(14,0,1,H2,'c43a34'); stitches(f,18,4,W2-6,H2-8); drop(im,edged(bitemask(f.im,[(W2+2,-2,17),(W2-17,-4,11),(W2+4,19,10)]),'2a1a10'),8,10,2,2,90)
    if MARKED:
        K.drip(im,163,38,22,1.8,1); K.drip(im,154,28,12,1.3,3)
    up=lambda q:q.resize((q.width*2,q.height*2),0); o=up(im); d=np.array(big(pic('cover'))); cx=194; x0,y0=cx-150,S*2-105*Z; L=np.zeros((CHEI*2,CWID*2,4),np.uint8); L[y0:y0+d.shape[0],x0:x0+300]=d
    line=(np.arange(CHEI*2)>=S*2)[:,None]; soft=L[...,3]<235; xx,yy=np.meshgrid(np.arange(CWID*2),np.arange(CHEI*2))
    r=L.copy(); r[~soft|line|(xx<56)|(xx>=326)|(yy<30)]=0; o.alpha_composite(Image.fromarray(r))            # the rays, inside the stitches
    q=Image.new('RGBA',(CWID,CHEI),CLEAR); lb=Art(118,36); lb.rect(0,0,118,36,'2a1a10'); lb.rect(1,1,116,34,'f8edda'); lb.rect(3,3,112,1,'d8c096'); lb.rect(3,32,112,1,'d8c096'); drop(q,lb.im,33,19,0,2,70); o.alpha_composite(up(q))
    b=L.copy(); b[soft|line]=0; o.alpha_composite(Image.fromarray(b))                                       # him
    q=Image.new('RGBA',(CWID,CHEI),CLEAR); drop(q,strap(168,15),7,S,0,2,90); q.alpha_composite(buckle(),(149,S-3)); q.alpha_composite(Image.new('RGBA',(9,2),hexa('b9c3ca')),(152,S+6)); q.alpha_composite(bigtag(),(84,S+11)); o.alpha_composite(up(q))
    b=L.copy(); b[soft|~line]=0; dx=np.abs(np.arange(CWID*2)-cx); b[S*2:S*2+Z,(dx>97)|(dx<47)]=0; o.alpha_composite(Image.fromarray(b)); o.save('outw/scover.png')
# --- what he did to it (MARKS=1): only torn-out bites and saliva. No paw prints, no tooth marks, no scratches (the user's word)
def d_grow(im): K.bite(im,[(194+i*11,217+(i%2),8+(i*5%3)) for i in range(4)],2.2,seed=5); K.bite(im,[(272+i*11,217+(i%2),8+(i%2)*2) for i in range(4)],2.2,seed=6); K.scraps(im,[(242,212),(259,213)])
nothing=lambda im:None
def d_tricks(im): K.wet(im,[(35,177,13,4.8),(46,179,9,3.4),(27,179,7,3)],shine=[(31,174.8,4),(44,177.4,2.6)]); K.wet(im,[(21,170.5,2,1.5)])
def d_clothing(im): K.bite(im,[(191,217,10),(205,218,15),(220,217,11)],seed=7); K.scraps(im,[(184,204),(229,207)])
pages.MARKS.update(about=nothing,bond=nothing,grow=d_grow,mood=nothing,tricks=d_tricks,clothing=d_clothing)
pages.m_contents=lambda im:(K.bite(im,[(240,217,12),(257,216,18),(275,217,13)],seed=3),K.scraps(im,[(230,198),(285,199),(293,206)]))
if __name__=='__main__':
    cover7(); openbook('s0',None,contents,back=False); put('s0','contents',160,410)
    for i,(n,m) in enumerate((('about',None),('grow',None),('feed','food'),('energy','energy'),('mood','mood'),('bond',None),('tricks',None),('clothing',None),('shop',None))): openbook(f's{i+1}',i,chapter(n,m)); put(f's{i+1}',n,187,350)

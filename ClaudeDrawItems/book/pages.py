"""The open book: leather, paper, tabs, folded corners, the X, his collar. Run by book.py. BARE and MARKS: see README.md."""
from paths import *
import os; BARE=os.environ.get('BARE','')      # for the animations: c = without the collar, t = without the tabs, b = cover without the pages behind it
MARKED=os.environ.get('MARKS')=='1'      # MARKS=1: with page counter and dog marks
import os
from art import *
from art import OBJ,E,R,G
os.makedirs('outw',exist_ok=True)
BW,BH=380,234
def leather(w,h,seed):
    a=Art(w,h); a.rect(0,0,w,h,'a82c2a'); r=random.Random(seed)
    for _ in range(w*h//45): a.rect(r.randint(0,w),r.randint(0,h),r.choice([1,2,2,3]),1,r.choice(['9a2625','b43431']))
    a.rect(1,1,w-2,1,'d8433a'); a.rect(1,1,1,h-2,'c43a34'); a.rect(1,h-4,w-2,3,'7c1f1f')
    return a
def stitches(a,x0,y0,x1,y1,c='f0c68a'):
    for x in range(x0,x1-2,5): a.rect(x,y0,3,1,c); a.rect(x,y1,3,1,c)
    for y in range(y0+3,y1-2,5): a.rect(x0,y,1,3,c); a.rect(x1,y,1,3,c)
SMALL={k:None for k in OBJ}
DR={'breed':(23,26,tag),'feed':(28,22,bowl),'play':(24,24,tball),'bored':(30,20,shoe),'train':(25,25,hoop),'nip':(24,26,bell),'sleep':(32,21,bed),'grow':(17,26,ruler)}
def small(k,q):
    w,h,f=DR[k]; S=16; im=Image.new('RGBA',(w*S,h*S),CLEAR); f(ImageDraw.Draw(im),S); nw,nh=round(w*q),round(h*q)
    a=np.array(im)[((np.arange(nh)+.5)*h*S/nh).astype(int)][:,((np.arange(nw)+.5)*w*S/nw).astype(int)]
    o=np.zeros((nh+2,nw+2,4),np.uint8); o[1:-1,1:-1]=a; m=o[...,3]>0; e=np.zeros_like(m); e[1:]|=m[:-1]; e[:-1]|=m[1:]; e[:,1:]|=m[:,:-1]; e[:,:-1]|=m[:,1:]; o[e&~m]=hexa('2a1a10'); return Image.fromarray(o)
for k in SMALL: SMALL[k]=small(k,{'feed':.62,'bored':.62,'sleep':.6,'play':.6,'train':.62}.get(k,.62))
DR['love']=(24,22,lambda d,S:[G(d,S,[(12,21),(1,9),(1,4),(5,0),(9,1),(12,4),(15,1),(19,0),(23,4),(23,9)],'e05563'),R(d,S,4,3,4,2,'f79aa4')])
DR['wear']=(26,22,lambda d,S:[G(d,S,[(8,0),(18,0),(26,5),(23,11),(19,9),(19,22),(7,22),(7,9),(3,11),(0,5)],'4f8fd0'),G(d,S,[(9,0),(17,0),(13,4)],'2b4c78'),R(d,S,16,9,3,13,'3569a4'),R(d,S,7,14,12,2,'f3cf73')])
DR['shop']=(28,18,lambda d,S:[E(d,S,1,1,8,8,'fffaf0'),E(d,S,1,9,8,8,'fffaf0'),E(d,S,19,1,8,8,'fffaf0'),E(d,S,19,9,8,8,'fffaf0'),R(d,S,6,5,16,8,'fffaf0'),R(d,S,7,11,14,2,'d9cbb0'),E(d,S,2,13,6,3,'d9cbb0'),E(d,S,20,13,6,3,'d9cbb0')])
KEYS=['breed','grow','feed','sleep','love','bond','train','wear','shop']      # the tabs, same order as CH in texts.py
for k in KEYS: SMALL[k]=None if k=='bond' else small(k,{'breed':.55,'grow':.55,'train':.56,'play':.56,'love':.6,'wear':.6,'feed':.6,'bored':.6,'sleep':.6,'shop':.6}[k])
def menuhoop():
    """the hoop on its stand from the Tricks tab of the app's own menu"""
    a=np.array(picture('tabs_day_6f').convert('RGBA'))[8:22,57:72].copy(); r,g,b=(a[...,q].astype(int) for q in range(3)); keep=(r+g+b<170)|((r>170)&(g<90))|((r>225)&(g>210)&(b>190))|((r>120)&(r<190)&(g<60)); a[~keep]=0; ys,xs=np.nonzero(a[...,3]); return Image.fromarray(a[ys.min():ys.max()+1,xs.min():xs.max()+1])
SMALL['train']=menuhoop()
def menubond():
    """his collar with the tag, from the Bond sign on the Stats page"""
    a=np.array(picture('stat_bond_day').convert('RGBA'))[7:17,3:14].copy(); r,g,b=(a[...,q].astype(int) for q in range(3)); a[~((r+g+b<170)|(b>r+40)|((r>230)&(g>150)&(b<100))|(r+g+b>620))]=0; return Image.fromarray(a)
SMALL['bond']=menubond()

def buckle(): 
    a=Art(18,20); a.rect(0,0,18,20,'2a1a10'); a.rect(1,1,16,18,'b9c3ca'); a.rect(1,1,16,1,'e6ecef'); a.rect(1,17,16,2,'7f8b94'); a.rect(4,4,10,12,'2a1a10'); a.rect(5,5,8,10,CLEAR)
    return a.im
def strap(n,h=14,vert=False):
    a=Art(n,h); a.rect(0,0,n,h,'2a1a10'); a.rect(0,1,n,h-2,'4f8fd0'); a.rect(0,1,n,2,'8fc0ec'); a.rect(0,h-3,n,2,'3569a4')
    for x in range(2,n-2,4): a.rect(x,4,2,1,'b7d8f4'); a.rect(x,h-5,2,1,'b7d8f4')
    return a.im.transpose(Image.ROTATE_90) if vert else a.im
def bigtag():
    def f(d,S):
        d.ellipse([9*S,0,17*S,8*S],outline=hexa('9aa5ad'),width=int(1.7*S)); E(d,S,1,6,24,23,'c08a2c'); E(d,S,2,7,21,20,'f3cf73'); E(d,S,4,9,17,16,'e4b550')
        for x,y,w,h in((7,13,2,3),(10,11,2,3),(14,11,2,3),(17,13,2,3),(9,17,8,5)): R(d,S,x,y,w,h,'8a5228')
    return vec(26,30,f)
def ear(im,x,y,n,left=False):
    """the corner of the page itself, folded over: its back is the same paper, and the next page lies under it"""
    c=np.array(im); r=random.Random(7); specks={(r.randint(2,n),r.randint(2,n)) for _ in range(9)}
    def px(i,j,col):
        X=x+(n-1-i if left else i)
        c[y+j,X]=hexa(col)
    for j in range(n-1):                       # the last row and column are the page edges, they stay
        for i in range(n-1):
            d=i+j-n
            if d>=0: px(i,j,('b99e70','cdb486','dcc7a0','e6d5b2','eddfc3','f3e6cf','f6ead5')[min(d,6)] if d<8 else 'f8edda')
            elif i+j>=2:
                q=-d; col='fffaf0' if 5<=q<=7 else ('d2b98a','e2cfa6','efe0c2','f8edda')[q-1] if q<5 else 'f8edda' if q<15 else 'f3e6cd' if q<21 else 'eddfc3'
                if (i,j) in specks or (i-1,j) in specks: col='eddfc3'
                px(i,j,'b0905c' if i==0 or j==0 or i+j==2 else col)
    for k in range(3,n-1):                     # its soft shadow on the page
        for q,a in((1,'e4d2ac'),(2,'f0e2c6')):
            if k+q<n: px(-q,k,a); px(k,-q,a)
    px(-1,2,'f0e2c6'); px(2,-1,'f0e2c6'); px(0,1,'e4d2ac'); px(1,0,'e4d2ac'); px(0,0,'f0e2c6')
    return Image.fromarray(c)
def inkx(im,cx=321,cy=27):
    """close: an X written on the page by hand, two quick strokes that get thin at the end"""
    r=random.Random(5); p={}
    for (x0,y0),(x1,y1),(bx,by) in(((-6,-6),(6.4,6.2),(.15,-.3)),((6,-6.6),(-6.4,6.4),(.35,.3))):
        for k in range(81):
            t=k/80; x=x0+(x1-x0)*t+bx*4*t*(1-t); y=y0+(y1-y0)*t+by*4*t*(1-t); w=1.3*(1-.5*t**2.4)*min(1,.55+t*5)
            for j in range(-2,3):
                for i in range(-2,3):
                    X,Y=round(x)+i,round(y)+j; d=math.hypot(X-x,Y-y)
                    if d<=w: p[X,Y]=min(p.get((X,Y),9),d/w)
    for (x,y),d in p.items(): im.putpixel((cx+x,cy+y),hexa('6e4c28' if d<.78 or r.random()<.45 else '9a7448'))
TABS=(0,1,2,3,0,2,1,3,0)      # their colours; the collar and the shirt are blue, so not on blue
X0,Y0,CW,CHH=4,10,344,216; PX,PY,PW,PH=11,14,330,204; MID=PX+PW//2
def openbook(name,picked=None,deco=None,left_stack=3,back=True):
    im=Image.new('RGBA',(BW,BH),CLEAR)
    d=leather(CW,CHH,4); stitches(d,3,2,CW-4,CHH-3)
    bites=[(-2,-2,17),(17,-4,11),(-4,19,10)]; cov=edged(bitemask(d.im,bites),'2a1a10'); drop(im,cov,X0,Y0,0,4,70)
    # cloth tabs, one per chapter, under the pages' edge
    for i,k in enumerate(KEYS if 't' not in BARE else []):
        on=i==picked; w=36 if on else 31; t=Art(w,18); c=('f8edda','fffaf0','cdb78f') if on else (['e9b44c','8fc0ec','a6cf8a','f0a58c'][TABS[i]],['f6d58a','b7d8f4','c6e4b0','f9c8b6'][TABS[i]],['b8862e','5f97c9','79a35f','c47a62'][TABS[i]])
        t.rect(0,0,w,18,'2a1a10'); t.rect(0,1,w-1,16,c[0]); t.rect(0,1,w-1,1,c[1]); t.rect(0,15,w-1,2,c[2]); 
        for q in((w-1,0),(w-1,17)): t.px(*q,CLEAR)
        x=PX+PW-3; y=PY+6+i*21; drop(im,t.im,x,y,0,1,60); o=SMALL[k]; im.alpha_composite(o,(x+(w+3)//2-o.width//2,y+9-o.height//2))
    pg=Art(PW,PH); pg.rect(0,0,PW,PH,'b89f74'); pg.rect(0,0,PW,PH-1,'cdb78f')
    for q in range(0,6,2): pg.rect(q,0,1,PH-5+q//2,'f8edda'); pg.rect(PW-1-q,0,1,PH-5+q//2,'f8edda')
    pg.rect(4,PH-3,PW-8,1,'f8edda'); pg.rect(6,0,PW-12,PH-5,'f8edda'); r=random.Random(3); m=PW//2
    for _ in range(330): x,y=r.randint(8,PW-12),r.randint(2,PH-8); pg.rect(x,y,r.choice([1,2,3]),1,'f3e6cd')
    for k,c in enumerate(('b99e70','cdb486','dcc7a0','e6d5b2','eeddc0','f3e6cf')): pg.rect(m-1-k,0,1,PH-5,c); pg.rect(m+k,0,1,PH-5,c)
    pb=bitemask(pg.im,[(-7,-5,20),(12,-8,14),(-9,16,12)]); a=np.array(pb); mm=a[...,3]>0; q=np.pad(mm,1); inn=q[:-2,1:-1]&q[2:,1:-1]&q[1:-1,:-2]&q[1:-1,2:]; yy,xx=np.mgrid[:PH,:PW]; a[mm&~inn&(xx<30)&(yy<30)]=hexa('b08a5a')
    im.alpha_composite(Image.fromarray(a),(PX,PY))
    if picked is not None:                       # the picked tab grows out of the page
        im.alpha_composite(Image.new('RGBA',(5,14),hexa('f8edda')),(PX+PW-5,PY+8+picked*21))
    n=26; im=ear(im,PX+PW-n-5,PY+PH-n-4,n)
    if back: im=ear(im,PX+5,PY+PH-n-4,n,True)
    if deco: deco(im)
    # his collar, the bookmark
    if 'c' not in BARE: s=strap(64,11,True); im.alpha_composite(s,(MID-5,4)); im.alpha_composite(bigtag(),(MID-14,64))
    inkx(im)
    im.resize((BW*2,BH*2),0).save(f'outw/{name}.png'); return im

ART=lambda n:Image.open(f'{HERE}/pictures/{n}.png').convert('RGBA')
def slots(im,x,y,kind,n,c):
    """his real sign from the Stats page, n of ten slots filled"""
    s=picture(f'stat_{kind}_day').copy(); d=ImageDraw.Draw(s); a,b={'g':('b6e67a','6fb83f'),'o':('ffd98a','f0a02e'),'r':('ff9c8a','d9402f'),'b':('a9d6ff','4a93dc')}[c]
    for i in range(n): d.rectangle([17+4*i,9,19+4*i,10],fill=hexa(a)); d.rectangle([17+4*i,11,19+4*i,15],fill=hexa(b))
    drop(im,s,x,y,0,1,50)
import marks as K
def m_contents(im):
    K.track(im,[(292,176),(250,150),(316,124),(286,44)],7,1.25,6); K.bite(im,[(240,217,12),(257,216,18),(275,217,13)],seed=3); K.scraps(im,[(230,198),(285,199),(293,206)])
def m_about(im): K.track(im,[(192,196),(226,150),(270,176),(326,122)],7,1.4,6)
def m_feed(im): K.bite(im,[(268,13,10),(284,12,15),(299,13,10)],seed=2); K.drip(im,279,28,5,1.5); K.drip(im,290,26,8,1.6,2); K.crumbs(im,[(128,182),(141,187),(150,179),(160,185),(290,184),(299,189),(306,181)])
def m_energy(im): K.wet(im,[(36,177.5,17,6),(50,179.5,12,4.4),(25,180,8,3.6),(42,182,9,3)],shine=[(31,174.6,5),(48,177,3)]); K.wet(im,[(19.5,170,2.2,1.6)])
def m_mood(im): K.claws(im,104,20,3,22,1.9); K.claws(im,272,18,4,18,2.1,5,4); K.teethmark(im,62,34,1.15,-.12)
def m_grow(im):
    K.track(im,[(192,142),(230,170),(270,132),(328,156)],5,1.45,6,seed=9); K.track(im,[(196,178),(236,186),(276,160),(328,178)],10,.66,5,seed=30)
    K.bite(im,[(194+i*11,217+(i%2),8+(i*5%3)) for i in range(4)],2.2,seed=5); K.bite(im,[(272+i*11,217+(i%2),8+(i%2)*2) for i in range(4)],2.2,seed=6); K.scraps(im,[(242,212),(259,213)])
def m_tricks(im): K.track(im,[(188,172),(292,186),(356,138),(284,108),(222,142),(262,184),(336,164)],8,1.3,5.6,a0=180,a1=60)      # round and round
def m_clothing(im): K.track(im,[(192,190),(232,146),(276,190),(328,142)],6,1.45,6.2,a0=190,a1=40)
def m_shop(im): K.bite(im,[(264,13,12),(281,12,18),(298,13,12)],seed=4); K.crumbs(im,[(254,30),(303,30),(310,24),(296,37),(142,184),(151,180),(160,187)])
MARKS=dict(about=m_about,feed=m_feed,energy=m_energy,mood=m_mood,grow=m_grow,tricks=m_tricks,clothing=m_clothing,shop=m_shop)
def contents(im):
    MARKED and m_contents(im)
    im.alpha_composite(ART('base'),(20,84))
    for i in range(9): im.alpha_composite(paw('7a4a24',255,9+i,1,[-8,6,0,10,-6,8,-4,5,-7][i]),(MID+16,PY+12+i*19))
def pagepaw(im,cx=248,cy=203,c='ecdcbc',e='e3d0ab'):
    """the faded paw under the page number"""
    yy,xx=np.mgrid[:im.height,:im.width]; o=lambda x,y,a,b,q=0:(((xx-x)*math.cos(q)+(yy-y)*math.sin(q))/a)**2+((-(xx-x)*math.sin(q)+(yy-y)*math.cos(q))/b)**2<=1
    m=o(cx,cy,7.2,5.4)|o(cx-4.2,cy+2.6,4.4,3.8)|o(cx+4.2,cy+2.6,4.4,3.8)
    for x,y,a,b,q in((-10.6,-5,2.7,3.9,-.4),(-4,-10.6,2.9,4.3,-.12),(4,-10.6,2.9,4.3,.12),(10.6,-5,2.7,3.9,.4)): m|=o(cx+x,cy+y,a,b,q)
    l=np.zeros((im.height,im.width,4),np.uint8); l[m]=hexa(c); l[m&~np.roll(m,-1,0)]=hexa(e); im.alpha_composite(Image.fromarray(l))
def chapter(name,meter=None):
    def deco(im):
        MARKED and MARKS[name](im); pagepaw(im); a=ART(name); im.alpha_composite(a,(14,176-a.height))
        if name=='bond':
            for i,n in enumerate((2,5,8,10)): slots(im,MID+16,76+i*24,'bond',n,'b')
        elif meter:
            for i,(n,c) in enumerate(((8,'g'),(4,'o'),(1,'r'))): slots(im,MID+16,73+i*26,meter,n,c)
        if name=='shop':
            for i,k in enumerate(('snacks','clothing','toys')): drop(im,ART('stall_'+k),MID+16,67+i*34,0,1,45)
    return deco

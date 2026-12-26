"""Scratch: the original head with crisp hair detail. scale=1: same pixels. scale=2: twice the pixels, same size on screen."""
import numpy as np, math
import heads3 as H
from heads3 import ORG, K, INV, C, rnd
import rig as R
RM=dict(
 mask=[(8,14,18),(14,21,28),(19,27,35),(28,34,43),(37,41,52),(50,58,68),(67,77,86),(90,100,112)],
 pale=[(107,66,51),(142,99,72),(150,130,116),(175,176,174),(186,192,196),(204,211,216)],
 blaze=[(86,96,106),(117,128,137),(134,146,154),(156,166,173),(175,183,186),(194,201,207),(214,220,225)],
 cheek=[(84,47,33),(110,66,44),(145,99,67),(168,116,76),(188,136,94),(203,155,116),(220,176,138)],
 ear=[(60,33,25),(87,48,30),(107,66,48),(145,99,67),(178,126,84),(203,159,124)])
RM['muzzle']=RM['blaze']; RM['blazeedge']=RM['blaze0']=[(37,41,52),(52,60,70),(67,77,86),(90,100,110),(117,128,137)]
RM['nearear']=RM['farear']=RM['ear']; RM['earback']=RM['mask']; RM['brow']=RM['lip']=RM['cheek']
lum=lambda c: float(c[0])*.3+float(c[1])*.59+float(c[2])*.11
def level(k,c):
    ls=[lum(q) for q in RM[k]]; return float(np.interp(lum(c),ls,range(len(ls))))
def epx(a):
    """scale2x on a packed image or label map"""
    return R.scale2x(a)
CL=sorted({k for k in K.ravel() if k}); LAB=np.array([[CL.index(k)+1 if k else 0 for k in r] for r in K],np.uint32)
AMP=dict(nearear=.8,farear=.7,earback=.8,brow=.6,cheek=.8,lip=.5,pale=.5,blaze=.75,blazeedge=.5,muzzle=.75,mask=.9)
def detail(scale=1,amp=1.0,feat=True,seed=5,dens=None,own=.55):
    g=np.random.default_rng(seed); img=ORG; lab=LAB; f0=(ORG[...,3]>0)
    if scale==2:
        img=R._unpack(epx(R._pack(ORG))); lab=epx(LAB)
    out=img.copy(); h,w=lab.shape; pts=[(x,y) for y in range(h) for x in range(w) if lab[y,x]]
    L0=np.zeros((h,w)); 
    for x,y in pts: L0[y,x]=level(CL[lab[y,x]-1],img[y,x,:3])
    base={}; r=2*scale
    for x,y in pts:                                                  # the original shading, with its checkerboard evened out
        s=t=0
        for v in range(-r,r+1):
            for u in range(-r,r+1):
                if 0<=y+v<h and 0<=x+u<w and lab[y+v,x+u]==lab[y,x]:
                    q=math.exp(-(u*u+v*v)/(1.6*scale*scale)); s+=q*L0[y+v,x+u]; t+=q
        base[x,y]=own*L0[y,x]+(1-own)*s/t if scale==1 else .2*L0[y,x]+.8*s/t
    lev={p:-.25 for p in pts}; n=int(len(pts)*(dens or (.42 if scale==1 else .3)))
    roots=[pts[i] for i in g.choice(len(pts),n,replace=False)]; roots.sort(key=lambda p:-(p[0]*.8+p[1]*.4))
    grp=lambda k: H.JOIN.get(k,k)
    for x,y in roots:
        k=CL[lab[y,x]-1]; dx,dy=H.FL[k]; m=math.hypot(dx,dy); a=g.normal(0,.2)
        if k=='mask' and y/scale<27: dx,dy=(.55,-.6); m=math.hypot(dx,dy)          # over the crown it lies back and up
        dx,dy=(dx*math.cos(a)-dy*math.sin(a))/m,(dx*math.sin(a)+dy*math.cos(a))/m
        d=float(g.choice([-1.5,-.8,.6,1.3,2.1],p=[.22,.2,.24,.22,.12])); ln=int(g.integers(2,4)) if scale==1 else int(g.integers(3,8))
        for t in range(ln):
            q=(int(round(x+dx*t)),int(round(y+dy*t)))
            if q in lev and grp(CL[lab[q[1],q[0]]-1])==grp(k): lev[q]=d
            else: break
        q=(int(round(x+dx*ln)),int(round(y+dy*ln)))
        if q in lev and g.random()<.5: lev[q]=-1.6
    for (x,y),d in lev.items():
        k=CL[lab[y,x]-1]; ra=RM[k]; out[y,x,:3]=ra[max(0,min(len(ra)-1,int(round(base[x,y]+d*AMP[k]*amp))))]
    if feat: (feat1 if scale==1 else feat2)(out)
    return out
def feat1(o):
    def S(x,y,c): o[y,x,:3]=c
    S(5,35,(37,41,52)); S(6,35,(67,77,86)); S(7,36,(28,34,43)); S(6,37,(19,27,35))
    for x,y in((11,35),(13,36),(10,37),(12,38)): S(x,y,(117,128,137))
    S(16,30,(107,62,36)); S(16,31,(145,90,54)); S(15,31,(32,20,16))
    S(14,27,(210,152,104)); S(13,28,(190,135,90)); S(15,28,(110,64,43))
def feat2(o):
    """twice the pixels: a real eye, a nose with a nostril, whisker rows"""
    def P(x0,y0,rows,pal):
        for j,r in enumerate(rows):
            for i,ch in enumerate(r):
                if ch!='.': o[y0+j,x0+i]=(*pal[ch],255)
    E=dict(k=(3,4,5),d=(14,18,24),b=(58,33,21),B=(98,56,33),l=(140,88,52),w=(250,250,248),r=(150,98,66),m=(37,41,52))
    P(26,57,["...kkkkkk...",
             ".kkkkkkkkkk.",
             ".kkkbBkkBkkk",
             "..kBwwkkkBkk",
             "..kBwwkkBbk.",
             "...kblBBbkr.",
             "....kkkkkrr."],E)
    P(16,57,["kkkk","kkbk","kkwk","kkBk","kkbk","kkkk"],E)
    NO=dict(k=(3,4,5),d=(14,18,23),n=(28,33,40),h=(58,66,77),H=(112,122,134))
    P(9,68,["..nhhhnn..",
            ".nhHHhnndd",
            "dnhhhnnddd",
            "dnnnddkkdd",
            "ddndkkkkkd",
            "dddkkkkkdd",
            ".ddddkkddd",
            "..dddddddd"],NO)
    for x,y in((23,70),(27,71),(22,73),(26,74),(24,76)): 
        if o[y,x,3]: o[y,x,:3]=(96,106,116)

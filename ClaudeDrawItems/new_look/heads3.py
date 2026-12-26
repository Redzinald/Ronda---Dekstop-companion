"""Scratch: the original head, same shape and colours, with its flat and checkered areas redrawn as hairs."""
import numpy as np, math, neck as N, fur as F
from fur import *
ORG=head_a(); L_=[[INV.get(tuple(int(v) for v in ORG[y,x,:3])) if ORG[y,x,3] else None for x in range(ORG.shape[1])] for y in range(ORG.shape[0])]
FIX=set('abc')
EYE={(x,y) for x in range(14,18) for y in (29,30,31)}-{(17,29)}|{(8,28),(8,29),(9,29),(8,30),(9,30),(10,30),(8,31),(9,31)}
def cls(x,y):
    ch=L_[y][x]
    if ch is None or (x,y) in EYE: return None
    if ch in FIX: return None
    if x<=9 and 33<=y<=39 and ch in 'defnhi': return None        # round the nose
    tan=ch in 'hijkpqvwy'
    if y<=27 and x>=20 and (tan): return 'nearear'
    if y<=24 and x<=13 and (tan): return 'farear'
    if y<=23 or (x>=25 and y<=30): return 'earback' if not tan else 'nearear'
    if tan: return 'brow' if y<=28 and x<=16 else 'cheek' if x>=13 or y<36 else 'lip'
    if ch in 'xzABCt' : return 'pale' if x>=18 and y>=34 else 'blaze' if y<=32 else 'muzzle'
    return 'blazeedge' if x<=13 and y<=33 else 'muzzle' if y>=34 and x<17 else 'mask'
K=np.array([[cls(x,y) for x in range(ORG.shape[1])] for y in range(ORG.shape[0])],object)
FL=dict(nearear=(.18,-1),farear=(-.55,-1),earback=(.2,-1),brow=(.6,-.8),cheek=(.85,.55),lip=(1,0),pale=(.9,.5),blaze=(.12,-1),blazeedge=(.12,-1),muzzle=(1,.22),mask=(1,.3))
JOIN=dict(blazeedge='mask',pale='cheek')
def mean(x,y,k):
    s=np.zeros(3); w=0
    for v in range(-2,3):
        for u in range(-2,3):
            if 0<=y+v<K.shape[0] and 0<=x+u<K.shape[1] and K[y+v,x+u]==k:
                g=math.exp(-(u*u+v*v)/2.2); s+=g*ORG[y+v,x+u,:3].astype(float); w+=g
    return s/w
MEAN={(x,y):mean(x,y,K[y,x]) for y in range(K.shape[0]) for x in range(K.shape[1]) if K[y,x]}
AMP=dict(nearear=1.1,farear=1.0,earback=1.2,brow=.8,cheek=1.0,lip=.6,pale=.7,blaze=.75,blazeedge=.8,muzzle=.75,mask=1.5)
def shade(c,d): return np.clip(c*(1+.15*d)+(4*d if c.sum()<200 else 0),4,240)
def detail(amp=1.0,feat=True,dens=.55,seed=4):
    g=np.random.default_rng(seed); out=ORG.copy(); lev={}
    for p in MEAN: lev[p]=-.35
    pts=list(MEAN); n=int(len(pts)*dens); roots=[pts[i] for i in g.choice(len(pts),n,replace=False)]
    roots.sort(key=lambda p:-(p[0]*.8+p[1]*.4))
    for x,y in roots:
        k=K[y,x]; dx,dy=FL[k]; m=math.hypot(dx,dy); a=g.normal(0,.18); dx,dy=(dx*math.cos(a)-dy*math.sin(a))/m,(dx*math.sin(a)+dy*math.cos(a))/m
        d=float(g.choice([-1.4,-.7,.5,1.3,2.1],p=[.2,.22,.24,.22,.12])); ln=int(g.integers(2,5))
        for t in range(ln):
            q=(int(round(x+dx*t)),int(round(y+dy*t)))
            if q in MEAN and (K[q[1],q[0]]==k or JOIN.get(K[q[1],q[0]],K[q[1],q[0]])==JOIN.get(k,k)): lev[q]=d+(.3 if t==ln-1 else 0)
            else: break
        q=(int(round(x+dx*ln)),int(round(y+dy*ln)))
        if q in MEAN and g.random()<.45: lev[q]=-1.5
    for (x,y),d in lev.items():
        d=round(d*2)/2; out[y,x,:3]=shade(MEAN[x,y],d*AMP[K[y,x]]*amp)
    if feat:
        S=lambda x,y,c: out.__setitem__((y,x,slice(0,3)),c)
        S(5,35,(34,39,47)); S(6,35,(66,74,86)); S(7,35,(40,46,55)); S(5,36,(3,4,5)); S(7,36,(24,28,35)); S(6,37,(20,23,29))     # wet nose: a shine, the nostril
        for x,y in((11,35),(13,36),(10,37),(12,38)): S(x,y,shade(MEAN.get((x,y),np.array([170.,178,182])),-2.6))                  # whisker dots
        S(16,30,(104,60,34)); S(16,31,(140,84,48)); S(15,31,(26,17,14)); S(17,30,(10,11,14)); S(14,32,shade(MEAN[14,32],-1.2)) if (14,32) in MEAN else 0
        S(13,28,shade(MEAN.get((13,28),MEAN[14,28]),.6)); S(14,27,(206,146,98)); S(15,28,(118,66,40))                               # the brow dot, lit from above
        for x,y in((19,41),(21,41),(18,42),(20,42),(22,42)):                                                                       # pale throat hairs
            if out[y,x,3] and K[y,x] in('cheek','pale'): S(x,y,shade(MEAN[x,y],1.6))
    return out
def dress(hd):
    F.SIL=N.sil(N.NAPE[1],N.THR[1]); new=N.S0(hd); o=np.load('body_final.npy').copy()
    for y in range(0,71):
        e=44+int(rnd(y//2,3,9)*4)-(1 if y>62 else 0)
        if y<49: e=48
        o[y,:e]=new[y,:e]
    return o

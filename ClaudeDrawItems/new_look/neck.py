import numpy as np, math, fur as F
from fur import *
BASE=list(F.SIL); NOTHROAT=False
REST=BASE[5:20]            # from the middle of the back round to the brisket: unchanged
def sil(nape,throat): return nape+[p for p in BASE if (p[0]>=51 and p[1]<60) or p[1]>=66][:]+throat
NAPE={1:[(36,39.8),(39.2,42.6),(42.4,45.6),(46.6,47.6)], 2:[(36,40.4),(38.8,43.8),(42,46.7),(46.6,47.8)], 3:[(36.4,38.9),(40.2,41.8),(43.6,45.2),(47,47.4)]}
THR={1:[(24.2,62.8),(24.7,57.6),(26.8,52.4),(29.2,47.6),(32,43.4)], 2:[(24.3,63),(25.7,58),(28.6,53),(30.4,48.4),(32.6,44)], 3:[(23.5,62.6),(23.3,57),(25,51.8),(28.4,47),(32,43)]}
bt,ft=F.body_tone,F.front_tone
def band(x,y):
    """how dark the chest band is here: black in front, fading hair by hair into the shoulder"""
    j=(rnd(int(x+y*.4)//1,y//3,41)-.5)*3
    e=33.5+(y-50)*.22+j                      # the band slants back toward the shoulder, as in the photos
    return max(0.,min(1.,(e+3.2-x)/4.2)) if 50<y<67 else 0.
def body_tone(x,y):
    r,l=bt(x,y)
    if r=='rust' and y<55 and (NOTHROAT or x>31.4-(y-47)*.3): r,l='coat',1.6+(sm(x,y,6,3,4)-.5)*2
    if r=='coat' and x<42 and 47<y<67:
        l=4.0+F.LIGHT*.6+(sm(x,y,6,3,4)-.5)*3 if x>=31 or y>61.5 else l
        k=band(x,y); l=l*(1-k)+(1.3+(sm(x,y,6,3,4)-.5)*2)*k
    return r,l
def front_tone(x0):
    f=ft(x0)
    def g(x,y):
        r,l=f(x,y)
        if r=='coat' and y<69 and x<42: k=band(x,y); l=l*(1-k)+(1.4+(sm(x,y,6,3,4)-.5)*2)*k
        return r,l
    return g
F.body_tone=body_tone; F.front_tone=front_tone
S0=F.stand
def make(n):
    F.SIL=sil(NAPE[n],THR[n]); new=S0(head_a()); old=np.load('a1_before.npy'); out=old.copy()
    for y in range(20,71):                      # everything behind the shoulder and below the elbow stays A1's, pixel for pixel
        e=44+int(rnd(y//2,3,9)*4)-(1 if y>62 else 0)
        if y<49: e=48
        out[y,:e]=new[y,:e]
    return out

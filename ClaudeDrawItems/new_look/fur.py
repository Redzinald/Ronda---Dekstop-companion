"""Scratch: Ronda with hair drawn strand by strand, a sturdier build, and heads based on the original drawing. Not in the repo."""
import where
import os, sys, math; GEN=where.GEN; sys.path.insert(0,GEN)
import numpy as np
from PIL import Image
from dog import Layer, compose, spline, capsule, rasterize, ell
import poses3 as P, anim as A
from rig import C, rotsprite
from heads import head as hp
def guard(L,mask,flow,where,seed,n,ln=(3,6),sh=1.0,hi=(7,8,9)):
    g=np.random.default_rng(seed); ys,xs=np.nonzero(mask); used=np.zeros((96,96),bool); made=0
    for _ in range(n*30):
        if made>=n: break
        i=g.integers(len(ys)); y,x=ys[i],xs[i]
        if g.random()>where(x,y): continue
        dx,dy=flow(x,y); m=math.hypot(dx,dy); a=g.normal(0,.16); dx,dy=(dx*math.cos(a)-dy*math.sin(a))/m,(dx*math.sin(a)+dy*math.cos(a))/m
        q=max(abs(dx),abs(dy)); dx,dy=dx/q,dy/q; k=int(g.integers(ln[0],ln[1]+1))
        P_=[(int(round(x+dx*t)),int(round(y+dy*t))) for t in range(k)]
        if any(not(0<=X<96 and 0<=Y<96) or not mask[Y,X] or used[Y,X] for X,Y in P_): continue
        l=float(g.choice(hi)); made+=1
        for t,(X,Y) in enumerate(P_):
            L.rgba[Y,X]=(*px('coat',l-1.8*(1-t/max(1,k-1)),sh),255); used[Y,X]=True
            U,V=(X,Y+1) if abs(dx)>=abs(dy) else (X+1,Y)
            if 0<=U<96 and 0<=V<96 and mask[V,U] and (U,V) not in P_ and not used[V,U]:
                L.rgba[V,U]=(*px('coat',1.2+LIGHT*.9,sh),255); used[V,U]=True
LIGHT=1.0      # how much lighter the coat is than in the first version
RAMP=dict(
 coat=[(7,11,15),(14,19,25),(24,30,38),(37,44,54),(54,63,74),(74,84,96),(98,109,122),(126,138,150),(160,171,181),(196,205,212)],
 rust=[(46,26,18),(76,43,26),(110,64,36),(142,87,49),(172,111,65),(196,138,90),(214,164,120)],
 cream=[(74,54,40),(112,84,62),(146,114,86),(176,143,112),(201,171,139),(220,196,168),(237,224,206)],
 white=[(74,84,96),(110,121,133),(150,161,171),(184,194,202),(212,220,226),(232,237,240)])
def px(r,l,sh=1.0):
    R=RAMP[r]; c=np.array(R[max(0,min(len(R)-1,int(round(l))))],float)*sh
    return c.astype(np.uint8)
def rnd(x,y,s=0):
    h=(int(x)*374761393+int(y)*668265263+s*982451653)&0xffffffff; h=((h^(h>>13))*1274126177)&0xffffffff
    return ((h^(h>>16))&0xffff)/65536
def sm(x,y,s,k=5.,ky=None):
    ky=ky or k; X,Y=x/k,y/ky; i,j=math.floor(X),math.floor(Y); a,b=X-i,Y-j; a=a*a*(3-2*a); b=b*b*(3-2*b)
    return (rnd(i,j,s)*(1-a)+rnd(i+1,j,s)*a)*(1-b)+(rnd(i,j+1,s)*(1-a)+rnd(i+1,j+1,s)*a)*b
def fur(L,mask,flow,tone,seed,dens=.42,ln=(2,5),sh=1.0,contrast=1.0,spill=None):
    """undercoat, then hairs from the back of the part forward, so each lies over the one behind it like shingles"""
    g=np.random.default_rng(seed); ys,xs=np.nonzero(mask)
    for y,x in zip(ys,xs):
        r,l=tone(x,y); L.rgba[y,x]=(*px(r,l-.9,sh),255)
    n=int(len(ys)*dens); pick=g.choice(len(ys),n,replace=False)
    roots=[]
    for i in pick:
        y,x=ys[i],xs[i]; dx,dy=flow(x,y); m=math.hypot(dx,dy); roots.append((x*dx/m*.6+y*dy/m+x*.2,x,y,dx/m,dy/m))
    roots.sort(reverse=True)
    for _,x,y,dx,dy in roots:
        a=g.normal(0,.22); dx,dy=dx*math.cos(a)-dy*math.sin(a),dx*math.sin(a)+dy*math.cos(a)
        r,l=tone(x,y); k=int(g.integers(ln[0],ln[1]+1))
        l+=g.choice([-1.3,-.4,.6,1.5,2.5],p=[.22,.24,.24,.18,.12])*contrast
        for t in range(k):
            X,Y=int(round(x+dx*t)),int(round(y+dy*t))
            if not(0<=X<96 and 0<=Y<96): break
            if not mask[Y,X]:
                if spill is not None and spill[Y,X] and t==k-1: mask[Y,X]=True
                else: break
            L.rgba[Y,X]=(*px(r,l+(.8 if t==k-1 else 0)-(.5 if t==0 else 0),sh),255)
        X,Y=int(round(x+dx*k)),int(round(y+dy*k))            # the shadow under its tip
        if 0<=X<96 and 0<=Y<96 and mask[Y,X] and g.random()<.55:
            r2,l2=tone(X,Y); L.rgba[Y,X]=(*px(r2,l2-1.7*contrast,sh),255)
    L.mask|=mask
    L.fixed&=~mask
# ---------------------------------------------------------------- the build: a deeper chest, thicker neck, rounder rump, lower to the ground
SIL=[(36,40),(38.8,43.2),(42.2,46.2),(46.5,47.6),(52,47.9),(58,47.9),(64,47.9),(69,49),(73.2,52),(76,56.4),(77,61),(75.6,66.4),(72,70),(67,70.6),
     (62.4,67),(57,65.9),(50.5,67.6),(44,70.6),(38,72.4),(32,71.6),(27,68.4),(24.2,62.8),(24,57),(25.8,51.8),(28.6,47.2),(32,43.4)]
def blend(pts,x,y,p=2.4):
    W=0;U=V=0
    for a,b,u,v in pts:
        w=1/((x-a)**2+(y-b)**2+3)**p; W+=w;U+=w*u;V+=w*v
    return U/W,V/W
FLOW=[(36,42,.55,.85),(41,47,.75,.7),(30,50,.3,1),(26,58,.2,1),(27,67,.5,.9),(36,58,.45,.95),(38,68,.7,.75),(48,48,1,.12),(58,48,1,.1),(50,57,1,.62),(50,66,1,.3),
      (60,56,1,.55),(60,65,1,.35),(68,50,1,.45),(74,56,.55,.95),(72,64,.4,1)]
def body_tone(x,y):
    v=3.4+LIGHT+(sm(x,y,3,4.5,2.6)-.5)*3.4
    if y<47+3.2+(sm(x,y,8,5,9)-.5)*3 and x>42: v=1.5+LIGHT*.8+(sm(x,y,5,4,2)-.5)*1.8            # dark along the back
    if x>66 and y<61-(76-x)*.55: v-=1.2                                               # and over the rump
    v+=1.5*math.exp(-((x-37)**2/40+(y-59)**2/60))+1.2*math.exp(-((x-57)**2/60+(y-58)**2/22)) # silver on the shoulder and ribs
    v-=1.3*math.exp(-((x-45.5)**2/9+(y-60)**2/60))                                     # the hollow behind the shoulder
    if y>65: v-=.7
    neck=(x-23)+(y-40)*.35
    if x<42 and y<54 and x>33: v=2.4+LIGHT+(sm(x,y,6,3,4)-.5)*3                             # dark, grizzled neck
    if x<33.6-(y-47)*.2 and y>47:
        if y<51.4+(rnd(x,0,4)-.5)*1.2 and x<33.5: return 'rust',3.2+(sm(x,y,9,2.5,4)-.5)*2.4         # rust throat
        if x<31 and y<61.5+(rnd(x,1,4)-.5)*2: return 'coat',1.3+(sm(x,y,6,3,4)-.5)*2   # black band
        if x<30.5 and 61<y<69: return 'rust',3.3+(sm(x,y,9,2.5,4)-.5)*2                # rust on the point of the chest
    if 46<x<61 and y>67.6-(x-46)*.16+(rnd(x,2,4)-.5)*1.2: return 'cream',1.7          # a little of the pale belly
    return 'coat',v
def front_tone(x0):
    def f(x,y):
        if y<71+(rnd(x,3)-.5)*3: return 'coat',3.6+LIGHT+(sm(x,y,3,3,4)-.5)*3
        e=(x-x0)*-.32
        if y<76.5+(rnd(x,5)-.5)*4: return 'rust',3.6+e+(sm(x,y,9,2.5,4)-.5)*1.6
        if rnd(x,y//2,7)<.1: return 'coat',7
        return 'cream',3.7+e+(sm(x,y,11,2,4)-.5)*1.8
    return f
def hind_tone(x,y):
    if y<72+(x-70)*.5+(rnd(x,3)-.5)*3: return body_tone(x,min(y,64)) if y<66 else ('coat',3.4+LIGHT+(sm(x,y,3,3,4)-.5)*3)
    e=(x-70)*-.18
    if y<77+(rnd(x,9)-.5)*3: return 'rust',3.9+e+(sm(x,y,9,2.5,4)-.5)*1.6
    if rnd(x,y//2,7)<.08: return 'coat',7
    return 'cream',3.9+e+(sm(x,y,11,2.5,4)-.5)*1.8
def paw(L,img,piv,at,sh=1.0):
    """the original paws, in cream"""
    ox,oy=round(at[0]-piv[0]),round(at[1]-piv[1])
    for y,x in zip(*np.nonzero(img[...,3])):
        c=img[y,x,:3]; lum=c@np.array([.3,.59,.11])
        o=(*C['a'][:3],255) if lum<30 else (*px('cream',1.2+lum/45,sh),255)
        L.rgba[oy+y,ox+x]=o; L.mask[oy+y,ox+x]=L.fixed[oy+y,ox+x]=True
down=lambda x,y:(.12,1)
def front(x,yp,sh,pw,pv,seed):
    L=Layer(sep=True,rim=False); m=np.zeros((96,96),bool)
    for poly in(capsule((x+.4,62),5.0,(x,70),4.1),capsule((x,70),4.0,(x-.2,80),2.9),capsule((x+.1,80),3.0,(x-.4,86.5),2.5)): m|=rasterize(poly)
    fur(L,m,down,front_tone(x),seed,dens=.5,ln=(2,4),sh=sh,contrast=.75)
    guard(L,m,lambda x,y:(.45,1),lambda x,y:.9 if y<71 else 0,seed+3,10 if sh==1 else 2,(3,4),sh,hi=(6,7,8))
    paw(L,pw,pv,(x+3.4,yp),sh); return L
def hind(dx,yp,sh,seed):
    L=Layer(sep=True,rim=False); s=lambda p:[(a+dx,b) for a,b in p]
    m=rasterize(spline(s([(66,56),(63,62),(61.4,67.4),(62,71),(65.4,73.8),(69,77),(71.6,80.6),(73,83),(76.8,82.4),(78.6,79.4),(77.2,76),(76,71.6),(76.6,66),(77.2,61),(76,56),(72,53)])))
    m|=rasterize(spline(s([(72.6,79.6),(78.4,78.8),(77.4,83),(76.6,88.6),(72,88.6),(72.4,84)])))
    f=lambda x,y:(.45,1) if y<68 else (.75,.8) if y<78 else (-.05,1)
    fur(L,m,f,(lambda x,y:hind_tone(x-dx,y)),seed,dens=.5,ln=(2,5),sh=sh,contrast=.8)
    guard(L,m,f,lambda x,y:.9 if y<70 else 0,seed+5,9 if sh==1 else 3,(3,5),sh)
    paw(L,P.HPAW,P.HPAW_PIV,(74.4+dx,yp),sh); return L
def tail():
    L=Layer(sep=True,rim=False)
    c=[(74,55.6),(78.8,57),(82.4,60.8),(84.5,65.8),(84.9,71),(83,76.8)]; w=[2.0,2.6,3.0,3.1,2.6,.7]
    a,b=[],[]
    for i,(x,y) in enumerate(c):
        p,q=c[max(0,i-1)],c[min(len(c)-1,i+1)]; dx,dy=q[0]-p[0],q[1]-p[1]; n=math.hypot(dx,dy)
        a.append((x+dy/n*w[i],y-dx/n*w[i])); b.append((x-dy/n*w[i]*1.15,y+dx/n*w[i]*1.15))
    m=rasterize(spline(a+b[::-1])); sp=np.zeros_like(m); sp[66:80,80:90]=True
    def t(x,y):
        d=(y-55)/21.
        if d+(rnd(x,y,3)-.5)*.3>.62: return 'white',3.7+(sm(x,y,4,2,3)-.5)*2.4
        return 'coat',3.4+LIGHT*.8+d*4+(sm(x,y,4,2.5,3)-.5)*3
    fur(L,m,lambda x,y:(1,.75) if y<60 else (.35,1) if y<70 else (-.35,1),t,31,dens=.55,ln=(3,5),spill=sp)
    guard(L,m,lambda x,y:(1,.75) if y<60 else (.35,1),lambda x,y:.8 if y<68 else 0,32,7,(3,4)); return L
# ---------------------------------------------------------------- heads, all from the original drawing
INV={v[:3]:k for k,v in C.items() if v[3]}
def head_a(): return hp('open','closed')
def head_b():
    """the original drawing and colours; blacker mask and ears, a cleaner blaze, clear brow dots, hairs in the cheek"""
    h=hp('open','closed').copy()
    for y,x in zip(*np.nonzero(h[...,3])):
        ch=INV.get(tuple(int(v) for v in h[y,x,:3])); n=rnd(x,y,2)
        if ch is None or ch in 'aD': continue
        if ch in 'defglnor' and x>=13 and y<=33 and not(y<=25 and x<=16):
            h[y,x,:3]={'g':C['d'] if n<.7 else C['f'],'f':C['d'],'e':C['c'],'l':C['f'] if n<.6 else C['g'],'n':C['g'],'o':C['l'],'r':C['l'],'d':C['c']}[ch][:3]
        elif x<=12 and 24<=y<=33 and ch in 'lx': h[y,x,:3]=C['x' if ch=='l' and n<.6 else 'B' if ch=='x' else 'l'][:3]
        elif 32<=y<=42 and x>=16 and ch in 'vwpyqhi':      # hairs lying back along the cheek, warmer toward the neck
            v=int(math.floor(y-.45*x)); k=rnd(int((x+rnd(v,3)*3)//3),v,6); l=4.9-(x-17)*.2+(1.1 if k>.66 else -1.0 if k<.26 else 0)
            h[y,x,:3]=px('rust',l)
    for x,y,l in((14,27,5),(15,27,4.4),(14,28,4.4),(15,28,3.6),(13,28,4)): h[y,x,:3]=px('rust',l)
    return h
def stand(hd,at=(34,39)):
    tl=tail()
    ff=front(33,91,.62,P.FPAW_SM,P.FPAW_SM_PIV,21); fh=hind(-5.6,91,.58,22)
    B=Layer(sep=True,rim=False); m=rasterize(spline(SIL)); up=np.zeros_like(m); up[1:]=m[:-1]; lf=np.zeros_like(m); lf[:,1:]=m[:,:-1]; rt=np.zeros_like(m); rt[:,:-1]=m[:,1:]; m&=up|lf|rt
    top=[int(np.nonzero(m[:,x])[0][0]) for x in range(44,71)]                 # no single-pixel steps along his back
    for k in range(1,len(top)): top[k]=max(top[k],top[k-1])
    for k,x in enumerate(range(44,71)): m[:top[k],x]=False
    sp=None
    fur(B,m,lambda x,y:blend(FLOW,x,y),body_tone,11,dens=.45,ln=(3,5),spill=sp,contrast=.8)
    def where(x,y):
        if x<33 or y>68: return 0
        w=.35+.65*math.exp(-((x-38)**2/60+(y-60)**2/70))+.55*math.exp(-((x-58)**2/110+(y-58)**2/26))
        if y<51: w*=.3
        if x>66: w*=.6
        return w*(.25+1.3*sm(x,y,14,5,4))
    fl=lambda x,y:blend(FLOW,x,y)
    guard(B,m,fl,where,12,36,(3,5),hi=(7.6,8.4,9)); guard(B,m,fl,where,13,34,(2,4),hi=(5,6,7))
    nh=hind(0,92,1,24); nh.merge_poly([(60,52),(80,52),(80,67),(74,68.5),(60,69)])
    nf=front(38.6,92,1,P.FPAW_BIG,P.FPAW_BIG_PIV,23); nf.merge_poly([(28,54),(48,54),(48,71.6),(28,71.6)])
    H=Layer(sep=False,rim=False); H.paste(hd,(28,29),at)
    # neck hair falls over the back of the cheek
    return compose([tl,ff,fh,B,nh,nf,H])

"""The approved new Ronda in the EXISTING clips. Hooks the repo's renderer: his body outline, coat, legs, paws and tail come from the approved standing
picture (d1p.npy), carried into every pose by clothes/dress.py's map from pose to standing dog. Import before any clip module."""
import where
import os, sys, math, json
G0=where.GEN; sys.path[:0]=[where.HERE,G0,G0+'/clothes']
import numpy as np
from scipy.ndimage import distance_transform_edt as edt
NEWBODY=os.environ.get('NEWBODY','1')=='1'
import neck as N, fur as F, heads3b as B                              # drawn with the plain renderer, before it is hooked
from fur import px, rnd, sm, fur, guard, blend, FLOW, spline, rasterize
import dog as D, poses3 as P
_PL=D.Layer; F.LIGHT=1.0; APP=np.load(where.HERE+'/d1p.npy'); INK=(3,4,5)
NEWSIL=N.sil(N.NAPE[1],N.THR[1]); bodym=rasterize(spline(NEWSIL)); flat=(APP[...,:3]==INK).all(-1)
def filled(rgb,ok):
    i=edt(~ok,return_distances=False,return_indices=True); return rgb[i[0],i[1]]
def body_sheet():
    L=_PL(sep=True,rim=False); m=np.ones((96,96),bool); fl=lambda x,y:blend(FLOW,x,y); fur(L,m,fl,N.body_tone,11,dens=.45,ln=(3,5),contrast=.8)
    mm=np.zeros((96,96),bool); mm[40:80,34:80]=True; guard(L,mm,fl,lambda x,y:.5*(.3 if y<51 else 1)*(.3+1.2*sm(x,y,14,5,4)),12,50,(3,5),hi=(7.6,8.4,9))
    s=L.rgba[...,:3].copy(); hd=np.zeros((96,96),bool); h=B.ORG[...,3]>0; hh,hw=h.shape; hd[10:10+min(hh,86),6:6+hw]=h[:86,:90]
    yy,xx=np.mgrid[0:96,0:96]; vis=bodym&~flat&~hd&~((yy>67)&(xx<44))&~((yy>63)&(xx>59))
    s[vis]=APP[vis][:,:3]; return s
def leg_sheet(x0,x1,y0,y1,drop=None):
    ok=np.zeros((96,96),bool); ok[y0:y1,x0:x1]=True; ok&=(APP[...,3]>0)&~flat
    if drop is not None: ok&=~drop
    return filled(APP[...,:3],ok)
BODY=body_sheet(); yy,xx=np.mgrid[0:96,0:96]
FRONT=leg_sheet(34,43,56,92); HIND=leg_sheet(60,80,52,92,drop=(yy>76)&(xx<71)|(yy>70)&(xx<62))
# ---------------------------------------------------------------- the approved little paws, as the pictures the clips paste (same size, same heel)
def pic(x0,y0,w,h,keep):
    a=np.zeros((h,w,4),np.uint8); s=APP[y0:y0+h,x0:x0+w]; m=(s[...,3]>0)&keep[y0:y0+h,x0:x0+w]; a[:s.shape[0],:s.shape[1]][m]=s[m]; return a
near=(xx>=33)&(yy>=85)&~((xx<35)&(yy<88))|(xx==33)&(yy>=89)
import paws as PW
def rows(R,x0,y0,w,h,sh=1.0):
    a=np.zeros((h,w,4),np.uint8)
    for y,(xs,s) in R.items():
        for i,ch in enumerate(s):
            X,Y=xs+i-x0,y-y0
            if ch=='#' and y<92: continue
            if 0<=X<w and 0<=Y<h: a[Y,X]=(*(INK if ch=='#' else APP[y,xs+i,:3]),255)
    return a
D.FPAW_BIG=rows({k:v for k,v in PW.NEAR.items() if k>=85},31,85,13,8); D.FPAW_SM=np.zeros((7,13,4),np.uint8)
FARCOL=rows({k:v for k,v in PW.NEAR.items() if k>=86},31,86,13,7); D.FPAW_SM=FARCOL.copy()
low={k:v for k,v in PW.HNEAR.items()}; H_=rows(low,67,78,13,15)
for y in range(78,86):
    r=[x for x in range(69,81) if APP[y,x,3] and not (x<70 and y>80)]
    for x in r:
        if not flat[y,x]: H_[y-78,x-67]=APP[y,x]
D.HLOW=H_; D.HPAW=H_[9:15].copy(); 
# ---------------------------------------------------------------- the approved tail, redrawn at every angle from one flat picture of it
def R(v,a): a=math.radians(a); return v[0]*math.cos(a)-v[1]*math.sin(a),v[0]*math.sin(a)+v[1]*math.cos(a)
TC=[(74,55.6),(78.8,57),(82.4,60.8),(84.5,65.8),(84.9,71),(83,76.8)]; TW=[2.0,2.6,3.0,3.1,2.6,.7]
def outline(c,w):
    a,b=[],[]
    for i,(x,y) in enumerate(c):
        p,q=c[max(0,i-1)],c[min(len(c)-1,i+1)]; dx,dy=q[0]-p[0],q[1]-p[1]; n=math.hypot(dx,dy); a.append((x+dy/n*w[i],y-dx/n*w[i])); b.append((x-dy/n*w[i]*1.15,y+dx/n*w[i]*1.15))
    return a+b[::-1]
TOUT=[(lambda q:(q[0],-q[1]))(R((x-75,y-54),24)) for x,y in outline(TC,TW)]            # in the tail's own frame: root at 0,0, tip up
tm=(APP[...,3]>0)&~flat&(xx>=77)&rasterize(outline(TC,[w+.6 for w in TW])); TAILS=filled(APP[...,:3],tm)
import dress as DR
_DL=DR.Layer
class Poly(list): pass
_cap=D.capsule
def capsule(p1,r1,p2,r2): q=Poly(_cap(p1,r1,p2,r2)); q.ends=(p1,p2); return q
D.capsule=capsule
REST={1:((38.5,67),(38.5,80)),2:((38.6,80),(38.8,87)),3:((38.8,60),(38.5,67))}
TH9=[(64,70),(68,65),(76,61),(77,68),(76.4,78.5),(76,81.5),(70.8,81.5),(70.4,77.5),(65,73)]; TH8=[(63.4,60),(61.6,68),(64.4,70),(70.6,79),(77.4,79.4),(72,73),(77,61),(72,53)]
SH6=[(65,72),(70.4,77.5),(70.8,81.5),(76,81.5),(76.6,76.5),(70,70)]; SH4=[(65,71),(70.6,79),(77.4,79.4),(70.4,72.6)]
def normals(q):
    q=np.array(q,float); t=np.roll(q,-1,0)-np.roll(q,1,0); t/=np.maximum(np.hypot(*t.T),1e-6)[:,None]; n=np.stack([t[:,1],-t[:,0]],1)
    a=.5*np.sum(q[:,0]*np.roll(q[:,1],-1)-np.roll(q[:,0],-1)*q[:,1]); return n if a>0 else -n           # pointing out of him
_dl={}
def deltas(n,rest):
    if n not in _dl:
        o=np.array(spline(rest)); nn=normals(o); T=np.array(spline(NEWSIL,k=12)); d=[]
        for p,v in zip(o,nn):
            best=0; a=T-p; along=a@v; off=np.abs(a@np.array([-v[1],v[0]])); c=np.nonzero((off<1.2)&(np.abs(along)<5))[0]; d.append(along[c[np.argmin(np.abs(along[c]))]] if len(c) else np.nan)
        d=np.array(d); ok=np.isfinite(d); x=np.arange(len(d)); d=np.interp(x,x[ok],d[ok]); k=np.array([1,2,3,4,3,2,1])/16.; d=np.convolve(np.r_[d[-3:],d,d[:3]],k,'valid'); _dl[n]=np.clip(d,-3,3.5)
    return _dl[n]
def grown(poly,d,rest=None):
    q=np.array([tuple(v) for v in poly]); n=normals(q); d=d[:len(q)].copy()
    if rest is not None and DR.CLIP[0] in('fall_start','regrab','pick_up') and np.ptp(q[:,1])>np.ptp(q[:,0])*1.02:      # picked up or dropped: his chest doesn't push up in front of his chin
        r=np.array(spline(rest))[:len(q)]; k=np.clip((33-r[:,0])/4,0,1)*np.clip((r[:,1]-44)/3,0,1)*np.clip((66-r[:,1])/5,0,1); d=d*(1-k)-1.6*k
    return [tuple(v) for v in q+n*d[:,None]]
BUSY=[False]
def restof(n):
    if BUSY[0]: return None
    BUSY[0]=True
    try: return DR.rest_points(n)
    except ValueError: return None
    finally: BUSY[0]=False
class Layer(_DL):
    def __init__(s,*a,**k): super().__init__(*a,**k); s.LU=np.full((96,96),np.nan); s.LV=np.full((96,96),np.nan); s.bm=None; s.istail=False; s.FR=np.zeros((96,96),bool)
    def _which(s,img): return 'FPAW_BIG' if img is getattr(D,'FPAW_LOW',0) else super()._which(img)
    def shape(s,poly,tex,salt=0,at=(0,0)):
        if NEWBODY and tex=='coat' and salt==7:
            pts=[tuple(p) for p in poly[::8]]
            rest=restof(len(pts))
            if rest is not None:
                super().shape(poly,tex,salt,at); m=D.rasterize(poly if len(pts)==26 else grown(poly,deltas(len(pts),rest),rest)); low=np.nonzero(D.rasterize(poly).any(1))[0]
                if len(low): m[max(92,low.max()+1):]=False
                s.mask[:]=False; s.rgba[:]=0; s.kind[:]=0; _PL.fill(s,m,tex,salt,at); s.kind[m]=DR.K_BODY; s.bm=m; return
        if s.bm is not None and salt in(8,9,10,11):
            m=D.rasterize(poly)&s.bm; _PL.fill(s,m,tex,salt,at); s.kind[m]=DR.K_BODY; return
        super().shape(poly,tex,salt,at)
        if salt in(1,2,3,4,5) and s.pts is None:
            m=D.rasterize(poly); Y,X=np.nonzero(m); p=np.stack([X+.0,Y+.0],1)
            if salt<=3 and hasattr(poly,'ends'):
                a,b=map(np.array,poly.ends); d=b-a; n=np.hypot(*d) or 1; d=d/n; ra,rb=map(np.array,REST[salt]); rd=rb-ra; rn=np.hypot(*rd); rd=rd/rn
                t=((p-a)@d)/n; w=(p-a)@np.array([d[1],-d[0]]); q=ra+np.outer(t*rn,rd)+np.outer(w,[rd[1],-rd[0]]); s.FR[m]=True
            else:
                c=[tuple(v) for v in poly[::8]]; r=({9:TH9,8:TH8} if salt==4 else {6:SH6,4:SH4}).get(len(c)); s.FR[m]=False
                if r is None: return
                q=DR.TPS(c,r,lam=2.0)(p)
            s.LU[m]=q[:,0]; s.LV[m]=q[:,1]
D.Layer=DR.Layer=Layer
_dc=D.compose
AIR=('dragged','pick_up','regrab','fall_','window_jump_')
def compose(layers):
    """nothing of him goes below the floor: his new paws and tail are a pixel fuller than the old ones"""
    im=_dc(layers)
    if DR.CLIP[0].startswith(AIR): return im
    if DR.GRAV>0: over=im[93:,:,3]>0; row,cut=92,slice(93,None)
    else: over=im[:43,:,3]>0; row,cut=43,slice(0,43)
    if over.any(): im=im.copy(); c=over.any(0)&(im[row,:,3]>0); im[cut]=0; im[row,c,:3]=INK
    return im
D.compose=DR.compose=compose
import heads as _HM
HEAD=B.detail(1,1,True); OLD=B.ORG; _hp=_HM.head; _hc={}
def newhead(eyes='open',mouth='tongue'):
    if (eyes,mouth) not in _hc:
        c=_hp('open','closed'); t=_hp(eyes,mouth); o=HEAD.copy(); d=(c!=t).any(-1); o[d]=t[d]; _hc[eyes,mouth]=o
    return _hc[eyes,mouth].copy()
_HM.head=D.head_px=newhead
for _n,_m in list(sys.modules.items()):                              # loaded before the hook: they still hold the plain renderer
    if getattr(_m,'__file__',None) and os.path.dirname(_m.__file__)==G0 and _n not in('dog','rig','parts','heads','dress'): del sys.modules[_n]
import poses3 as P
def tail_layer(base,ang,hang=True,shade=1.0):
    L=Layer(sep=True,rim=False); L.istail=True; base=base if hang else (base[0]+1.5,base[1]+2.2); f=(lambda q:(q[0],-q[1])) if hang else (lambda q:q)
    pt=[R(f(q),ang) for q in TOUT]; mu,mv=max(v[0] for v in pt),max(v[1] for v in pt)
    base=(base[0]-min(3.,max(0.,base[0]+mu-94.4)),base[1]-min(3.,max(0.,base[1]+mv-92.2)))            # it stays in the frame and above the floor: first moved a little,
    g=max(.5,min(1.0,(94.4-base[0])/max(1,mu),(92.2-base[1])/max(1,mv))); m=D.rasterize(spline([(base[0]+v[0]*g,base[1]+v[1]*g) for v in pt])); m[92:]=False      # then shortened
    for y,x in zip(*np.nonzero(m)):
        q=R(((x-base[0])/g,(y-base[1])/g),-ang); q=f(q); v=R((q[0],-q[1]),-24); X,Y=int(round(75+v[0])),int(round(54+v[1]))
        L.rgba[y,x]=(*TAILS[min(95,max(0,Y)),min(95,max(0,X))],255)
    L.mask|=m; L.kind[m]=DR.K_OTHER; return L
P.tail_layer=tail_layer
LEFT=None; OLDPAL=np.array([v[0]*65536+v[1]*256+v[2] for v in (tuple(int(q) for q in w) for w in __import__('rig').PAL)])
class Coat:
    key='coat'
    def paint(s,c):
        s.coat(c); o=c.out                                            # the odd pixel the maps miss: the same place in the new colours
        dog_=np.array([getattr(L,'side',False) or getattr(L,'pts',None) is not None for L in c.layers]+[False])[c.own]&~c.ring
        code=c.plain[...,0].astype(int)*65536+c.plain[...,1].astype(int)*256+c.plain[...,2]
        for y,x in zip(*np.nonzero(dog_&(o[...,:3]==c.plain[...,:3]).all(-1)&(c.plain[...,:3].sum(-1)>20)&np.isin(code,OLDPAL))):
            r_,g_,b_=(int(v) for v in c.plain[y,x,:3]); l=r_*.3+g_*.59+b_*.11; far=c.own[y,x]<c.b
            o[y,x,:3]=px('cream' if r_-b_>18 or l>120 else 'coat',(1.2+l/45 if r_-b_>18 or l>120 else 1+l/24)+(1.2 if far else 0),.62 if far else 1.0)
        if LEFT is not None:                                          # check: fur still in the old colours
            own=np.array([getattr(L,'side',False) or getattr(L,'pts',None) is not None or c.spin and i==c.b for i,L in enumerate(c.layers)]+[False])[c.own]
            same=own&~c.ring&(c.out[...,:3]==c.plain[...,:3]).all(-1)&(c.plain[...,:3].sum(-1)>20)&np.isin(c.plain[...,0].astype(int)*65536+c.plain[...,1].astype(int)*256+c.plain[...,2],OLDPAL); LEFT.append(int(same.sum()))
    def coat(s,c):
        if c.spin: spin_paint(c)
        o=c.out; lum=c.plain[...,0]*.3+c.plain[...,1]*.59+c.plain[...,2]*.11; H=c.head
        for y,x in zip(*np.nonzero((c.plain[...,3]>0)&~c.ring)):
            k=c.kind[y,x]; i=c.own[y,x]
            if i<0: continue
            L=c.layers[i]; sh=1.0 if i>=c.b else .62
            if (H is not None and i==H.i) or L.istail: continue
            if c.spin and i==c.b: continue
            u,v=c.U[y,x],c.V[y,x]
            if k in(DR.K_UP,DR.K_THIGH,DR.K_LOW) and np.isfinite(L.LU[y,x]):
                S=FRONT if L.FR[y,x] else HIND; o[y,x,:3]=(S[int(np.clip(round(L.LV[y,x]),0,95)),int(np.clip(round(L.LU[y,x]),0,95))]*sh).astype(np.uint8)
            elif k in(DR.K_PAW,DR.K_HIND):
                if L.elbow is not None: continue                      # the paw held up at you: its own drawing, pads and all
                for p in L.pastes:
                    im=dict(FPAW_BIG=D.FPAW_BIG,FPAW_SM=D.FPAW_SM,HLOW=D.HLOW,HPAW=D.HPAW,HMETA=P.HMETA)[p['name']]; X,Y=DR.paw_local(p); X,Y=int(math.floor(X[y,x])),int(math.floor(Y[y,x]))
                    if 0<=X<im.shape[1] and 0<=Y<im.shape[0] and im[Y,X,3]: 
                        q=im[Y,X,:3]; o[y,x,:3]=q if q.sum()<20 else (q*sh).astype(np.uint8)
            elif np.isfinite(u) and (k==DR.K_BODY or k==DR.K_OTHER): o[y,x,:3]=BODY[int(np.clip(round(v-.5),0,95)),int(np.clip(round(u-.5),0,95))]
import allclips
if os.environ.get('NOSNACK'):                                         # the bone and bowl clips: snack.py reuses their colour letters (clothes/README.md)
    _t=open(allclips.__file__).read().replace(', snack, paw_shake, high_five',', paw_shake').replace('G.update(high_five.CLIPS)','pass').replace('G.update(snack.CLIPS)','pass'); exec(compile(_t,allclips.__file__,'exec'),allclips.__dict__)
GR=allclips.clip_groups()
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'views.py')).read())
DR.hook_modules()
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'spin.py')).read())
import sleep as S
GR.update(sleep_loop=S.sleep_loop,rest_loop=S.rest_loop,lie_down=S.lie_down)
J=where.BASE
def clip(name):
    DR.HANDS.clear(); DR.HAND_I=0; DR.ITEM=None
    if name.startswith(('pet_','pat_','belly_')): GR[name]()
    DR.ITEM=Coat(); DR.CALL=0; DR.EXTRA.clear(); DR.LIFT=[]; DR.CLIP=(name,12,8)
    try: return np.stack(GR[name]())
    finally: DR.ITEM=None
def dressed(name,keys):
    """the same clip with clothes painted by the repo's own items, on the new dog"""
    import items as I, items2, items3, items4
    its=[I.BYKEY[k] for k in keys]
    class All(Coat):
        def paint(s,c):
            super().paint(c)
            for it in its:
                if hasattr(it,'log'): it.log=None
                it.paint(c)
    DR.HANDS.clear(); DR.HAND_I=0; DR.ITEM=None
    if name.startswith(('pet_','pat_','belly_')): GR[name]()
    DR.ITEM=All(); DR.CALL=0; DR.EXTRA.clear(); DR.LIFT=[]; DR.CLIP=(name,12,8); DR.SWING={}
    try: a=GR[name]()
    finally: DR.ITEM=None
    out=[]
    for i,f in enumerate(a):
        q=np.zeros((128,128,4),np.uint8)
        if i<len(DR.EXTRA) and DR.EXTRA[i][0] is not None: q[:]=DR.EXTRA[i][0]
        m=f[...,3]>0; q[16:112,16:112][m]=f[m]; out.append(q)
    return np.stack(out)

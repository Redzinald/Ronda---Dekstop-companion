"""grown Ronda's failed tricks, posed joint by joint with his own rigs. 16 fps keys, tween.py doubles them to 32."""
import math, numpy as np
import newdog as W, tween as TW, allw
import dog as D, anim as A, poses3 as P, fall as F, pet2 as Q, sleep as S, snack as SN, high_five as HF, tricks as TR, happy as HP, packet as PK, flip as FL, run as R, base as BS
from dog import rot
C=lambda n:getattr(D,n)
# ---------------------------------------------------------------- keys
EASE=dict(io=lambda t:t*t*(3-2*t),lin=lambda t:t,**{'in':lambda t:t*t,'out':lambda t:1-(1-t)**2})
def mix(a,b,t):
    if isinstance(a,(tuple,list)) and isinstance(b,(tuple,list)) and len(a)==len(b): return tuple(mix(x,y,t) for x,y in zip(a,b))
    if isinstance(a,(int,float)) and isinstance(b,(int,float)) and not isinstance(a,bool): return a+(b-a)*t
    return b if t>=.5 else a
def play(fn,first,*keys):
    """keys: (frames to get there, what changes[, ease])"""
    cur=dict(first); out=[fn(**cur)]
    for k in keys:
        n,ch=k[0],k[1]; e=EASE[k[2] if len(k)>2 else 'io']; nx=dict(cur,**ch)
        for i in range(1,n+1): out.append(fn(**{q:mix(cur.get(q,nx[q]),nx[q],e(i/n)) for q in nx}))
        cur=nx
    return out
def add_wave(fn,**waves):
    """adds a wave per frame to a number argument: name=(size, frames a cycle, phase)"""
    st=[0]
    def g(**k):
        i=st[0]; st[0]+=1
        for n,(a,c,p) in waves.items(): k[n]=k.get(n,0)+a*math.sin(2*math.pi*(i/c+p))
        return fn(**k)
    return g
# ---------------------------------------------------------------- sitting, with a spine that leans and four free legs
class Lean:
    def __init__(s,l,dx=0,dy=0): s.l,s.dx,s.dy=l,dx,dy
    def T(s,p,seg=None):
        x,y=rot(p,(63,90),s.l*min(1.,max(0.,(74-p[0])/20))); return x+s.dx,y+s.dy
def scratch_leg(L,hip,ta,ga,ma,pa):
    """his near hind leg lifted past his elbow: hip, thigh, shin, foot angles (0 = straight down, minus = forward)"""
    v=R.vdir; st=R.add(hip,v(ta),12.5); hk=R.add(st,v(ga),12.5); en=R.add(hk,v(ma),R.META)
    g=(hk[0]-st[0],hk[1]-st[1]); n=math.hypot(*g); gn=(g[1]/n,-g[0]/n); r=lambda q:R.add(hip,rot(q,(0,0),-(ta+20)*.8))
    th=[r((-6.5,1)),R.add(st,gn,3.2),st,R.add(R.add(hk,gn,2.3),g,-2/n),R.add(hk,gn,-2.6),R.add(R.add(st,gn,-3.6),g,.45),r((6.5,3)),r((1.5,-5))]
    L.shape(D.spline(th),'coat',4)
    L.shape(D.spline([R.add(st,gn,1),R.add(R.add(hk,gn,2.3),g,-2/n),R.add(hk,gn,-2.6),R.add(R.add(st,gn,-3),g,.55)]),'tan',5)
    L.paste(P.HMETA,P.HLOW_TOP,(hk[0],hk[1]-.5),-ma); a=-ma+pa
    L.paste(D.HPAW,P.HPAW_PIV,R.add(en,rot((P.HPAW_PIV[0]-R.H_ENTRY[0],P.HPAW_PIV[1]-R.H_ENTRY[1]),(0,0),a)),a)
def sit(lean=0.,dx=0.,dy=0.,a=0.,head=(0.,0.),eyes='open',mouth='closed',ear=0.,far_ear=0.,tail=(0.,0.),wrap=None,breath=0.,
        nf=((42,92),0,0),ff=((34.5,91),0,0),arm=None,fold=None,front=False,leg=None):
    """nf/ff: (heel, paw angle, bend) on the floor; arm/fold: high_five's and tricks' raised paw; leg: the scratching hind leg"""
    ps=Lean(lean,dx,dy); nx,ny=SN.neck(a); nx,ny=nx+head[0],ny+head[1]; T=ps.T
    farl=D.Layer(sep=True,side=True); F.front_leg(farl,ps,(33,67),*ff,dark=True,paw='small')
    B=D.Layer(sep=True); B.shape(D.spline([T(p) for p in SN.sit_sil(a,nx*.8 if nx>0 else nx,ny,breath)]),'coat',7)
    B.shape(D.spline([T(p) for p in [(46,51.5),(51,55),(57,61),(62.5,67.5),(67.5,74.5),(71.5,81.5),(72,86),(68,82),(63,75),(57.5,68),(51.5,61.5),(46.5,56)]]),'saddle',8)
    hn=D.Layer(sep=True); c=T((61.5,81.5)); hn.shape(D.ell(c[0],c[1],11.6,9.8),'coat',13); hn.merge_poly([(65,68),(76,72),(76,93),(63,93)])
    tl=P.tail_layer((71+dx,90),wrap,hang=False) if wrap is not None else SN.tail_layer(*tail)
    hind=D.Layer(sep=True,side=True)
    if leg is None: hind.paste(D.HPAW,P.HPAW_PIV,(55+dx,92))
    else: hind.paste(D.HPAW,P.HPAW_PIV,(53+dx,91),shade=.72)
    near=D.Layer(sep=True,side=True)
    if arm: HF.raised(near,*[T(q) if i<2 else q for i,q in enumerate(arm)])
    elif fold: TR.raised_leg(near,T(fold[0]),T(fold[1]),T(fold[2]),fold[3]+lean)
    else: F.front_leg(near,ps,(38.5,68),*nf,paw='big')
    near.merge_poly([T(p) for p in [(31,50),(48,52),(48,70.2),(35,70.2)]])
    at=T((36+nx,38+ny)); hd=A.head_layer(SN.head_img(eyes,mouth,ear-4-max(0.,a)*.38 if wrap is None else ear,far_ear),at,a+lean)
    if leg is not None:
        sl=D.Layer(sep=True,side=True); scratch_leg(sl,T((62,78)),*leg); return D.compose([tl,farl,B,hn,hind,near,hd,sl])
    return D.compose([tl,farl,B,hn,hind]+([hd,near] if front else [near,hd]))
STEP=lambda i,**k:Q.step(Q.UP[i],**k)
def end_shake():
    return [A.idle_frame() if s is None else F.frame(**s) for s in F.land_frames()[4:]]
# ================================================================ 1 give paw: an itch gets in the way
def give_paw():
    o=[STEP(2,ear=0),STEP(1,ear=2),STEP(0,ear=4)]; w=lambda **k:sit(**k)
    half=TR.RAISE[1]; low=TR.RAISE[0]
    o+=play(w,dict(wrap=-92,head=(0,1)),(3,dict(head=(0,-1),a=6,eyes='up',wrap=-88)))
    o+=[sit(wrap=-86,head=(0,-1),a=6,eyes='up',fold=low)]
    o+=play(w,dict(wrap=-84,head=(0,-1),a=6,fold=half,ear=2),(4,dict(a=8,fold=mix(half,TR.RAISE[2],.35),wrap=-87)),(3,dict(a=2,ear=16,fold=half),'out'),(3,dict(a=-3,ear=24,head=(1,1),fold=low,eyes='half')))
    # sets it down, his weight goes back, the hind leg comes up
    base=dict(wrap=-90,head=(1,1),a=-4,ear=26,eyes='half'); up=(-60,60,-30,-10)
    o+=play(w,base,(2,dict(lean=3,head=(2,2))))
    L=dict(wrap=-90,ff=((32.5,91),0,0),nf=((40,92),0,0),eyes='closed')
    o+=play(w,dict(L,lean=3,head=(2.5,3),a=-6,ear=30,leg=(-88,100,-60,-25)),(3,dict(lean=6,head=(6,9),a=-14,ear=36,leg=(-128,165,-118,-20))))
    for i in range(24):                                              # scratches, about five times a second, slowing at the end
        c=i%3; s=[0,1,.45][c]; sl=1 if i<18 else .7
        o.append(sit(**dict(L,lean=6-.8*s,head=(6-.6*s,9+.9*s),a=-14-2.5*s,ear=36+9*s,mouth='tongue' if 7<i<20 else 'closed',leg=(-128-5*s*sl,165+24*s*sl,-118+26*s*sl,-20-10*s))))
    o+=play(w,dict(L,lean=4,head=(4,5),a=-8,ear=26,leg=(-90,105,-62,-22),eyes='half'),(1,dict(lean=2,head=(2,2),a=-3,leg=(-60,70,-25,-10))))
    # and looks at you: what was it you wanted?
    o+=play(w,dict(wrap=-90,head=(1,0),a=2,ear=8,nf=((41,92),0,0)),(3,dict(a=10,head=(0,-1),ear=0,wrap=-86)),(6,dict(a=11,wrap=-91)),(3,dict(a=3,head=(0,1),wrap=-88)))
    return o+[STEP(0,ear=4),STEP(1,ear=4),STEP(2,ear=4),A.idle_frame()]
def dict_h(**k): return HDict(dict(dict(eyes='open',mouth='closed',ear=0.,tilt=0.,dx=0.,dy=0.),**k))
class HDict(dict): pass
_mix=mix
def mix(a,b,t):
    if isinstance(a,dict) and isinstance(b,dict): return HDict({k:_mix2(a.get(k,b[k]),b[k],t) for k in b})
    if isinstance(a,(tuple,list)) and isinstance(b,(tuple,list)) and len(a)==len(b): return tuple(mix(x,y,t) for x,y in zip(a,b))
    return _mix(a,b,t)
_mix2=_mix
# ================================================================ 3 roll over: can't get over
LOWS={}
def back(pitch=0.,nf=((32,81),80),ff=((27,80),80),nh=((70,83),60),fh=((66,81),65),head=(-2.,20.),tilt=-10.,eyes='open',mouth='closed',ear=30.,tail=78.,legs=True,sq=1.):
    def go(dy):
        g=lambda q:(q[0],q[1]+dy+1)
        return Q.upside(S.rig(pitch=pitch,dy=dy,nf=(g(nf[0]),nf[1],2),ff=(g(ff[0]),ff[1],2),nh=(g(nh[0]),nh[1]),fh=(g(fh[0]),fh[1]),head=dict(eyes=eyes,mouth=mouth,ear=ear,tilt=tilt,dx=head[0],dy=head[1]),tail=('up',tail),u=1.,legs=legs,belly=True))
    k=(round(pitch,2),tuple(round(v,1) for v in head),round(tilt,1),round(ear),round(tail),legs)
    if k not in LOWS:
        rec,TW.REC[0]=TW.REC[0],False; c=(W.DR.CALL,len(W.DR.LIFT) if hasattr(W.DR.LIFT,'__len__') else None)
        im=go(-1.); LOWS[k]=int(np.nonzero(im[...,3].any(1))[0].max())-92; TW.REC[0]=rec
    im=go(-1.+LOWS[k])
    return Q.squash(im,sq) if sq<.995 else im
def roll_over():
    o=[Q.fold(i) for i in range(5)]+[S.rest_pose(ear=6),S.rest_pose(ear=12),S.rest_pose(ear=18),S.rest_pose(ear=22,hdy=7,tilt=2)]
    o+=[Q.on_side(26),back(legs=False,sq=.62,tail=74),back(sq=.82,nf=((36,80),92),ff=((25,79),70),nh=((74,82),72),fh=((62,80),52),tail=74)]
    # on his back; throws his legs to get over, comes back, once more and harder
    b=lambda **k:back(**k); mid=dict(nf=((32,80),82),ff=((27,79),76),nh=((70,83),60),fh=((66,81),64),pitch=0.,tail=78.,head=(-2.,20.))
    far=dict(pitch=5.,nf=((25,77),58),ff=((20,78),56),nh=((62,86),38),fh=((58,84),42),tail=64.,head=(-3.,19.),tilt=-17.,ear=12.,eyes='closed')
    nr=dict(pitch=-4.,nf=((38,80),104),ff=((34,79),98),nh=((77,81),82),fh=((73,79),86),tail=90.,head=(-1.,21.),tilt=-3.,ear=42.,eyes='open')
    o+=play(b,dict(mid,tilt=-10.),(2,nr),(3,far,'out'),(2,dict(sq=.93),'out'),(3,dict(nr,sq=1.)),(3,dict(far,pitch=8.),'out'),(2,dict(sq=.86,nh=((59,87),30),fh=((55,85),34),pitch=9.),'out'),(1,dict()),(4,dict(nr,sq=1.,pitch=-5.),'in'),(2,dict(mid,eyes='open',tilt=-9.)))
    # legs pedal in the air
    for i in range(14):
        t=i/8*2*math.pi*1.25; q=1-.35*(i/14)
        o.append(back(pitch=2.2*math.sin(t)*q,nf=((32+4*q*math.sin(t),80-2*q*math.cos(t)),82+16*q*math.sin(t)),ff=((27-4*q*math.sin(t),79+2*q*math.cos(t)),76-16*q*math.sin(t)),nh=((70-5*q*math.cos(t),83+2*q*math.sin(t)),60-15*q*math.cos(t)),fh=((66+5*q*math.cos(t),81-2*q*math.sin(t)),64+15*q*math.cos(t)),tilt=-10+4*math.sin(t+1),eyes='open' if i<10 else 'half',mouth='tongue' if i>5 else 'closed',tail=78+7*math.sin(t*.8)))
    # gives up: everything goes limp
    limp=dict(pitch=0.,nf=((35,84),96),ff=((30,83),92),nh=((74,86),84),fh=((61,85),40),tilt=-6.,ear=40.,eyes='half',mouth='tongue',tail=74.,head=(-2.,21.))
    o+=play(b,dict(mid,tilt=-9.,eyes='half',mouth='tongue'),(3,limp,'in'),(9,dict(tail=77.)))
    o+=[back(sq=.82,**{k:v for k,v in dict(limp,mouth='closed').items()}),back(legs=False,sq=.62,tail=74,eyes='half'),Q.on_side(20)]
    o+=play(S.lie,dict(hdy=7,tilt=2,ear=14,tail=S.TAIL),(3,dict(hdy=13,tilt=-7,ear=-6,hdx=-1,eyes='half')),(3,dict(breath=1.)),(4,dict(breath=0.)),(2,dict()),(3,dict(hdy=8,tilt=-2,ear=8,hdx=0,eyes='open')))
    return o+S.get_up_frames()+end_shake()
# ================================================================ 5 backflip: no grip on the wall
def wleg(front,p):
    """angles given in the world (0 = down, minus = toward the wall), whatever way up he is"""
    return p
def wdraw(win,cx,h,pitch,flex=0.,nf=None,ff=None,nh=None,fh=None,ground=False,**k):
    def leg(s,front):
        if s[0]!='a': return s
        return ('b',s[1],s[2]+pitch-flex,s[3],s[4]) if front else ('b',s[1]+pitch+flex,s[2]+pitch+flex,s[3]+pitch+flex,s[4])
    win=(int(round(win[0])),int(round(win[1]))); f=lambda hh:FL.draw(cx,hh,pitch,flex,leg(nf,1),leg(ff,1),leg(nh,0),leg(fh,0),win=win,**k)
    if ground:                                                       # his back rolls down onto the floor
        q=(round(cx,2),round(pitch,2),round(flex,2),str(nh),str(fh),str(k),win)
        if q not in LOWS:
            rec,TW.REC[0]=TW.REC[0],False; im=f(h+30)[0]; LOWS[q]=(win[1]-1)-int(np.nonzero(im[...,3].any(1))[0].max()); TW.REC[0]=rec
        h=h+30-LOWS[q]
    return f(h)
Wl=lambda x,h,a=0,**k:('w',x,h,a,dict(k))
def mirror(im): o=im[:,::-1].copy(); TW.DER[id(o)]=(o,im,('mirror',)); return o
def backflip_frames():
    o=[(R.frame(R.F[k]),56+14*(5-k),93) for k in range(5)]+[FL.draw(**p,win=w) for p,w in zip(FL.POSES[:5],FL.WINDOWS[:5])]
    hz=dict(m=100)
    A0=dict(win=(-13,124),cx=36,h=75,pitch=68,flex=4,nf=Wl(1,73,90),ff=Wl(1,78,90),nh=('a',-120,-50,-95,-10),fh=('a',-100,-60,-90,-10),head=(3,0),tilt=-14,ear=-8,tail=-52,eyes='open',mouth='closed')
    # hangs on for a moment, hind feet running on the spot, then slides
    n=21; T0=9
    def H(i): return 76-(.35*i if i<T0 else .35*T0+(i-T0)**1.55*.86)
    def hind(i,ph):
        c=(i/4+ph)%1; up=c<.5; t=c/.5 if up else (c-.5)/.5; e=t*t*(3-2*t)
        return Wl((5*math.sin(t*math.pi) if up else 0)+1,(H(i)-28)+(16*e if up else 16-16*e),90,m=100)
    def slide(i):
        h=H(i); q=min(1,i/6); late=max(0.,(i-T0)/(n-1-T0)); s=1.6*math.sin(i*2.1)*(1-late*.5)
        nfh=h-2+15*min(1,late*1.5)+s; ffh=h+3+15*min(1,late*1.5)-s; lp=lambda a,b,t:a+(b-a)*t
        nh,fh=hind(i,0),hind(i,.5)
        if late>.45:                                                # his feet come down in front of him
            t=(late-.45)/.55; nh=('a',lp(-88,-104,t),lp(-20,18,t),lp(-60,-72,t),lp(-10,0,t)); fh=('a',lp(-98,-114,t),lp(-24,14,t),lp(-64,-76,t),lp(-10,0,t))
        return wdraw((lp(-14,-13,q),max(76,h+49)),lp(36,31,q),h,lp(68,80,q)+1.5*math.sin(i*1.57)*(1-late),lp(4,3,q),Wl(1,nfh,90),Wl(1,ffh,90),nh,fh,head=(3,0),tilt=-14-18*q+3*math.sin(i*1.57)*(1-late),ear=-8+(10*math.sin(i*1.57) if late==0 else 26*late),tail=(-52+14*math.sin(i*1.2))*(1-max(0,late-.5)*2)-9*max(0,late-.5)*2,eyes='open' if late<.8 else 'half',mouth='closed')
    o+=[slide(i) for i in range(n)]
    h1=H(n-1); f=lambda **k:wdraw(**k)
    hs=dict(nh=('a',-104,18,-72,0),fh=('a',-114,14,-76,0))
    sitk=dict(win=(-13,76),cx=31.,h=h1,pitch=80.,flex=3.,nf=Wl(1,h1+13,90),ff=Wl(1,h1+18,90),head=(3.,0.),tilt=-32.,ear=18.,tail=-9.,eyes='closed',mouth='closed',**hs)
    st=dict(sitk,h=31.5,flex=9.,pitch=77.,nf=Wl(1,43,90),ff=Wl(1,48,90),ear=30.,tilt=-42.)
    o+=play(f,st,(2,dict(h=34.,flex=3.,pitch=80.,ear=-6.,tilt=-32.),'out'),(1,dict(h=33.,flex=4.)),(3,dict(eyes='open',ear=4.)),(5,dict(tilt=-30.,ear=8.,nf=Wl(1,42,90),ff=Wl(1,47,90))),(4,dict(tilt=-44.,ear=14.,pitch=82.,nf=Wl(1,40,90),ff=Wl(1,45,90))))
    # and slowly tips over backwards
    B=26.; cxs=lambda p:B-(24*math.cos(math.radians(p))-8*math.sin(math.radians(p)))
    def tip(p,t,win,lg,**k):
        fl=lambda a,b:a+(b-a)*lg
        return wdraw(win,cxs(p),0,p,2.,('a',(-2,-2),fl(-112,-172),fl(-34,68),-15),('a',(-2,-2),fl(-124,-184),fl(-30,64),-15),('a',fl(-104,-166),fl(18,-196),fl(-72,-168),fl(0,-20)),('a',fl(-114,-184),fl(14,-206),fl(-76,-176),fl(0,-20)),ground=True,tilt=t,head=(3-6*min(1,lg),17*min(1,lg)),tail=78-p-2,**k)
    m=11
    for i in range(1,m+1):
        q=i/m; e=q**2.1; p=82+98*e
        o.append(tip(p,-44+34*e,(-13+15*e,76+17*min(1,q*1.2)),min(1,e*1.15),ear=14-34*e,eyes='open',mouth='closed'))
    for p,lg,ey in ((188,1.12,'closed'),(184,1.06,'closed'),(177,.96,'closed'),(180,1.0,'half'),(181.5,1.02,'half'),(180,1.0,'half'))+((180,1.0,'open'),)*2+((180,1.0,'closed'),(180,1.0,'open'),(180,.985,'open'),(180,.96,'open'),(180,.985,'open'),(180,1.0,'open')):
        o.append(tip(p,-10,(2,93),lg,ear=-20+(p-180)*2,eyes=ey,mouth='closed'))
    X_=(2,93); M=lambda im:(mirror(im),)+X_
    global CUTAT; CUTAT=len(o)-1
    b0=dict(nf=((31,77),76),ff=((26,76),72),nh=((67,85),50),fh=((62,83),52))
    o+=[M(back(eyes='open',**b0)),M(back(eyes='open')),M(back(sq=.93,eyes='open')),M(back(sq=.8,eyes='open')),M(back(legs=False,sq=.62,tail=74)),M(Q.on_side(20))]
    o+=[M(x) for x in play(S.lie,dict(hdy=7,tilt=2,ear=14,tail=S.TAIL),(3,dict(hdy=8,tilt=-2,ear=8)),(2,dict()))]
    o+=[M(x) for x in S.get_up_frames()+end_shake()]
    return o
def backflip(): return [f[0] for f in backflip_frames()]
def backflip_moves():
    x=[f[1] for f in BF]; y=[f[2] for f in BF]; return [x[i]-x[i+1] for i in range(len(BF)-1)]+[0],[y[i+1]-y[i] for i in range(len(BF)-1)]+[0]
CLIPS=dict(fail_give_paw=give_paw,fail_roll_over=roll_over,fail_backflip=backflip)
W.GR.update(CLIPS)

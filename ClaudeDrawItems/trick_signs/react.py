"""Grown Ronda under the sign of a trick, posed straight at 32 fps. glad (154 frames): he learned it; glad_over (59): the sign has dropped.
sad (160), sad_over (76): it went wrong. Each function gives a list of drawings; build.py draws them."""
import math
import numpy as np
import newdog as W, anim as A, fall as F, poses3 as P, look as LK, head_turn as HT, side_turn as ST
from dog import Layer, compose
import tween as TW, happy as HP, high_five as HF, snack as SN, pet2 as Q
sin=math.sin
def low_ears(img,d):
    """face to you, ears back: both sit d px lower, behind the skull"""
    d=int(round(d)); 
    if d<=0: return img
    o=img.copy(); top=img[:10].copy(); o[:10]=0
    for y in range(10):
        if y+d<o.shape[0]: m=(top[y,:,3]>0)&(o[y+d,:,3]==0); o[y+d,m]=top[y,m]
    return o
def pose(turn=0.,pitch=0.,dx=0.,dy=0.,hdx=0.,hdy=0.,tilt=0.,eyes='open',mouth='closed',ear=0.,tail=-24.,up=False):
    """turn 0 = side, 1 = his face to you. ear: how far back they lie"""
    if turn<=0: return F.frame(pitch=pitch,dx=dx,dy=dy,head=dict(eyes=eyes,mouth=mouth,ear=ear,tilt=tilt,dx=hdx,dy=hdy),tail=('up' if up else 'hang',tail))
    p=F.Pose(pitch,dx,dy); front=turn>=.5; nx,ny=LK.NECK if front else (2.4*turn/.5,0)
    far=Layer(sep=True,side=True); F.front_leg(far,p,F.FF_ELBOW,(34.5,91),0,0,dark=True,paw='small'); F.hind_leg(far,p,F.FH_STIFLE,F.FH_BACK,(70,91),0,dark=True)
    tl=P.tail_layer(p.T(F.TAIL_UP if up else F.TAIL_HANG),tail,hang=not up); body=F.body_layer(p,(nx+hdx,ny+hdy))
    nh=Layer(sep=True,side=True); F.hind_leg(nh,p,F.NH_STIFLE,F.NH_BACK,(75,92),0); nh.merge_poly([p.T(q) for q in F.NH_MERGE])
    nf=Layer(sep=True,side=True); F.front_leg(nf,p,F.NF_ELBOW,(42,92),0,0,paw='big'); nf.merge_poly([p.T(q) for q in F.NF_MERGE])
    if front:
        th=max(0.,(1-turn)*2*30); th=0 if th<4 else 9 if th<14 else 20
        img=low_ears(HT.build(th,mouth,eyes,LK.WIDTH),ear/9); hd=Layer(sep=False,rim=False); a=HT.ANCHOR
        c=p.T((LK.CHIN[0]+hdx,LK.CHIN[1]+hdy)); hd.paste(img,(a[0],a[1]-13),(c[0],c[1]-13),tilt)
    else: hd=A.head_layer(ST.build(.22 if turn<.25 else .42,eyes,mouth,ear),p.T((A.HEAD_AT[0]+nx+hdx,A.HEAD_AT[1]+hdy)),tilt)
    return compose([tl,far,body,nh,nf,hd])
io=lambda t:t*t*(3-2*t)
def keyed(keys,n):
    """{frame: what changes}: eased between, words change at once"""
    ks=sorted(keys); cur={}; full={}
    for k in ks: cur=dict(cur,**keys[k]); full[k]=dict(cur)
    out=[]
    for i in range(n):
        a=max(k for k in ks if k<=i); b=min([k for k in ks if k>i],default=a); t=io((i-a)/(b-a)) if b>a else 0
        out.append({q:(v if isinstance(v,(str,bool)) else v+(full[b][q]-v)*t) for q,v in full[a].items()})
    return out
REST=dict(turn=0.,pitch=0.,dx=0.,dy=0.,hdx=0.,hdy=0.,tilt=0.,eyes='open',mouth='closed',ear=0.,tail=-24.)
LOW=dict(turn=0.,dy=1.4,hdx=-1.,hdy=9.,tilt=-9.,ear=30.,tail=-4.)
YOU=dict(turn=1.,hdx=0.,hdy=5.5,tilt=0.,ear=27.)
def blink(s,at):
    for j,e in enumerate(('half','closed','closed','closed','half')): s[at+j]=dict(s[at+j],eyes=e)
def sad():
    n=160
    s=keyed({0:REST,8:{},11:dict(hdy=-1.5,tilt=3.,ear=-6.),14:{},19:dict(ear=30.,hdy=0.,tilt=0.),                  # the photo slips: what was that? oh
             26:dict(hdy=1.,tail=-20.),46:dict(LOW),58:{},                                                          # it sinks in
             66:dict(dy=.3,hdy=7.,tilt=-7.),80:dict(dy=2.4,hdy=10.4,tilt=-11.),86:dict(LOW),                       # a sigh
             92:{},100:dict(YOU),106:{},114:dict(tilt=9.,hdx=-.5),134:{},140:dict(tilt=0.,hdx=0.),142:{},150:dict(LOW),159:{}},n)
    for i in range(n):
        if 36<=i<58 or i>=152: s[i]['eyes']='half'
        if 62<=i<84: s[i]['eyes']='closed'
        if 84<=i<89: s[i]['eyes']='half'
        if 114<=i<136: s[i]['tail']+=7*sin((i-114)/11*2*math.pi)*min(1,(136-i)/5)                                   # a small low wag: still friends?
        if i>=46 and not 58<=i<86: s[i]['hdy']+=.5*sin(i/32*2*math.pi*.6)                                            # breathes
    blink(s,122); return s
def sad_over():
    n=76
    s=keyed({0:dict(REST,**LOW),4:{},9:dict(dy=-.4,hdx=0.,hdy=-2.,tilt=5.,ear=-6.,tail=-40.),13:{},                  # it's gone! what was that?
             20:dict(turn=1.,hdy=-1.,tilt=0.,ear=0.,tail=-34.),34:{},41:dict(REST,tail=-30.),44:{},62:{},75:dict(REST)},n)
    for i in range(4): s[i]['eyes']='half'
    for i in range(20,34): s[i]['tail']+=9*sin((i-20)/10*2*math.pi)
    for i in range(24,36): s[i]['mouth']='tongue'
    for i in range(44,63):                                                                                          # shakes it off, ears flapping
        k=min(1,(i-43)/3,(63-i)/7); v=sin((i-44)/5.4*2*math.pi)*k; s[i].update(tilt=11*v,ear=24*sin((i-45.2)/5.4*2*math.pi)*k,hdx=.9*v,eyes='closed',tail=-28-7*v)
    return s
# ------------------------------------------------------------------ learned: that's MY rosette
def lerp(a,b,t):
    if isinstance(a,dict): return {k:lerp(v,b.get(k,v),t) for k,v in a.items()}
    if isinstance(a,(tuple,list)): return a if isinstance(a[0],str) and a[0]!=b[0] else tuple(lerp(x,y,t) for x,y in zip(a,b))
    return a if isinstance(a,(str,bool)) else a+(b-a)*t
def B(head=None,**k): return dict(dict(pitch=0.,dx=0.,dy=0.,nf=((42,92),0,0),ff=((34.5,91),0,0),nh=((75,92),0),fh=((70,91),0),tail=('up',46)),**k,head=dict(dict(eyes='open',mouth='tongue',ear=0.,tilt=0.,dx=0.,dy=0.),**(head or {})))
def between(keys,n):
    """[(frame, spec)]: evenly from one to the next"""
    out=[]
    for i in range(keys[0][0],n):
        j=max(q for q in range(len(keys)) if keys[q][0]<=i); f,a=keys[j]
        out.append(lerp(a,keys[j+1][1],(i-f)/(keys[j+1][0]-f)) if j+1<len(keys) else a)
    return out
def hop(k,bark):
    o=[]
    for _,f in HP.hop(bark):
        up=lambda leg,g:((leg[0][0],g-(g-leg[0][1])*(k if leg[0][1]<g else 1)),*leg[1:])
        f=dict(f,dy=f['dy']*(k if f['dy']<0 else 1),nf=up(f['nf'],92),ff=up(f['ff'],91),nh=up(f['nh'],92),fh=up(f['fh'],91)); h=dict(f['head']); f.pop('head'); o.append(B(h,**f))
    return o
def fold(d,tail,**h): return B(dict(dict(dy=d['h'][0],tilt=d['h'][1]),**h),**{k:d[k] for k in('pitch','dy','nf','ff','nh','fh')},tail=('up',tail))
def sat(i,a,hdy=0.,eyes='open',mouth='tongue',ear=0.,amp=1.):
    """sitting; amp: how far his tail sweeps the floor"""
    p=i/4*math.pi/2; return HF.sit(a=a,eyes=eyes,mouth=mouth,ear=ear,head=(0,hdy),tail=(amp*sin(p),3-amp*(1.5-1.5*math.cos(2*p))),breath=0)
def take(f):
    """a drawn frame, taken apart by tween.py"""
    D=W.DR; TW.DER.clear(); TW.SPN.clear(); TW.LOG.clear(); TW.REC[0]=True; it,D.ITEM=D.ITEM,None
    try: im=f()
    finally: TW.REC[0]=False; D.ITEM=it
    by={id(g['out']):g for g in TW.LOG}; q=im; ps=[]
    while id(q) not in by: _,q,d=TW.DER[id(q)]; ps.insert(0,d)
    return TW.Take(by[id(q)],ps)
SITS=dict(a=2,hdy=2,ear=-8,amp=0); LOWTAIL=77
def settle():
    """the 7 poses between the deepest crouch and sitting: his bottom goes down to the floor, his tail with it"""
    a,b=take(lambda:F.frame(**fold(SN.FOLD[2],LOWTAIL,ear=-6))),take(lambda:sat(0,**SITS))
    def tw(a,b,k):
        if not k: return []
        m=TW.mid(a,b); return tw(a,m,k-1)+[m]+tw(m,b,k-1)
    d=SN.FOLD[2]; p0=F.Pose(d['pitch'],0,d['dy']).T(F.TAIL_UP); p1=(71,SN.TAIL_Y); q=tw(a,b,3)
    for i,t in enumerate(q):
        e=(i+1)/8; tl=P.tail_layer((p0[0]+(p1[0]-p0[0])*e,p0[1]+(p1[1]-p0[1])*e),LOWTAIL+(71-LOWTAIL)*e,hang=False)
        t.layers=[tl if L.istail or getattr(L,'tag',(0,))[0]=='sntail' else L for L in t.layers]
    return [t.draw for t in q]
LOOK=[(0,B(dict(mouth='closed'),tail=('hang',-24))),(5,B(dict(mouth='closed',eyes='up',dy=-1.5,tilt=8,ear=6),tail=('hang',-62))),(6,B(dict(eyes='up',dy=-1.5,tilt=9,ear=6),tail=('up',120))),(9,B(dict(eyes='up',dy=-1.7,tilt=10,ear=5),tail=('up',62))),(11,B(dict(eyes='up',dy=-2,tilt=11,ear=4),tail=('up',40))),(13,B(dict(dy=-1,tilt=8),tail=('up',60)))]
draw=lambda q:[lambda f=f:F.frame(**f) for f in q]
def taps(at,n,k=1.,step=4):
    """front feet pattering, his back end swinging with his tail; k: how wild"""
    o=[]
    for i in range(n):
        v=(-1)**i; o.append((at+step*i,B(dict(tilt=5-4*v*k,dx=-.7*v*k,dy=-.4,ear=-5*v),pitch=1.2*v*k,dx=1.5*v*k,dy=.8,nf=((42,92 if v>0 else 92-4.5*k),0 if v>0 else -12,.5 if v>0 else 2.2),ff=((34.5,91 if v<0 else 91-4.5*k),0 if v<0 else -12,.4 if v<0 else 2.),nh=((75,92),3),fh=((70,91),3),tail=('up',52+16*v))))
    return o
def seated(k,at,n=154):
    """folds down at that frame and sits under it till the end, chest out"""
    fr=draw(between(k+[(at+2*i,fold(d,t,ear=-6)) for i,(d,t) in enumerate(zip(SN.FOLD,(62,70,LOWTAIL)))],at+5))+settle(); s0=at+12
    for i in range(s0,n):
        t=min(1,(i-s0)/9); e=io(t); fr.append(lambda i=i,t=t,e=e:sat(i-130,2+13*e,2*(1-e)-.6*e*sin((i-130)/9),eyes='half' if 141<=i<151 else 'open',ear=-8*(1-e),amp=t))
    return fr
def glad():
    """feet pattering, faster and wilder; looks at you, mouth open: did you see that?; one big jump at it, sits down"""
    fr=draw(between(LOOK+taps(14,8,.7),45))
    for i in range(30):                                                                                                             # at you
        t=min(1,(i+1)/7,(30-i)/7); fr.append(lambda i=i,t=t:pose(turn=t,hdy=-1-.8*abs(sin(i/7*math.pi)),tilt=(7*sin((i-7)/16*2*math.pi) if t>=1 else 0),ear=0,mouth='tongue',eyes='half' if 15<=i<18 else 'open',tail=46+20*sin(i/6*2*math.pi),up=True,dy=.5*abs(sin(i/7*math.pi)),dx=1.*sin(i/6*2*math.pi)))
    a=len(fr); k=[(a,B(dict(eyes='up',tilt=8,dy=-1))),(a+4,B(dict(eyes='up',tilt=12,dy=1,mouth='closed'),pitch=3,dy=5,nf=((42,92),0,1.6),ff=((34.5,91),0,1.4),nh=((75,92),16),fh=((70,91),16),tail=('up',40)))]
    k+=[(a+7+int(2.4*i),f) for i,f in enumerate(hop(1.5,True)[1:])]                                                                  # hup!
    return fr+seated(k+taps(a+26,5,.9,3),a+41)
def glad_over():
    fr=[]
    for i in range(21):                                                                                                             # it's gone. never mind
        t=io(min(1,i/5)); d=io(max(0,min(1,(i-13)/7))); fr.append(lambda i=i,t=t,d=d:sat(i+24,(15+3*t)*(1-d)+2*d,-1.4*t*(1-d)+2*d,eyes='up' if 3<=i<11 else 'half' if i in(11,12) else 'open',ear=8*t*(1-d)-8*d,mouth='closed' if 2<=i<13 else 'tongue',amp=min(1,(20-i)/6)))
    fr+=settle()[::-1]                                                                                                              # and up again, the same way
    k=[(28,fold(SN.FOLD[2],LOWTAIL,ear=-6)),(31,fold(SN.FOLD[1],74,ear=-2)),(34,fold(SN.FOLD[0],60,ear=2)),(37,B(dict(tilt=1),tail=('up',42))),(41,B(dict(tilt=3,dy=-1),tail=('up',62))),(45,B(dict(tilt=2,dy=-.5),tail=('up',46))),(49,B(dict(tilt=1),tail=('up',84))),(51,B(dict(tilt=1),tail=('up',120))),(52,B(dict(tilt=1,mouth='closed'),tail=('hang',-62))),(58,B(dict(mouth='closed'),tail=('hang',-24)))]
    return fr+draw(between(k,59))
def drawn(q,first=False):
    q=[k if callable(k) else (lambda k=k:pose(**k)) for k in q]; q[0 if first else -1]=A.idle_frame; return q
CLIPS=dict(sign_glad=lambda:drawn(glad(),True),sign_glad_over=lambda:drawn(glad_over()),sign_sad=lambda:drawn(sad(),True),sign_sad_over=lambda:drawn(sad_over()))

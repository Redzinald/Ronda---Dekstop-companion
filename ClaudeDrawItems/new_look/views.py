# ---------------------------------------------------------------- the face from the front, its in-betweens, and the back of his head: same shapes, hair by hair
import front_head2 as FH, head_turn as HT, side_turn as ST, heads3d as HD, turn3d as T3, poses5
from rig import C as PC
RMP=B.RM
def strands(reg,base,flow,ramp,amp,seed,dens=.5,ln=(2,3)):
    """reg: 2-D array of region codes; returns colours, hairs of the region's own ramp lying along flow"""
    g=np.random.default_rng(seed); h,w=reg.shape; pts=[(x,y) for y in range(h) for x in range(w) if reg[y,x] in ramp]; lev={p:-.25 for p in pts}
    roots=[pts[i] for i in g.choice(len(pts),int(len(pts)*dens),replace=False)]
    for x,y in roots:
        k=reg[y,x]; dx,dy=flow(k,x,y); m=math.hypot(dx,dy) or 1; a=g.normal(0,.2); dx,dy=(dx*math.cos(a)-dy*math.sin(a))/m,(dx*math.sin(a)+dy*math.cos(a))/m
        d=float(g.choice([-1.5,-.8,.6,1.3,2.0],p=[.22,.2,.24,.22,.12])); n=int(g.integers(ln[0],ln[1]+1))
        for t in range(n):
            q=(int(round(x+dx*t)),int(round(y+dy*t)))
            if q in lev and reg[q[1],q[0]]==k: lev[q]=d
            else: break
        q=(int(round(x+dx*n)),int(round(y+dy*n)))
        if q in lev and g.random()<.5: lev[q]=-1.5
    out=np.zeros((h,w,3),np.uint8)
    for (x,y),d in lev.items():
        k=reg[y,x]; R_=RMP[ramp[k]]; out[y,x]=R_[max(0,min(len(R_)-1,int(round(base(k,x,y)+d*amp[k]))))]
    return out
_g=[list(FH.ROWS.get(y,'.'*FH.FW)) for y in range(FH.FH)]
for _y in range(FH.FH):                                              # under eyes, nose and lips: the fur around them
    for _x in range(FH.FW):
        ch=_g[_y][_x]
        if ch in '#+%=-p.': continue
        if ch=='@': _g[_y][_x]='#' if _y<16 else 'p'
        elif _y<16: _g[_y][_x]='#' if _y<15 else '%'
        else: _g[_y][_x]='='
FREG=np.array(_g,object)
FRAMP={'#':'mask','+':'blaze','%':'cheek','=':'blaze','-':'blaze','p':'cheek'}
def _fbase(k,x,y):
    u=abs(x-13)
    if k=='#': return 2.7-.12*max(0,u-7)+(.5 if y<=9 else 0)
    if k=='+': return 4.6-.9*(u>=1)*(1 if y>9 else 1.4)
    if k=='%': return (4.3 if y<=12 else 3.9)-.16*max(0,u-8)-.10*max(0,y-20)
    if k=='=': return 4.9-.22*u-.10*max(0,y-20)
    if k=='-': return 2.5
    return 2.3-.05*max(0,y-20)
def _fflow(k,x,y):
    u=x-13
    if k=='#': return (u*.5,-1) if y<12 else (u*.6,-.35)
    if k=='+': return (.12*u,-1)
    if k in '=-': return (u+.01,.9*(y-19)+.3)
    return (u*.8,1.1 if y>17 else .4)
FCOL=strands(FREG,_fbase,_fflow,FRAMP,{'#':.95,'+':.7,'%':.85,'=':.65,'-':.6,'p':.6},9,.55)
SRC2=FH.SRC.copy(); _m=(SRC2[:HEAD.shape[0],:HEAD.shape[1],3]>0)&(OLD[...,3]>0)&(SRC2[:HEAD.shape[0],:HEAD.shape[1],:3]==OLD[...,:3]).all(-1); SRC2[:HEAD.shape[0],:HEAD.shape[1]][_m]=HEAD[_m]
def front_ear():
    ear=SRC2[17:27,18:29].copy(); ys,xs=np.mgrid[0:ear.shape[0],0:ear.shape[1]]; ear[~((ear[...,3]>0)&((ys<=4)|(xs>=3+(ys-4))))]=0; return ear
def ht_build(theta=25.0,mouth='closed',eyes='open',width=1.0):
    """head_turn.build with every hair carried along: a pixel keeps the colour of the spot of his face it shows"""
    g=HT.code_grid(mouth,eyes); t=math.radians(theta); W_,H_2,PAD_,CX_=HT.W,HT.H,HT.PAD,HT.CX; zb=np.full((H_2,W_),-1e9); out=[[None]*W_ for _ in range(H_2)]; N_=4
    for y in range(FH.FH):
        xs=[x for x in range(FH.FW) if g[y][x]!='.']
        if not xs: continue
        L,Rr=min(xs),max(xs); c,R0=(L+Rr+1)/2.,(Rr-L+1)/2.
        def put(px_,dz,v,fy):
            ix,iy=int(math.floor(px_+PAD_)),int(math.floor(fy))
            if 0<=ix<W_ and 0<=iy<H_2 and dz>zb[iy,ix]: zb[iy,ix]=dz; out[iy][ix]=v
        for x in xs:
            ch=g[y][x]; fur_=ch in '#+%=-p@'
            for sy in range(N_):
                for sx in range(N_):
                    fx,fy=x+(sx+.5)/N_,y+(sy+.5)/N_; ph=math.asin(max(-1.,min(1.,(fx-c)/R0))); b=HT.muzzle(fx-.5,fy-.5)
                    if math.cos(ph-t)>-.05 or b>1.5: put(c+width*R0*math.sin(ph-t)-b*math.sin(t),R0*math.cos(ph-t)+b*math.cos(t)+(0 if fur_ else .8),(x,y) if fur_ else ch,fy)
        for k in range(40):
            ph=math.radians(90+k*(theta+4)/39.); X=max(L,Rr-1-int(k/9))
            while X>L and FREG[y,X] not in FRAMP: X-=1
            for sy in range(N_): put(c+width*R0*math.sin(ph-t),R0*math.cos(ph-t),(X,y),y+(sy+.5)/N_)
    for y in range(H_2):
        for x in range(1,W_-1):
            if out[y][x] is None and out[y][x-1] is not None and out[y][x+1] is not None: out[y][x]=out[y][x-1]
    face=np.array([[v is not None for v in r] for r in out]); img=np.zeros((H_2,W_,4),np.uint8); fp=np.pad(face,1); inner=fp[:-2,1:-1]&fp[2:,1:-1]&fp[1:-1,:-2]&fp[1:-1,2:]
    for y,x in zip(*np.nonzero(face)):
        v=out[y][x]
        img[y,x]=(*INK,255) if not inner[y,x] else (*FCOL[v[1],v[0]],255) if isinstance(v,tuple) else PC[v]
    ear=front_ear()
    for ox,e in ((14,ear),(2,ear[:,::-1])):
        h,w=e.shape[:2]; xm,zm=ox+w/2.-CX_-.5,-2.; sh=int(round(width*(xm*math.cos(t)-zm*math.sin(t))-xm))
        for y in range(h):
            for x in range(w):
                X=ox+x+sh+PAD_
                if e[y,x,3] and 0<=X<W_ and (img[y,X,3]==0 or y<10): img[y,X]=e[y,x]
    return img
HT.build=ht_build
def _rearcol(w,h,ear_rows):
    reg=np.full((h,w),'#',object)
    def bs(k,x,y): return 2.4 if y<ear_rows else 2.6+.22*(y-ear_rows)
    return strands(reg,bs,lambda k,x,y:((x-w/2)*.12,-1) if y<ear_rows else ((x-w/2)*.1,1),{'#':'mask'},{'#':1.0},17,.55)
RCOL=_rearcol(20,17,7)
def rear_img():
    h,w=len(HD.REAR),len(HD.REAR[0]); img=np.zeros((h,w,4),np.uint8)
    for y,row in enumerate(HD.REAR):
        for x,ch in enumerate(row):
            if ch=='a': img[y,x]=(*INK,255)
            elif ch=='#': img[y,x]=(*RCOL[y,x],255)
    return img
HD.rear_img=rear_img
BCOL=strands(np.full(HEAD.shape[:2],'#',object),lambda k,x,y:2.6,lambda k,x,y:(.4,-1),{'#':'mask'},{'#':1.0},23,.55)
HD._mask_px=lambda x,y:np.array((*BCOL[y,x],255),np.uint8)
# ---------------------------------------------------------------- the play bows: 1 deep bow, 2 ready to pounce (bow.py's approved outlines)
import bow as BW, happy as HP, ballwait as WB
_ins=(43.,88.7); S1=np.array(BW.SIL1,float); S2=np.array(list(BW.SIL2[:19])+[_ins]+list(BW.SIL2[19:]),float); assert len(S1)==len(S2)==26
PZ1,PZ2=BW.Pose(BW.SIL1,BW.PAIR1),BW.Pose(BW.SIL2,BW.PAIR2); BREST1,BREST2=PZ1.f(S1),PZ2.f(S2)
_inv=lambda pr:BW.RBF(np.array([b for a,b in pr],float),np.array([a for a,b in pr],float),kernel='thin_plate_spline',smoothing=.5)
INV1,INV2=_inv(BW.PAIR1),_inv(BW.PAIR2); BOWREST=[BREST1]
_rp=DR.rest_points
def rest_points(n): return [tuple(p) for p in BOWREST[0]] if n==26 else _rp(n)
DR.rest_points=rest_points
class BowRig:
    def __init__(s,w,m): s.w,s.m=w,m
    def T(s,p):
        q=np.array([p],float); a=INV1(q)[0]*(1-s.m)+INV2(q)[0]*s.m; return tuple(np.array(p)*(1-s.w)+a*s.w)
D.FPAW_LOW=D.FPAW_BIG.copy(); D.FPAW_LOW[:3]=0; D.FPAW_LOWF=D.FPAW_LOW
lp=lambda a,b,t:tuple(np.array(a,float)*(1-t)+np.array(b,float)*t)
def curve_tail(c,w,rot=0):
    """the approved tail bent along another line (the bows' raised tails)"""
    L=Layer(sep=True,rim=False); L.istail=True; b=c[0]; c=[tuple(np.array(b)+R((x-b[0],y-b[1]),rot)) for x,y in c]
    m=D.rasterize(D.spline(BW_outline(c,w))); K_=np.array(D.spline(c,closed=False)); K0=np.array(D.spline(TC,closed=False)); T_=np.gradient(K_,axis=0); T_/=np.hypot(*T_.T)[:,None]; T0=np.gradient(K0,axis=0); T0/=np.hypot(*T0.T)[:,None]
    for y,x in zip(*np.nonzero(m)):
        d=K_-(x,y); i=int((d**2).sum(1).argmin()); off=-(d[i]@np.array([T_[i,1],-T_[i,0]])); j=int(i/(len(K_)-1)*(len(K0)-1)); q=K0[j]+off*np.array([-T0[j,1],T0[j,0]])*(-1)
        L.rgba[y,x]=(*TAILS[int(np.clip(round(q[1]),0,95)),int(np.clip(round(q[0]),0,95))],255)
    L.mask|=m; L.kind[m]=DR.K_OTHER; return L
def BW_outline(c,w):
    a,b=[],[]
    for i,(x,y) in enumerate(c):
        p,q=c[max(0,i-1)],c[min(len(c)-1,i+1)]; dx,dy=q[0]-p[0],q[1]-p[1]; n=math.hypot(dx,dy); a.append((x+dy/n*w[i],y-dx/n*w[i])); b.append((x-dy/n*w[i],y+dx/n*w[i]))
    return a+b[::-1]
def bow_leg(L,el,wr,heel,dark,low):
    tan='tan_dk' if dark else 'tan'; L.shape(D.capsule(el,3.3+.6*low,wr,2.7-.2*low),tan,1)
    if low<.6: L.shape(D.capsule((wr[0]+.5,wr[1]),2.9,(heel[0]-2.6,heel[1]-5.2*(1-low)-2*low),2.4),tan,2); L.shape(D.capsule((el[0]+.5,el[1]-6),4.5,el,3.3),'coat_dk' if dark else 'coat',3)
    im,pv=(D.FPAW_LOW if low>=.6 else D.FPAW_BIG),D.FPAW_BIG_PIV
    if dark and low<.6: im,pv=D.FPAW_SM,D.FPAW_SM_PIV
    L.paste(im,pv,heel,0,shade=.72 if dark else 1.0)
def bow_frame(w=1.0,m=0.0,lift=0.0,wag=0.0,tilt=0.0,eyes='open',mouth='tongue',dy=0.0,ear=0.0):
    """w: 0 standing - 1 all the way down; m: 0 deep bow - 1 ready to pounce; lift: front feet off the floor"""
    rest=BREST1*(1-m)+BREST2*m; pose=S1*(1-m)+S2*m; sil=rest*(1-w)+pose*w; up=(sil[:,1]<80)&(sil[:,0]<56); sil[up,1]+=dy; sil[:,1]-=lift*np.clip((62-sil[:,0])/14,0,1); BOWREST[0]=rest
    e=w; L1=lambda a,b1,b2:lp(a,lp(b1,b2,m),e); up_=(0,-lift)
    add=lambda p,q:(p[0]+q[0],p[1]+q[1])
    far=Layer(sep=True,side=True); near_=Layer(sep=True,side=True); fh=Layer(sep=True,side=True); nh=Layer(sep=True,side=True)
    P.hind_leg(fh,(60,69),(66,78),(70,91),(71,61),dark=True); P.hind_leg(nh,(64,70),(71,79),(75,92),(76,61)); nh.merge_poly([(62,56),(80,53),(80,66),(72,68),(63,68)])
    fx=[lp((42,92),lp((34.2,92),(31.2,92),m),e),lp((34.5,91),lp((27.2,91),(24.2,91),m),e)]
    el=[L1((38.5,67),(45.4,85.4),(45.4,85.6)),L1((33,67),(37,83.4),(36,85))]; wr=[L1((38.5,80),(31.5,88.8),(30,88.8)),L1((32,80),(24.6,87.6),(23,87.8))]
    for i,(LL,d) in enumerate(((near_,False),(far,True))):
        a,b=np.array(el[i]),np.array(wr[i]); n=np.hypot(*(b-a)); b=a+(b-a)/n*max(n,12.5) if n<12.5 else b; b[1]=min(b[1],fx[i][1]-3.2)
        bow_leg(LL,add(tuple(a),up_),add(tuple(b),up_),add(fx[i],up_),d,e)
    q=near_poly=el[0]; near_.merge_poly([(q[0]-6,q[1]-8-lift),(q[0]+10,q[1]-8-lift),(q[0]+10,q[1]+1.6-lift),(q[0]+1,q[1]+2.4-lift),(q[0]-3,q[1]+1-lift)] if w>.6 else [(q[0]-9,q[1]-12),(q[0]+9,q[1]-12),(q[0]+9,q[1]+2.4),(q[0]-9,q[1]+2.4)])
    Bd=Layer(sep=True); Bd.shape(D.spline([tuple(p) for p in sil]),'coat',7); Bd.rig=BowRig(w,m)
    c1,c2=BW.TAIL1,BW.TAIL2; tl=curve_tail([lp(a,b,m) for a,b in zip(c1[0],c2[0])],c1[1],wag+18*(1-w))
    at=L1((34,38),(37,58),(35,66)); hd=Layer(sep=False,rim=False); hd.paste(A_.head_img(eyes,mouth,ear),(28,29),(at[0],at[1]-lift+dy),tilt)
    return D.compose([tl,far,fh,Bd,nh,near_,hd])
import anim as A_
_HR=HP.render_one
def render_one(kind,f): return bow_frame(**f) if kind=='bow2' else _HR(kind,f)
HP.render_one=render_one
WG=lambda a:(a-40)*.55
DOWN=lambda m,mo:[('bow2',dict(w=w,m=m,wag=WG(g),tilt=t,mouth=mo)) for w,g,t in ((.3,44,3),(.66,24,3),(.92,50,1),(1,22,0))]
_h=[]
for i in range(14):
    m={4:.5,5:1,6:1,7:.8,8:1,9:.5}.get(i,0); l={6:1.5,7:3.}.get(i,0); w={6:.9,7:.8}.get(i,1.0)
    _h.append(('bow2',dict(w=w,m=m,lift=l,wag=WG(HP.WAG[i%4]),tilt=[0,2,4,4,2,0,0,0,0,1,3,4,3,1][i],dy=0 if i%4<2 or l else -.6,eyes='half' if i in(3,11) else 'open',mouth='closed' if 5<=i<=8 else 'tongue')))
POP0=('bow2',dict(w=.5,lift=2.,wag=WG(30),tilt=4,mouth='tongue'))
HP.SEQ['happy_bow']=HP.START[:2]+DOWN(0,'tongue')+_h+[POP0]+HP.POP_UP[1:]+HP.TAPS+HP.SETTLE_B
def bow_loop2(): return [('bow2',dict(m=1.,wag=WG(WB.WAG_BOW[i%8])*.8,tilt=[0,1,2,2,1,0][i%12//2],dy=0 if i%12<6 else -.7,eyes='half' if i in(15,16) else 'open',mouth='closed')) for i in range(24)]
GR['wait_bow_start']=lambda:[HP.render_one(k,f) for k,f in DOWN(1.,'closed')]
GR['wait_bow_loop']=lambda:[HP.render_one(k,f) for k,f in bow_loop2()]
GR['wait_bow_end']=lambda:[HP.render_one(k,f) for k,f in [('bow2',dict(w=.5,m=.6,lift=2.,wag=WG(30),tilt=4,mouth='tongue'))]+WB.BOW_END[1:]]

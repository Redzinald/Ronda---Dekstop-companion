"""Ronda in the astronaut set without gravity: floating, thrown, held, paddling and four kinds of bounce, drawn at every angle.
Poses are in his own body; each is drawn (not turned as a picture) at 0 to 84 degrees nose up in 6 degree steps. The app makes the
other three quarters with exact quarter turns. Run from this folder: `python no_gravity.py draw 0 2` and `draw 1 2` side by side
(about 15 minutes), then `python no_gravity.py pack`. Behaviour: no_gravity_sim.js. Format: docs/clips/no-gravity.md."""
import sys, math, os, json, inspect
HERE=os.path.dirname(os.path.abspath(__file__)); OUT=os.path.join(HERE,'no_gravity_out'); SPR=os.path.join(HERE,'..','src','App','Assets','Sprites')
sys.dont_write_bytecode=True; sys.path[:0]=[os.path.join(HERE,'new_look')]
import newdog as W, numpy as np
from PIL import Image
import dress as DR, flip as T, poses3 as P3, wearfix, items as I, items2 as I2, items3, items4
S=math.sin; TAU=2*math.pi; N=144; MID=72.
_s=inspect.getsource(W.tail_layer); _a=_s.index('    base=(base[0]-min('); _b=_s.index('m=D.rasterize',_a)      # the tail without the frame's limits
_s=_s[:_a]+'    g=1.0; '+_s[_b:].replace('m[92:]=False','pass',1); exec(_s,W.__dict__); P3.tail_layer=W.tail_layer
def P(**k): return k
def lerp(a,b,t):
    f=lambda x,y:tuple(f(p,q) for p,q in zip(x,y)) if isinstance(x,tuple) else x+(y-x)*t
    return {k:f(a[k],b[k]) for k in a}
def plus(a,**d):
    f=lambda x,y:tuple(f(p,q) for p,q in zip(x,y)) if isinstance(x,tuple) else x+y
    return {k:f(v,d[k]) if k in d else v for k,v in a.items()}
def ease(t): t=max(0,min(1,t)); return t*t*(3-2*t)
def ink(a): a=a.copy(); a[(a[...,:3]==(22,24,30)).all(-1)&(a[...,3]>0)]=(3,4,5,255); a[a[...,3]==0]=0; return a
PD=DR.PAD; KEYS=['moonboots','moonsuit','moonhelmet']; OLD=set(W.OLDPAL.tolist())
PALS={k:[v[0]*65536+v[1]*256+v[2] for q in('pal','brass','vel') for v in getattr(I.BYKEY[k],q,{}).values()]+[3*65536+4*256+5] for k in KEYS}
def over(d,s):
    a=s[...,3:]/255.; b=d[...,3:]/255.; o=a+b*(1-a); c=np.where(o>0,(s[...,:3]*a+d[...,:3]*b*(1-a))/np.maximum(o,1e-6),0); m=s[...,3]>0; d[m]=np.concatenate([c,o*255],-1)[m].round().astype(np.uint8)
def paint(p,ang,eyes='open',mouth='closed',f=0,n=16,fps=4):
    legs={k:('b',p.get('el',(0,0)),*p[k]) for k in('nf','ff')}|{k:('b',*p[k]) for k in('nh','fh')}
    def mk(ox,oy,item):
        DR.ITEM=item; DR.CALL=0; DR.EXTRA.clear(); DR.LIFT=[70]*n; DR.CLIP=('fall_zero',n,fps); DR.FRAME={0:f}; DR.SWING={}
        try: im=T.draw(cx=MID-ox,h=93-(MID-oy),pitch=ang+p['pitch'],flex=p['flex'],**legs,head=p['head'],atilt=round((ang+p['atilt'])/2)*2,eyes=eyes,mouth=mouth,ear=p['ear'],tail=p['tail'],win=(0,93))[0]
        finally: DR.ITEM=None
        return im,(DR.EXTRA[-1][0] if DR.EXTRA else None)
    def tile(ox,oy):
        x=mk(ox,oy,None)[0]; big=np.zeros((96+2*PD,96+2*PD,4),np.uint8); big[PD:-PD,PD:-PD]=ink(mk(ox,oy,W.Coat())[0])
        for k in KEYS:
            it=I.BYKEY[k]
            if hasattr(it,'log'): it.log=None
            d,e=mk(ox,oy,it); m=(d!=x).any(-1); b=np.zeros_like(big)
            if e is not None: b=e.copy()
            y=b[PD:-PD,PD:-PD]; y[(x[...,3]>0)|m]=0; o=np.where(m[...,None],d,0).astype(np.uint8); code=o[...,0].astype(int)*65536+o[...,1].astype(int)*256+o[...,2]
            o[m&np.isin(code,W.OLDPAL)&~np.isin(code,PALS[k])]=0; y[m]=o[m]; over(big,I2.real(b))
        return big
    # where he is, from the bare drawing; then one tile if he fits, else two or four, joined where both are complete
    seen=np.zeros((N,N),bool)
    for ox in(0,48):
        for oy in(0,48): seen[oy:oy+96,ox:ox+96]|=mk(ox,oy,None)[0][...,3]>0
    ys,xs=np.nonzero(seen); fit=lambda lo,hi:[int(np.clip(round((lo+hi)/2-47.5),0,48))] if hi-lo<92 else [8,40]
    X,Y=fit(xs.min(),xs.max()),fit(ys.min(),ys.max()); out=np.zeros((N+2*PD,N+2*PD,4),np.uint8); half=N//2+PD
    for ox in X:
        for oy in Y:
            t=np.zeros_like(out); t[oy:oy+96+2*PD,ox:ox+96+2*PD]=tile(ox,oy)
            sx=slice(None) if len(X)==1 else slice(0,half) if ox==X[0] else slice(half,None); sy=slice(None) if len(Y)==1 else slice(0,half) if oy==Y[0] else slice(half,None); out[sy,sx]=t[sy,sx]
    cut=int((out[...,3]>0).sum()-(out[PD:-PD,PD:-PD,3]>0).sum())
    if cut: print('cut',cut,ang,flush=True)
    return out[PD:-PD,PD:-PD]
# ------------------------------------------------------------------ poses, all in his own body
FLOAT=P(pitch=0,flex=-2.5,nf=(-42,52,-4),ff=(-68,44,-4),nh=(8,56,46,-34),fh=(-12,62,44,-30),head=(0,0),atilt=-5,ear=11,tail=-108)
STAND=P(pitch=0,flex=0,nf=(4,-4,0),ff=(0,0,0),nh=(-28,38,3,0),fh=(-28,38,3,0),head=(0,0),atilt=0,ear=0,tail=-24)
def drift(t,a=1.):
    w=lambda ph,k=1:a*S(TAU*(k*t+ph))
    return plus(FLOAT,flex=2*w(.2),nf=(10*w(.1),12*w(.25),4*w(.3)),ff=(10*w(.55),12*w(.7),4*w(.8)),nh=(9*w(.4),9*w(.5),7*w(.6),4*w(.7)),fh=(9*w(.85),9*w(.95),7*w(.05),4*w(.1)),head=(0,1.2*w(.1)),atilt=4*w(.05),ear=6*w(.3),tail=13*w(.15))
# held by the scruff and pulled: everything streams out behind him
STREAM=P(pitch=0,flex=-4,nf=(38,30,-30),ff=(26,34,-30),nh=(62,26,70,-60),fh=(50,28,66,-56),head=(-2,1),atilt=6,ear=-16,tail=-78)
def stream(t,k): w=lambda ph:S(TAU*(t+ph)); return lerp(drift(t,.5),plus(STREAM,nf=(7*w(0),8*w(.2),0),ff=(7*w(.5),8*w(.7),0),nh=(6*w(.3),6*w(.5),0,0),fh=(6*w(.8),6*w(0),0,0),tail=12*w(.1),ear=4*w(.4)),k)
# thrown: legs wide, enjoying it
FLY=P(pitch=0,flex=-5,nf=(-74,26,8),ff=(-92,20,8),nh=(44,30,56,-44),fh=(28,34,54,-40),head=(-1,-1),atilt=7,ear=-12,tail=-96)
def fly(t): w=lambda ph:S(TAU*(t+ph)); return plus(FLY,nf=(7*w(0),6*w(.2),0),ff=(7*w(.5),6*w(.7),0),nh=(7*w(.3),5*w(.5),0,0),fh=(7*w(.8),5*w(0),0,0),tail=16*w(.1),ear=5*w(.4),atilt=3*w(.2),flex=1.5*w(.6))
def paddle(t):
    th=TAU*t; c=lambda ph:S(th+ph); f=lambda ph:(-32+38*c(ph),42+44*max(-.4,S(th+ph+1.6)),0); h=lambda ph:(-16+28*c(ph),48+18*S(th+ph+1),24+30*S(th+ph+1.4),-20)
    return P(pitch=2*c(0),flex=2*c(1),nf=f(0),ff=f(math.pi),nh=h(math.pi),fh=h(0),head=(-4,3+c(0)*.8),atilt=-3,ear=-6,tail=-66+16*S(th))
# the bounces: (pose, eyes, mouth) at 24 fps. frame `hit` is the first that touches, `go` the first that has left the edge
REACH=P(pitch=0,flex=-2,nf=(-8,-6,2),ff=(-18,-4,2),nh=(-10,20,2,0),fh=(-16,20,2,0),head=(-1,1),atilt=-9,ear=12,tail=-60,el=(0,0))
CROUCH=P(pitch=0,flex=6,nf=(-52,62,-10),ff=(-60,66,-6),nh=(-84,66,-22,0),fh=(-88,64,-26,0),head=(-1,5),atilt=-12,ear=-14,tail=-20,el=(3,-5))
PUSH=P(pitch=0,flex=-6,nf=(14,-6,-24),ff=(6,-6,-24),nh=(10,14,12,-40),fh=(4,14,10,-40),head=(-2,-3),atilt=10,ear=-14,tail=-84,el=(0,0))
z=lambda p:dict(p,el=p.get('el',(0,0)))
F0=z(drift(0)); FL=z(fly(0))
PAWS=[(lerp(F0,REACH,.4),'open','closed'),(lerp(F0,REACH,.8),'open','closed'),(REACH,'open','closed'),(lerp(REACH,CROUCH,.55),'half','closed'),(CROUCH,'closed','closed'),(plus(CROUCH,head=(0,1),ear=-4),'half','closed'),
      (lerp(CROUCH,PUSH,.5),'open','bark'),(PUSH,'open','bark'),(plus(PUSH,ear=5),'open','tongue'),(lerp(PUSH,FL,.5),'open','tongue'),(lerp(PUSH,FL,.85),'open','tongue')]
BACK1=P(pitch=0,flex=-9,nf=(-88,14,10),ff=(-104,10,10),nh=(30,22,30,-30),fh=(16,24,28,-28),head=(2,1),atilt=14,ear=16,tail=-46,el=(0,0))
BALL=P(pitch=0,flex=8,nf=(-60,96,-20),ff=(-72,92,-20),nh=(-52,44,-14,0),fh=(-62,38,-20,0),head=(0,4),atilt=-12,ear=-12,tail=4,el=(0,0))
BACK=[(lerp(F0,BACK1,.5),'open','bark'),(BACK1,'closed','bark'),(plus(BACK1,atilt=4,flex=-1),'closed','bark'),(lerp(BACK1,BALL,.6),'closed','closed'),(BALL,'closed','closed'),(plus(BALL,ear=6,tail=-14),'half','closed'),(lerp(BALL,F0,.3),'half','closed'),(lerp(BALL,F0,.6),'open','closed'),(lerp(BALL,F0,.85),'open','closed')]
NOSE1=P(pitch=0,flex=4,nf=(-46,78,-16),ff=(-58,74,-16),nh=(-54,34,-6,0),fh=(-66,30,-10,0),head=(6,1),atilt=12,ear=-26,tail=-36,el=(0,0))
sh=lambda k,a,e:(plus(lerp(NOSE1,F0,k),atilt=a,ear=e),)
NOSE=[(lerp(F0,NOSE1,.55),'half','closed'),(NOSE1,'closed','closed'),(plus(NOSE1,head=(1,0),atilt=2),'closed','closed'),(lerp(NOSE1,F0,.3),'closed','closed'),sh(.45,-12,20)+('closed','closed'),sh(.55,10,-18)+('closed','closed'),sh(.65,-10,18)+('closed','closed'),sh(.75,8,-14)+('half','closed'),sh(.85,-4,8)+('half','closed'),sh(.95,0,2)+('open','closed')]
BUM1=P(pitch=0,flex=7,nf=(-22,40,-8),ff=(-34,38,-8),nh=(-70,40,-26,0),fh=(-80,36,-30,0),head=(2,-3),atilt=14,ear=20,tail=-6,el=(0,0))
BUM=[(lerp(F0,BUM1,.5),'open','closed'),(BUM1,'closed','bark'),(plus(BUM1,flex=2,head=(1,0)),'open','bark'),(lerp(BUM1,F0,.2),'open','bark'),(lerp(BUM1,F0,.4),'open','closed'),(lerp(BUM1,F0,.6),'open','closed'),(lerp(BUM1,F0,.8),'open','closed'),(lerp(BUM1,F0,.95),'open','closed')]
SETS=dict(float=[(drift(i/16),'open','closed') for i in range(16)],blink=[(drift(4/16),'closed','closed')],
 pull1=[(stream(i/8,.5),'open','closed') for i in range(8)],pull2=[(stream(i/8,1),'half' if i==5 else 'open','closed') for i in range(8)],
 fly=[(fly(i/8),'half' if i==6 else 'open','tongue') for i in range(8)],paddle=[(paddle(i/12),'open','tongue') for i in range(12)],paws=PAWS,back=BACK,nose=NOSE,bum=BUM)
SETS['mid']=[(lerp(drift(i/8),fly(i/8),.5),'open','tongue') for i in range(8)]; SETS['pad0']=[(lerp(drift(0),paddle(i/12),.5),'open','tongue') for i in range(12)]
FPS=dict(float=4,blink=4,mid=5,fly=9,pull1=6,pull2=8,paddle=16,pad0=16,paws=24,back=24,nose=24,bum=24)
def one(n,i,a): p,e,mo=SETS[n][i]; return paint(p,a,e,mo,i,len(SETS[n]),FPS[n])
J=json.load(open(SPR+'/'+'wear.json')); IT={e['key']:e for e in J['items']}; c_={}
L=lambda p:c_.setdefault(p,np.array(Image.open(SPR+'/'+p).convert('RGBA')))
def dressed(clip,i):
    q=np.zeros((128,128,4),np.uint8); q[16:112,16:112]=L(f'strips/{clip}.png')[:,i*96:i*96+96]
    for k in KEYS:
        e=IT[k]; r,x,y=e['clips'][clip][3*i:3*i+3]
        if r>=0: X,Y,w,h=e['rects'][r]; sub=q[y+16:y+16+h,x+16:x+16+w]; over(sub,L(e['file'])[Y:Y+h,X:X+w][:sub.shape[0],:sub.shape[1]])
    o=np.zeros((N,N,4),np.uint8); assert not q[0,:,3].any(); o[0:127,4:132]=q[1:]; return o          # body middle (52,57) -> (72,72)
def lift():
    """his paws leave the floor: frame 0 is idle_loop's first, the last flows into `float` frame 0"""
    R=[dressed('idle_loop',0)]; m=30
    for i in range(m):
        hang=plus(STAND,pitch=-3,nf=(8,22,-8),ff=(-4,30,-8),nh=(8,18,16,-28),fh=(0,20,14,-26),atilt=-9,ear=14,tail=-20,head=(-1,2))
        p=lerp(lerp(STAND,hang,ease(i/8)),drift(0),ease((i-9)/(m-10))); R.append(paint(p,0,'open','bark' if 4<i<15 else 'closed',i,m,16))
    return np.stack(R)
PLAY=dict(float=(4,1),blink=(8,0),mid=(8,1),fly=(8.8,1),pull1=(8,1),pull2=(10,1),paddle=(17.4,1),pad0=(17.4,1),paws=(24,0),back=(24,0),nose=(24,0),bum=(24,0),lift=(16,0)); BOUNCE=dict(paws=(2,8),back=(1,4),nose=(1,3),bum=(1,4))
def box(im):
    ys,xs=np.nonzero(im[...,3]>0); l,r,t,b=xs.min(),xs.max()+1,ys.min(),ys.max()+1; f=lambda s,v:int(round(float(v[s].mean())+.5-72))
    return [int(v)-72 for v in(l,t,r,b)]+[f(xs<l+3,ys),f(ys<t+3,xs),f(xs>=r-3,ys),f(ys>=b-3,xs)]
def pack():
    os.makedirs(SPR+'/no_gravity',exist_ok=True); J={}
    for n in PLAY:
        rows=[lift()] if n=='lift' and not os.path.exists(OUT+'/lift.npy') else [np.load(OUT+'/lift.npy')] if n=='lift' else [np.load(f'{OUT}/{n}_{q:02d}.npy') for q in range(15)]
        fr=[(q,i,im,box(im)) for q,r in enumerate(rows) for i,im in enumerate(r)]; at={}; x=y=h=0; wide=1536
        for q,i,im,b in sorted(fr,key=lambda f:-(f[3][3]-f[3][1])):                      # shelves, tallest first
            w,k=b[2]-b[0],b[3]-b[1]
            if x+w>wide: x,y,h=0,y+h+1,0
            at[q,i]=(x,y); x+=w+1; h=max(h,k)
        A=np.zeros((y+h,wide,4),np.uint8)
        for q,i,im,b in fr: X,Y=at[q,i]; A[Y:Y+b[3]-b[1],X:X+b[2]-b[0]]=im[b[1]+72:b[3]+72,b[0]+72:b[2]+72]
        A=A[:,:np.nonzero(A[...,3].any(0))[0].max()+1]; Image.fromarray(A).save(f'{SPR}/no_gravity/{n}.png',optimize=True)
        J[n]=dict(file=f'no_gravity/{n}.png',fps=PLAY[n][0],loop=bool(PLAY[n][1]),frames=len(rows[0]),angles=len(rows))
        if n in BOUNCE: J[n].update(touchFrame=BOUNCE[n][0],leaveFrame=BOUNCE[n][1])
        J[n]['pictures']=[[[*at[q,i],*box(im)] for i,im in enumerate(r)] for q,r in enumerate(rows)]; print(n,A.shape[:2],f"{A.nbytes/1e6:.1f} MB open")
    with open(SPR+'/no_gravity.json','w',newline='\n') as f:
        f.write('{\n  "angleStep": 6,\n  "picture": ["x", "y", "left", "top", "right", "bottom", "touchLeftY", "touchTopX", "touchRightY", "touchBottomX"],\n  "clips": {\n'+',\n'.join(f'    "{n}": '+json.dumps(v,separators=(',',':')).replace('"pictures":[','"pictures":[\n      ').replace(']],[[',']],\n      [[') for n,v in J.items())+'\n  }\n}\n')
if __name__=='__main__':
    if sys.argv[1]=='pack': pack()
    else:
        i,m=map(int,sys.argv[2:4]); os.makedirs(OUT,exist_ok=True)
        for n,q in [(n,q) for n in SETS for q in range(15)][i::m]: np.save(f'{OUT}/{n}_{q:02d}.npy',np.stack([one(n,k,q*6) for k in range(len(SETS[n]))]))

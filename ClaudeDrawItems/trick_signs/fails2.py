"""high five (both paws, falls forward), kiss (looks at you, lies down instead).
Drawn straight at 32 fps. facing(): him turned to you, able to sit and lie down"""
import math, numpy as np
import fails as X
from fails import W,TW,D,A,P,F,Q,S,SN,HF,TR,BS,play,sit,dict_h,rot
import dress as DR, turn3d as T, heads3d as HD, head_turn as HT, look as LK
def strip(n): raise NotImplementedError                              # build.py: the clip's own drawings
sm=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((np.asarray(x,float)-a)/(b-a),0,1))
def bend(p,r,f,breath=0.):
    """where every point of the standing body goes: r = his rear is down, f = his front is down (0-1)"""
    x,y,z,part=p[:,0].copy(),p[:,1].copy(),p[:,2].copy(),p[:,4].astype(int); X0,Y0,Z0=x.copy(),y.copy(),z.copy()
    I=np.interp; q=np.zeros_like(p[:,:3])
    m=part==0; w=sm(36,68,X0); k=f*(1-w)+r*w; yl=92-(92-(Y0+18.5))*(.80-.06*w); yl=np.minimum(yl,91.4)
    sx=X0+(1-f)*r*np.clip((62-X0)/30,0,1)*2.
    q[:,0],q[:,1],q[:,2]=sx,Y0+(yl-Y0)*k-breath*np.clip((66-Y0)/14,0,1)*(1 if breath else 0),Z0*(1+.12*k*np.clip((Y0-50)/14,0,1))
    for pt in(1,2):                                                  # forelegs: elbows on the floor, forearms toward you
        m=part==pt; v=Y0[m]; ax=W._LAX[pt](v); ox=X0[m]-ax; c=I(v,[61,68,81,87],[0,0,1,1])
        lx=np.where(v>88.2,X0[m]-17,I(v,[56,68,81,88],[38,38,26,21.5])+ox*(1-c)); ly=np.where(v>88.2,Y0[m],I(v,[56,61,68,81,88],[76,80,87,88.8,89.3])+ox*c)
        q[m,0]=X0[m]+(lx-X0[m])*f; q[m,1]=Y0[m]+(np.minimum(ly,91.4)-Y0[m])*f; q[m,2]=Z0[m]*(1+.12*f)
    for pt in(3,4):                                                  # hind legs folded, his feet beside him
        m=part==pt; v=Y0[m]; s=1 if pt==3 else -1; ox=X0[m]-W._LAX[pt](v)
        lx=np.where(v>88.2,X0[m]-14,I(v,[55,60,69.5,79,87],[68,66,56,66,62])+ox); ly=np.where(v>88.2,Y0[m],I(v,[55,60,69.5,79,88],[74,78,83,87.5,89.6])); lz=Z0[m]+s*I(v,[55,69.5,80,92],[1.,5.5,6.,6.])
        q[m,0]=X0[m]+(lx-X0[m])*r; q[m,1]=Y0[m]+(np.minimum(ly,91.4)-Y0[m])*r; q[m,2]=Z0[m]+(lz-Z0[m])*r
    m=part>=5; q[m,0]=X0[m]; q[m,1]=np.minimum(Y0[m]+20*r,91.4); q[m,2]=Z0[m]
    return q
def body3(yaw,r,f,tail,lift,curl,breath):
    pts=np.concatenate([T.body_points((0.,0.)),T.legs_points(lift),T.tail_points(*tail)]); g=pts.copy()
    if r or f or breath: g[:,:3]=bend(pts,r,f,breath)
    u,v,d=T.project(g,yaw,curl,0.); px,py=np.floor(np.round(u,4)).astype(int),np.floor(np.round(v,4)).astype(int); ok=(px>=0)&(px<96)&(py>=0)&(py<96)
    px,py,d,q=px[ok],py[ok],d[ok],pts[ok]; o=np.lexsort((np.arange(len(d)),np.round(d,4))); i,j=py[o],px[o]
    zb=np.full((96,96),-1e9); LB=np.zeros((96,96),int); PT=np.full((96,96),-1); U,V,Z=(np.full((96,96),np.nan) for _ in range(3))
    zb[i,j]=d[o]; LB[i,j]=q[o,3].astype(int); PT[i,j]=q[o,4].astype(int); U[i,j],V[i,j],Z[i,j]=q[o,0],q[o,1],q[o,2]
    T._uvw=(U,V,Z,PT.copy(),zb.copy()); DR.SPIN=(yaw,curl,0.); return zb,LB,PT
def facing(yaw=90.,r=0.,f=0.,lead=0.,tilt=0.,hd=0.,hx=0.,wag=0.,lift=None,tl=1.,eyes='open',mouth='closed',curl=0.,breath=0.,nf=0.,ff=0.):
    """yaw: which way his body faces (90 = you); lead: his head further round; tilt: head on one side; hd: head down, px"""
    lift=dict(lift or {}); lift.update({k:-v for k,v in(('nf',nf),('ff',ff)) if v>.3})
    L,edge=T.to_layer(*body3(yaw,r,f,(tl,wag),lift,curl,breath)); psi=(yaw+lead+curl*.8)%360; down=30.5*f+3*r*(1-f)+hd-breath
    pl=180-psi if 90<psi<270 else psi
    if 57<=pl<=90 or 57<=psi<=123:
        right=psi>90; th=0. if abs(psi-90)<5 else 90-pl; u,v,_=HD._rot_pt(LK.CHIN,yaw,curl,0.); u=2*D_CX-u if right else u
        h=D.Layer(sep=False,rim=False); img=HT.build(min(33,th),mouth,eyes,LK.WIDTH); h.paste(img,HT.ANCHOR,(u-hx if right else u+hx,v+down),-tilt if right else tilt); behind=False
        if right: h=HD.flip_layer(h)
    else: h,behind,_=HD.head_layer(psi,yaw,curl,0.,eyes,mouth,down)
    im=D.compose([h,L] if behind else [L,h]); e=edge&~h.mask if not behind else edge; im[e&(im[...,3]>0)]=(3,4,5,255); return im
D_CX=T.CX
# ================================================================ kiss: he'd rather lie down
def lie():
    """from kiss_turn's last frame"""
    i=[0]
    def g(**k):
        n=i[0]; i[0]+=1; a=k.pop('wa',1.); return facing(wag=a*math.sin((15+n/2)*1.6),**k)
    b=dict(yaw=90.,r=0.,f=0.,tilt=0.,hd=0.,mouth='tongue',eyes='open',tl=1.,wa=1.,breath=0.)
    o=play(g,b,(14,dict()),(1,dict(mouth='closed')),(8,dict(wa=.5)),(6,dict(tilt=9.,wa=.3)),(12,dict(wa=.15)),(6,dict(tilt=0.,tl=.8)))
    b=dict(b,mouth='closed',tl=.8,wa=.15)
    o+=play(g,b,(12,dict(r=1.,hd=1.,tl=.3,wa=0.)),(5,dict(hd=0.)),(13,dict(f=1.,hd=-1.)),(3,dict(hd=1.)),(4,dict(hd=0.)),(10,dict()))
    b=dict(b,r=1.,f=1.,tl=.3,wa=0.)
    o+=play(g,b,(2,dict(eyes='closed')),(2,dict(eyes='open')),(14,dict()),(5,dict(eyes='half',hd=1.)),(12,dict(hd=5.)),(3,dict(eyes='closed')),(12,dict(breath=1.)),(16,dict(breath=0.)),(12,dict(breath=1.)),(14,dict(breath=0.)))
    # one eye on you, then gets up again
    o+=play(g,dict(b,hd=5.,eyes='closed'),(2,dict(eyes='half')),(3,dict(eyes='open')),(12,dict()),(9,dict(hd=0.)),(8,dict()),(12,dict(f=0.,hd=0.)),(3,dict()),(10,dict(r=0.,tl=.6)),(3,dict()))
    s=[0]
    def walk(**k):
        n=s[0]; s[0]+=1; p=3.4*max(0,math.sin(n/7*math.pi)); q=3.4*max(0,-math.sin(n/7*math.pi)); return facing(lift={'nf':-p,'fh':-p,'nh':-q,'ff':-q},**k)
    return o+play(walk,dict(yaw=88.,tl=.6,lead=0.),(14,dict(yaw=12.,lead=-6.)))+[BS.stand_frame(tail=('hang',-30)),BS.stand_frame(tail=('hang',-27)),A.idle_frame()]
# ================================================================ high five: with both hands
def raise2(L,elbow,wrist,ang,dark):
    t='_dk' if dark else ''; L.shape(D.capsule(elbow,3.5,wrist,2.6),'tan'+t,1); L.shape(D.capsule((elbow[0]+4,elbow[1]-6),4.8,elbow,3.6),'coat'+t,3); b=L.mask&L.fixed
    L.paste(HF.PAW['up'],HF.PAW_PIV,wrist,ang,shade=.66 if dark else 1.); L.held_up(b,rot((wrist[0]-5,wrist[1]+1.5),wrist,ang),ang,elbow,wrist)
def sit2(lean=0.,dx=0.,dy=0.,a=0.,head=(0.,0.),eyes='open',mouth='closed',ear=0.,tail=(0.,0.),n=None,f=None,front=True):
    """sitting up; n, f: near and far paw in the air (elbow, wrist, paw angle), in his own body"""
    ps=X.Lean(lean,dx,dy); nx,ny=SN.neck(a); nx,ny=nx+head[0],ny+head[1]; V=ps.T
    farl=D.Layer(sep=True,side=True)
    if f: raise2(farl,V(f[0]),V(f[1]),f[2]+lean,True)
    else: F.front_leg(farl,ps,(33,67),(34.5,91),0,0,dark=True,paw='small')
    B=D.Layer(sep=True); B.shape(D.spline([V(p) for p in SN.sit_sil(a,nx*.8 if nx>0 else nx,ny,0.)]),'coat',7)
    B.shape(D.spline([V(p) for p in [(46,51.5),(51,55),(57,61),(62.5,67.5),(67.5,74.5),(71.5,81.5),(72,86),(68,82),(63,75),(57.5,68),(51.5,61.5),(46.5,56)]]),'saddle',8)
    hn=D.Layer(sep=True); c=V((61.5,81.5)); hn.shape(D.ell(c[0],c[1],11.6,9.8),'coat',13); hn.merge_poly([(65,68),(76,72),(76,93),(63,93)])
    tl=SN.tail_layer(*tail); hind=D.Layer(sep=True,side=True); hind.paste(D.HPAW,P.HPAW_PIV,(55+dx,92)); near=D.Layer(sep=True,side=True)
    raise2(near,V(n[0]),V(n[1]),n[2]+lean,False); near.merge_poly([V(p) for p in [(31,50),(48,52),(48,70.2),(35,70.2)]])
    at=V((36+nx,38+ny)); hd=A.head_layer(SN.head_img(eyes,mouth,ear-4-max(0.,a)*.38,0.),at,a+lean); return D.compose([tl,farl,B,hn,hind]+([hd,near] if front else [near,hd]))
def high_five():
    o=strip('high_five_start')+strip('high_five_loop')[:6]*1; E,Wr=HF.ELBOW,HF.WRIST; w=lambda **k:sit2(**k); i=[0]
    N0=(E,Wr,0.); base=dict(a=12.,head=(6.,0.),mouth='tongue',tail=(0.,0.))
    # the other one too! up it comes, and he sits up on his bum
    one=lambda **k:sit(front=True,**k); fold=((34.5,91),0,0)
    o+=play(one,dict(base,arm=(E,Wr,0,'up'),lean=0.,ff=fold),(6,dict(lean=1.)),(4,dict(lean=3.,ff=((33,87.5),-10,1.5))))[1:]
    lo=((31,66),(24,77),-70.); up=((25,63),(10,55),-6.); n1=((29.5,60.5),(14,50),0.); n2=((31,59),(19.5,46),4.)
    o+=play(w,dict(base,lean=4.,n=(E,Wr,0.),f=lo),(4,dict(lean=6.,head=(7.,-.5),f=((27.5,64),(14.5,66),-42.),n=n1)),(5,dict(lean=9.,a=15.,head=(8.5,-1.),f=((25,62.5),(9.5,52.5),2.),n=n2),'out'),(4,dict(lean=9.,f=up)),(8,dict(a=14.,n=n2,f=up)))
    # both up, nothing to stand on: he wobbles, back and forth, further each time
    def wob(**k):
        n=i[0]; i[0]+=1; q=k.pop('q',0.); f,m=k['f'],k['n']; c,s=math.cos(n*.75)*q,math.sin(n*.75)*q
        k['f']=(f[0],(f[1][0]+1.4*c,f[1][1]+3.6*s),f[2]-14*s); k['n']=(m[0],(m[1][0]-1.4*c,m[1][1]-3.6*s),m[2]+14*s); return sit2(**k)
    b=dict(base,a=14.,lean=9.,head=(8.5,-1.),f=up,n=n2,q=0.)
    o+=play(wob,b,(6,dict(lean=13.,q=.4,mouth='closed',tail=(.3,0.))),(8,dict(lean=3.,q=.8,a=8.,ear=10.,tail=(-.4,6.))),(8,dict(lean=15.,q=1.,a=17.,ear=-6.,tail=(.5,0.))),(6,dict(lean=7.,q=1.,a=9.,ear=8.,tail=(0.,6.)),'in'),
        # and over he goes, paws first
        (6,dict(lean=-9.,q=.3,a=1.,head=(1.,2.),ear=20.,eyes='closed',n=((30,61.5),(19.5,57),-30.),f=((27,63),(15,62),-36.),tail=(.2,14.)),'in'),(4,dict(lean=-17.,dy=1.,q=0.,a=-6.,head=(1.,4.),ear=24.,n=((31,64),(23,74),-66.),f=((28,64.5),(18.5,72.5),-64.),tail=(.1,24.)),'lin'))
    r=lambda **k:S.rig(**k); H=dict_h
    o+=play(r,dict(pitch=9,dy=12.,nf=((23,90),-16,.6),ff=((26,89),-16,.6),nh=((66,91),74),fh=((62,90),74),k=1.,u=.1,tail=('hang',-52),head=H(eyes='closed',ear=26,tilt=-6,dy=5,dx=0)),(2,dict(pitch=-1,dy=13.5,nf=((20,89),-14,0),ff=((23,88),-14,0),k=.96,u=.3,tail=('hang',-62),head=H(eyes='closed',ear=28,tilt=-9,dy=6,dx=-1)),'lin'))
    o+=play(r,dict(pitch=-5,dy=14.5,nf=((17,88),-14,0),ff=((21,87),-14,0),nh=((66,91),72),fh=((62,90),72),k=.93,u=.45,tail=('hang',-70),head=H(eyes='closed',ear=28,tilt=-11,dy=7,dx=-1)),
        (2,dict(pitch=-9,dy=17,nf=((14,91),-4,0),ff=((18,90),-4,0),k=.84,u=.75,tail=('hang',-90),head=H(eyes='closed',ear=30,tilt=-13,dy=11,dx=-2)),'lin'),
        (2,dict(pitch=-7,dy=19,nf=((12,91),0,0),ff=((16,90),0,0),nh=((64,91),76),fh=((60,90),76),k=.70,u=1.,tail=('hang',-100),head=H(eyes='closed',ear=-22,tilt=-10,dy=15,dx=-2)),'lin'),
        (4,dict(pitch=-1,dy=18,k=.74,tail=('hang',-84),head=H(eyes='closed',ear=14,tilt=-3,dy=11,dx=-1)),'out'),(4,dict(pitch=0,k=.72,tail=('hang',-58),head=H(eyes='closed',ear=-10,tilt=-8,dy=14,dx=-1)),'in'),
        (12,dict(tail=('hang',-55),head=H(eyes='closed',ear=-8,tilt=-8,dy=14,dx=-1))),(6,dict(head=H(eyes='half',ear=-6,tilt=-8,dy=14,dx=-1))),(8,dict()),
        (9,dict(pitch=1,nf=((22,91),0,0),ff=((19,90),0,0),head=H(eyes='open',ear=10,tilt=0,dy=8))),(6,dict(head=H(eyes='open',ear=14,tilt=7,dy=7))),(10,dict(head=H(eyes='open',ear=10,tilt=8,dy=7))),(6,dict(head=H(ear=8,tilt=-2,dy=8))))
    return o+strip('get_up')

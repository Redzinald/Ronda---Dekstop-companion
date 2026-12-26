"""the hot dog, the harness handle and the box, fixed (skins.md, "Leftovers"), and the clothes' idea of his back and belly on the new body"""
import math, numpy as np
import newdog as W, dress as DR, items as I, items2 as I2, items3, items4
from items import n4, put, seg_dist, curve
I.TOP[:],I.BOT[:]=(lambda S:([min(y for y in _y) for _y in S],[max(_y) for _y in S]))([[y0+(y1-y0)*(x-x0)/(x1-x0) for (x0,y0),(x1,y1) in zip(_S,np.roll(_S,-1,0)) if (x0-x)*(x1-x)<=0 and x0!=x1] for _S in [np.array(W.spline(W.NEWSIL,k=30))] for x in np.clip(np.arange(110),26,75.5)])
def carried(c,a,b,p):
    """standing coordinates carried stiffly by his trunk: turned like the line a-b, hung on the point p; never stretched"""
    A,B,P=c.fwd([a,b,p]); t=math.atan2(B[1]-A[1],B[0]-A[0])-math.atan2(b[1]-a[1],b[0]-a[0]); dx,dy=DR.XX+.5-P[0],DR.YY+.5-P[1]
    return p[0]+dx*math.cos(t)+dy*math.sin(t),p[1]-dx*math.sin(t)+dy*math.cos(t)
def tube_on(c,line,x0,x1,deep):
    """a stiff tube's centre line on this frame: line's points between rest x0 and x1, measured `deep` px further inside him where the warp is
    sure, then one wide bend through them, carried on straight past both ends. Returns signed distance and rest x of every pixel"""
    L=np.array(line); s=np.r_[0,np.cumsum(np.hypot(*np.diff(L,axis=0).T))]; k=(L[:,0]>=x0)&(L[:,0]<=x1); q=L[k]; Q=np.array(c.fwd(q+[0,deep]))
    T=np.gradient(np.array(c.fwd(q+[0,deep])),axis=0); T/=np.hypot(*T.T)[:,None]; T=np.stack([np.convolve(np.pad(T[:,i],6,mode='edge'),np.ones(13)/13,'valid') for i in(0,1)],1); T/=np.hypot(*T.T)[:,None]
    g=1 if c.fwd([(55,60)])[0]@np.array([-T[len(T)//2,1],T[len(T)//2,0]])>c.fwd([(55,50)])[0]@np.array([-T[len(T)//2,1],T[len(T)//2,0]]) else -1
    Q=Q+np.stack([T[:,1],-T[:,0]],1)*deep*g; sk=s[k]; m=sk.mean(); f=[np.polyfit(sk-m,Q[:,i],2) for i in(0,1)]
    t=s-m; lo,hi=sk[0]-m,sk[-1]-m; tc=np.clip(t,lo,hi); C=np.stack([np.polyval(w,tc)+(t-tc)*np.polyval(np.polyder(w),tc) for w in f],1)
    n=np.hypot(*np.diff(C,axis=0).T).sum()/s[-1]; mid=C[np.argmin(np.abs(t))]; C=mid+(C-mid)*np.clip(1/n,.8,1.25)*np.clip(n,.94,1.06)       # as long as it is when he stands
    X,Y=DR.XX+.5,DR.YY+.5; d=seg_dist(X,Y,[tuple(v) for v in C])*g; e=((X[...,None]-C[:,0])**2+(Y[...,None]-C[:,1])**2).argmin(-1); return d,L[e,0]
class Hotdog(I2.Hotdog):
    def paint(self,c):
        if c.spin: return self.spin(c)
        ix={n:i for i,n in enumerate(self.pal)}; V=c.V; above_floor=I2.above_floor
        room=(c.own<=c.b)|(c.near&(np.isin(c.kind,[DR.K_UP,DR.K_THIGH])|(c.ring&(V<64.5)))); room&=above_floor(c,DR.YY)
        d,U=tube_on(c,self.AX,46,68,5.0); e,_=tube_on(c,self.BN,44,68,0.0)
        f=d+3.4; far=room&(np.abs(f)<4.0)&(U>39)&(U<72); sau=room&(np.abs(d)<4.5); bun=room&(np.abs(e)<7.0)
        T=np.full(U.shape,-1); T[far]=ix['b2']; T[far&(np.abs(f)>2.4)]=ix['bh']
        T[sau]=ix['s1']; T[sau&(d<-2.0)]=ix['sh']; T[sau&(d>1.6)]=ix['s2']
        wave=1.5*np.sin(U*2*math.pi/7.2); mu=sau&(np.abs(d+.6-wave)<1.0)&(U>38.5)&(U<74); T[mu]=ix['m1']; T[mu&(d+.6-wave>.45)]=ix['m2']
        T[bun]=ix['b1']; T[bun&(e<-2.6)]=ix['bh']; T[bun&(e<-5.4)]=ix['cr']; T[bun&(e>2.6)]=ix['b2']; T[bun&(e>5.2)]=ix['b3']
        T[bun&(e>-2)&(e<2.4)&(np.mod(np.floor(c.U)*7+np.floor(V)*13,23)==0)]=ix['bh']
        m=T>=0; P=np.array([(*v,255) for v in self.pal.values()],np.uint8); c.out[m]=P[T[m]]
        put(c,sau&~bun&n4(bun),self.pal['s3']); put(c,far&~sau&n4(sau),self.pal['b3']); put(c,n4(m)&~m&room,self.pal['out'])
class Box(I2.Box):
    def paint(self,c):
        if c.spin: return self.spin(c)
        f=I2.frame_of; g=globals()
        def frame_of(c,a,b,t,u): return f(c,(46,56.5),(66,56.5),(56,48.4),(56,64.4))
        C,ex,ey,sx,sy=frame_of(c,0,0,0,0); C=np.array(c.fwd([(50.5,56.5)])[0]); dx,dy=DR.XX+.5-C[0],DR.YY+.5-C[1]; by=(dx*ey[0]+dy*ey[1])/sy; bx=(dx*ex[0]+dy*ex[1])/sx
        back=(c.own==c.b)&(c.U>45)&(c.U<72)&(np.abs(bx)<17); lift=max(0,self.Y0+.4-by[back].min()) if DR.GRAV>0 and back.any() else 0      # it rests on his back, not on his neck
        head=c.head.i if c.head else 99; by=by+lift
        legs=np.isin(c.kind,[DR.K_LOW,DR.K_PAW,DR.K_HIND])&c.near; room=(c.own!=head)&~legs&I2.above_floor(c,DR.YY)
        nk,bk=c.fwd([(36,42),(52,48)])
        if DR.GRAV>0 and nk[1]<bk[1]-2 and not getattr(c.layers[c.b],'lower',0): room&=~((c.own==c.b)&(c.U<44)&(c.V<50))                                                                                # his neck comes out of it
        cut=(((bx+11.6)/5.8)**2+((by-13)/8.4)**2<1)|(((bx-18.6)/6.2)**2+((by-13.4)/9.4)**2<1)
        m=room&(bx>=self.X0)&(bx<=self.X1)&(by>=self.Y0)&(by<=self.Y1)&~cut; P=np.array([(*v,255) for v in self.pal.values()],np.uint8); t=self.Y0-by
        fa=room&(t>0)&(t<4.4)&(np.abs(bx+20.5+t*.9)<1.25); fb=room&(t>0)&(t<4.4)&(np.abs(bx-20.0-t*.9)<1.25)
        c.out[m]=P[self.face(bx,by)[m]]; put(c,fa|fb,self.pal['fl']); al=m|fa|fb; e=n4(al)&~al&room; put(c,e&~cut,self.pal['out']); put(c,m&n4(cut&~al&room),self.pal['ln'])
class Tactical(I2.Tactical):
    def paint(self,c):
        H=I2.Tactical.H; self.H=lambda U,V:np.zeros(U.shape,bool); I2.Tactical.paint(self,c)
        if c.spin: return
        U,V=carried(c,(46,55),(62,55),(51,48.0)); dom=c.own<=c.b; m=dom&H(U,V); put(c,n4(m)&~m&dom,self.pal['out']); put(c,m,self.pal['bk']); put(c,m&(V<44.0),self.pal['web'])
for K_ in(Hotdog,Box,Tactical):
    it=K_(); old=I.BYKEY[it.key]; it.__dict__.update(old.__dict__); I.BYKEY[it.key]=it; I.ITEMS[I.ITEMS.index(old)]=it

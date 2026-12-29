"""what a dog does to a book: muddy prints, bites, drool, hairs, claw marks. Everything in the window's own pixels (380 x 234)"""
import math,random,numpy as np
from PIL import Image,ImageDraw
PX,PY,PW,PH=11,14,330,204
C=lambda c,a=255:(int(c[:2],16),int(c[2:4],16),int(c[4:],16),a)
def put(im,m,c,a=255):
    l=np.zeros((*m.shape,4),np.uint8); l[m]=C(c,a); im.alpha_composite(Image.fromarray(l))
def grid(im): yy,xx=np.mgrid[:im.height,:im.width]; return xx,yy
def oval(im,x,y,rx,ry,rot=0):
    xx,yy=grid(im); c,s=math.cos(rot),math.sin(rot); u=(xx-x)*c+(yy-y)*s; v=-(xx-x)*s+(yy-y)*c; return (u/rx)**2+(v/ry)**2<=1
def grow(m,n=1):
    for _ in range(n): q=np.pad(m,1); m=q[1:-1,1:-1]|q[:-2,1:-1]|q[2:,1:-1]|q[1:-1,:-2]|q[1:-1,2:]
    return m
def worn(m,k,seed): r=np.random.default_rng(seed); return m&(r.random(m.shape)>k)
def pawprint(im,x,y,deg,k=1.,c='8a5c33',a=170,seed=1):
    """deg: the way he walks, 0 is up"""
    q=math.radians(deg); f=lambda u,v:(x+(u*math.cos(q)-v*math.sin(q))*k,y+(u*math.sin(q)+v*math.cos(q))*k); m=np.zeros((im.height,im.width),bool)
    for u,v,rx,ry,t in((0,2.4,3.9,3.1,0),(-2.3,4,2,1.9,0),(2.3,4,2,1.9,0),(-4.7,-1.6,1.45,2.1,-.35),(-1.8,-4.4,1.5,2.3,-.1),(1.8,-4.4,1.5,2.3,.1),(4.7,-1.6,1.45,2.1,.35)): X,Y=f(u,v); m|=oval(im,X,Y,rx*k,ry*k,q+t)
    put(im,worn(m,.10,seed),c,a); e=m&~np.roll(m,(-1,-1),(0,1)); put(im,worn(e,.25,seed+1),'6b4423',int(a*.55))
    for u,v in((-5.4,-4.9),(-2.1,-7.9),(2.1,-7.9),(5.4,-4.9)): X,Y=f(u,v); put(im,oval(im,X,Y,.75,.75),'6b4423',int(a*.8))
def bootprint(im,x,y,deg,k=1.,c='7a4a28',a=165,seed=1):
    q=math.radians(deg); xx,yy=grid(im); u=((xx-x)*math.cos(q)+(yy-y)*math.sin(q))/k; v=(-(xx-x)*math.sin(q)+(yy-y)*math.cos(q))/k; m=((u/4.1)**2+((v+3.6)/5.4)**2<=1)|((np.abs(u)<3.2)&(v>2.6)&(v<7.2)); m&=~((v>1.0)&(v<2.7)); tread=(np.floor((v+20)/1.6)%2==0)&(np.abs(u)<2.6); put(im,worn(m&~tread,.07,seed),c,a); put(im,worn(m&tread,.2,seed+3),c,int(a*.4))
def track(im,P,n,k=1.,side=5.2,fn=pawprint,a0=185,a1=80,seed=3,**o):
    """n prints along a curve, left and right by turns, fainter as the mud wears off"""
    P=np.asarray(P,float); t=np.linspace(0,1,120); m=len(P)-1; B=sum(math.comb(m,i)*((1-t)**(m-i)*t**i)[:,None]*P[i] for i in range(m+1)); s=np.r_[0,np.cumsum(np.hypot(*np.diff(B,axis=0).T))]
    for i in range(n):
        d=s[-1]*(i+.5)/n; x,y=np.interp(d,s,B[:,0]),np.interp(d,s,B[:,1]); j=min(int(np.searchsorted(s,d)),118); dx,dy=B[j+1]-B[j]; L=math.hypot(dx,dy); w=side*k*(1 if i%2 else -1); fn(im,x-dy/L*w,y+dx/L*w,math.degrees(math.atan2(dx,-dy))+(6 if i%2 else -6),k,a=int(a0+(a1-a0)*i/max(1,n-1)),seed=seed+i,**o)
def bite(im,B,teeth=3.4,seed=1,red=True):
    """B: round bites (x, y, r) over the edge of the page. Under it come the next pages, and the cover where he got through"""
    m=np.zeros((im.height,im.width),bool); r=random.Random(seed)
    for x,y,R in B:
        m|=oval(im,x,y,R,R)
        for i in range(int(6.28*R/(teeth*1.75))): q=i*teeth*1.75/R; m|=oval(im,x+R*math.cos(q),y+R*math.sin(q),teeth,teeth)
    pg=np.zeros_like(m); pg[PY:PY+PH,PX+6:PX+PW-6]=1; A=np.array(im); xx,yy=grid(im); m&=pg; inside=[m]
    for _ in range(12):      # inwards from the torn edge; where the bite reaches the end of the page there is no edge
        q=np.pad(inside[-1]|~pg,1,constant_values=True); inside.append(inside[-1]&q[:-2,1:-1]&q[2:,1:-1]&q[1:-1,:-2]&q[1:-1,2:])
    put(im,m,'e9d9b6'); put(im,inside[0]&~inside[1],'8f6a3e'); put(im,inside[1]&~inside[2],'cbb388'); put(im,inside[3]&~inside[4],'a98a5c'); put(im,inside[4]&~inside[5],'dcc79e')
    if red: put(im,inside[5],'5e1616'); put(im,inside[6],'8f2423'); put(im,inside[8],'a82c2a'); r2=np.random.default_rng(seed); put(im,inside[8]&(r2.random(m.shape)<.05),'c43a34')
    else: put(im,inside[6]&~inside[7],'a98a5c'); put(im,inside[7],'d2bb8f')
    return m
def scraps(im,P,seed=2):
    r=random.Random(seed)
    for x,y in P: a=r.uniform(0,3); m=oval(im,x,y,2.6,1.7,a); put(im,grow(m),'8f6a3e'); put(im,m,'fffaf0')
def holes(im,P,leather=False):
    """where a tooth went in"""
    for x,y in P: m=oval(im,x,y,1.5,1.9); put(im,np.roll(m,1,0)|grow(m)&~m,'d8433a' if leather else 'fffaf0',150); put(im,m,'4a1212' if leather else '7a5630',235)
def wet(im,O,seed=1,shine=(),a=120):
    """a puddle of drool: see-through, a rim, shiny"""
    m=np.zeros((im.height,im.width),bool)
    for o in O: m|=oval(im,*o)
    q=np.pad(m,1); i=m&q[:-2,1:-1]&q[2:,1:-1]&q[1:-1,:-2]&q[1:-1,2:]; put(im,m,'b9e0f2',a); put(im,m&~i,'5f93ad',200); hi=i&~np.roll(i,1,0); put(im,hi,'ffffff',210); lo=i&~np.roll(i,-1,0); put(im,lo,'7fb3cc',150)
    for x,y,w in shine: put(im,oval(im,x,y,w,1.2),'ffffff',240)
def drip(im,x,y,n,w=1.3,seed=1):
    """a string of drool with a drop at its end"""
    m=np.zeros((im.height,im.width),bool)
    for j in range(n): m|=oval(im,x+math.sin(j*.35+seed)*.5,y+j,max(.7,w*(1-.55*j/n)),1)
    m|=oval(im,x+math.sin(n*.35+seed)*.5,y+n+1.4,2.3,3); e=grow(m)&~m; put(im,e,'5f93ad',150); put(im,m,'c4e4f2',235); put(im,m&~np.roll(m,1,1)&~np.roll(m,2,1),'ffffff',230)
def hair(im,P,seed=1,n=5):
    """a little tuft he lost: a few curved hairs lying across each other"""
    r=random.Random(seed); d=ImageDraw.Draw(im)
    for x0,y0 in P:
        base=r.uniform(-.7,.7)
        for _ in range(n):
            a=base+r.uniform(-.5,.5); b=r.choice((-1,1))*r.uniform(.05,.13); L=r.randint(9,14); x=x0+r.uniform(-3,3)-math.cos(a)*L/2; y=y0+r.uniform(-2.4,2.4)-math.sin(a)*L/2; c=C(r.choice(['4d5866','66748a','39434f','8896a6','b56f3b']))
            for _ in range(L): d.point((round(x),round(y)),c); x+=math.cos(a); y+=math.sin(a); a+=b
def teethmark(im,x,y,k=1.,rot=0.,leather=False):
    """the print of his teeth: two rows, the long ones at the corners"""
    P=[]
    for s in(-1,1):
        for i in range(6): q=(i-2.5)/2.5; u=11*q; v=s*(5.6+3.4*(1-q*q)); P.append((x+(u*math.cos(rot)-v*math.sin(rot))*k,y+(u*math.sin(rot)+v*math.cos(rot))*k,2.0 if i in(1,4) else 1.35))
    for X,Y,R in P: m=oval(im,X,Y,R*.85*k,R*1.15*k,rot); put(im,np.roll(m,1,0)&~m,'d8433a' if leather else 'fffdf6',200); put(im,m,'4a1212' if leather else '7a5630',240); put(im,m&~np.roll(m,1,0),'2e0a0a' if leather else '5e3f20',240)
def claws(im,x,y,n=3,L=22,ang=2.0,gap=5,seed=1):
    """scratches through the top sheet"""
    r=random.Random(seed)
    for i in range(n):
        l=L*r.uniform(.8,1.1); X,Y=x+i*gap,y+r.uniform(-2,2); m=np.zeros((im.height,im.width),bool)
        for j in range(int(l*2)): q=j/(l*2); m|=oval(im,X+math.cos(ang)*j/2,Y+math.sin(ang)*j/2,.35+1.0*math.sin(math.pi*min(1,q*1.15+.04))**.7,.8)
        put(im,np.roll(m,1,1)&~m,'fffaf0',255); put(im,m,'c2a878'); put(im,m&~np.roll(m,1,1),'94713f')
def crumbs(im,P,seed=4):
    r=random.Random(seed)
    for x,y in P: m=oval(im,x,y,r.uniform(1,2),r.uniform(.9,1.5),r.uniform(0,3)); put(im,grow(m)&~m,'5e3a20',230); put(im,m,r.choice(['a5642f','c98a48','8a5228']))

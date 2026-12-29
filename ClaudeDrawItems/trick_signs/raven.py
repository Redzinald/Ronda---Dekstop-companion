"""a raven flying past, seen from the side, flying right. 72x76, 10 frames a flap at 32 fps, body middle at (36, 40).
The wings are flat shapes in 3-D (arm and hand hinged at the wrist), seen from a little above"""
import math, numpy as np
from PIL import Image, ImageDraw
W_,H_,Z=72,76,8; CX_,CY_=36,40
INK=(3,4,5); B=[(13,15,22),(22,26,37),(34,41,58),(52,64,88),(84,102,132)]; VI=(48,42,66); BK=[(28,30,36),(52,55,63),(92,97,106)]
def cr(p,k=8,closed=True):
    n=len(p); o=[]
    for i in range(n if closed else n-1):
        a,b,c,d=(np.array(p[(i+j)%n] if closed else p[min(n-1,max(0,i+j))],float) for j in(-1,0,1,2))
        for t in np.linspace(0,1,k,endpoint=False): o.append(tuple(.5*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3)))
    return o
def mask(poly):
    im=Image.new('L',(W_*Z,H_*Z),0); ImageDraw.Draw(im).polygon([((x+CX_)*Z,(y+CY_)*Z) for x,y in poly],fill=255)
    return np.asarray(im.resize((W_,H_),Image.BOX))>118
def wing(phase,side,glide=0.):
    """feathers back to front: (polygon, colour index). side 1 = near, -1 = far"""
    p=2*math.pi*phase; arm=math.radians(12+34*math.cos(p)); hand=math.radians(6+50*math.cos(p-.6)); fold=max(0,-math.sin(p-.35))*0+max(0,math.sin(p+math.pi))*.55      # on the way up the hand folds back
    if glide: arm=arm*(1-glide)+math.radians(14)*glide; hand=hand*(1-glide)+math.radians(4)*glide; fold*=1-glide
    el=math.radians(17)
    def P3(s,c):
        a=min(s,12.); h=max(0.,s-12.)*(1-.30*fold); up=a*math.sin(arm)+h*math.sin(hand); out=a*math.cos(arm)+h*math.cos(hand); x=2.5+c-max(0,s-12)*(.12+.5*fold)
        return x,-2.2-up*math.cos(el)+side*out*math.sin(el)
    F=[]; lead=[(0,4.5),(6,6.6),(12,7.4),(17,6.2)]
    tips=[(33.5,-.5),(33,-5.6),(30,-10.2),(25.5,-13.),(20.5,-13.6)]; roots=[(17,5.6),(16,3.6),(15,1.8),(14,.2),(13,-1.2)]
    for i in range(4,-1,-1):                                          # the five fingers
        (s1,c1),(s0,c0)=tips[i],roots[i]; d=np.array((s1-s0,c1-c0)); n=np.array((-d[1],d[0]))/np.hypot(*d); w0,w1=2.1,.95
        q=[np.array((s0,c0))+n*w0,np.array((s0,c0))+d*.6+n*w0*.8,np.array((s1,c1))+n*w1*.4,np.array((s1,c1))-n*w1*.5,np.array((s0,c0))+d*.58-n*w0*.7,np.array((s0,c0))-n*w0]
        F.append(([P3(*v) for v in q],1+(i%2)))
    for i in range(6,-1,-1):                                          # arm feathers
        s=1.+i*2.2; q=[(s-1.6,1.),(s-1.5,-8.2-.35*i),(s+.2,-9.6-.3*i),(s+1.5,-8.4-.35*i),(s+1.6,1.)]; F.append(([P3(*v) for v in q],1+(i%2)))
    F.append(([P3(*v) for v in [(0,4.5),(6,6.6),(12,7.4),(17,6.2),(21,2.8),(16,.6),(10,-2.6),(4,-3.2),(0,-3.)]],2))                    # the coverts over them
    F.append(([P3(*v) for v in [(0,4.6),(6,6.7),(12,7.5),(17,6.3),(16,4.6),(11,5.),(5,4.2),(0,2.4)]],3)); return F
def frame(phase,glide=0.):
    out=np.zeros((H_,W_,4),np.uint8); dy=-1.4*math.sin(2*math.pi*phase-.4)*(1-glide)
    sh=lambda poly:[(x,y+dy) for x,y in poly]
    def part(polys,dark=1.):
        """a group with one ink line round it"""
        rgb=np.zeros((H_,W_,3),float); m=np.zeros((H_,W_),bool)
        for poly,c in polys: k=mask(sh(poly)); rgb[k]=c if isinstance(c,tuple) else B[c]; m|=k
        r=np.zeros_like(m); r[1:]|=m[:-1]; r[:-1]|=m[1:]; r[:,1:]|=m[:,:-1]; r[:,:-1]|=m[:,1:]; r&=~m
        out[r]=(*INK,255); out[m,:3]=(rgb[m]*dark).astype(np.uint8); out[m,3]=255
    part(wing(phase,-1,glide),.72)
    part([(cr([(-9,-1.5),(-15,-3),(-21,-2.2),(-24.5,.2),(-22,2.4),(-16,2.8),(-9,2.4)]),1),([(-10,-.6),(-22,-1.6),(-23.5,.2),(-10,.6)],2),([(-10,1.),(-20,1.4),(-19,2.2),(-10,2.)],0)])      # wedge tail
    body=cr([(-11,-1.2),(-5,-3.4),(2,-4.4),(8,-5.),(12.5,-6.2),(16.2,-5.6),(18,-3.4),(17,-.8),(14.8,1.2),(14.2,3.2),(12,2.8),(10.4,4.4),(3,5.),(-4,4.2),(-9.5,2.2)])
    part([(body,1),(cr([(-8,-1),(-3,-3),(3,-3.8),(8,-4.4),(6,-1.4),(0,-.4),(-6,.4)]),2),(cr([(9.5,-4.8),(12.6,-5.8),(15.6,-5.),(15,-3.8),(11.5,-3.4)]),3),(cr([(10,.8),(13.4,-.4),(13.8,1.),(11,2.6)]),2),(cr([(-4,2.6),(2,3.4),(7,2.6),(3,4.4),(-2,3.9)]),0)])
    part([(cr([(16.2,-5.6),(20,-5.3),(23.2,-4.),(25,-1.6),(24.6,-.4),(22.6,-1.4),(20,-.7),(16.4,-.6)]),0 if 0 else BK[0]),([(17,-4.8),(20,-4.5),(22.8,-3.3),(20.4,-3.3),(17,-3.7)],BK[1])])
    px=lambda x,y,c:out.__setitem__((int(round(CY_+y+dy)),int(round(CX_+x))),(*c,255))
    px(15,-4,(210,214,220)); px(14,-4,INK); px(19,-5,BK[2]); px(20,-4,BK[2])
    part(wing(phase,1,glide)); return out
def flap(n=10): return [frame(i/n) for i in range(n)]

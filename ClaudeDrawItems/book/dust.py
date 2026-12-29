"""Real dust: it lies under the book, and when the book hits the ground the air pressed out from below shoots all of it to the sides, fast and along the ground. Seen from above.
700 000 fine particles in uneven gusts: each one starts at the book's edge, flies out, is slowed by the air and curls. Blurred by its own speed, lit from the upper left.
python3 ClaudeDrawItems/book/dust.py -> src/App/Assets/Book/dust.webp: 20 frames of 720 x 550 (the art's own size, 2 screen pixels each), 5 in a row, see-through, the book's middle in the middle. It's drawn UNDER the book."""
from paths import *
import numpy as np,cv2,math,os,time
from PIL import Image
DW,DH,DN,COL=720,550,20,5; CX,CY=360,275; hw,hh=80,104; R=np.random.default_rng(8); OUT=ASSETS+'Book/dust.webp'; F=np.float32
B=lambda a,s:cv2.GaussianBlur(a.astype(F),(0,0),s); yy,xx=np.mgrid[:DH,:DW].astype(F)
TAU=2.3                                                   # frames: how fast the blast is over. After 3 frames (a tenth of a second) three quarters of the way is done
def ring(f_,p,n=2048):
    q=np.zeros(n); a=np.linspace(0,2*np.pi,n,False)
    for f in f_: q+=R.uniform(.6,1)*np.cos(f*a+R.uniform(0,6.3))/f**p
    return (q-q.min())/np.ptp(q)
def edge(q):
    """points on the book's outline (q 0..1) and the way out from there; it fans out at the corners"""
    d=q*4*(hw+hh); x=np.zeros_like(d); y=x.copy(); nx=x.copy(); ny=x.copy(); o=0
    for n,(x0,y0,ax,ay,bx,by) in ((2*hw,(-hw,-hh,1,0,0,-1)),(2*hh,(hw,-hh,0,1,1,0)),(2*hw,(hw,hh,-1,0,0,1)),(2*hh,(-hw,hh,0,-1,-1,0))):
        m=(d>=o)&(d<o+n); k=(d[m]-o)/n*2-1; k=np.sign(k)*np.abs(k)**.72; e=(k+1)/2*n; w=k*np.abs(k)**.9*math.pi/4; x[m]=x0+ax*e; y[m]=y0+ay*e; nx[m]=bx*np.cos(w)+ax*np.sin(w); ny[m]=by*np.cos(w)+ay*np.sin(w); o+=n
    return x,y,nx,ny
gust=.62*ring((2,3,5,8,13),.4)+.38*ring((21,34,47,60),.15); gust=(gust-gust.min())/np.ptp(gust)
def puffs(n,m,lo,hi,r0,r1,pw):
    """n clouds of m particles: where they start, which way and how far they fly, and the particle's place in its cloud (clouds of clouds)"""
    q=R.random(n); x,y,a,b=edge(q); g=gust[(q*2048).astype(int)]; t=R.normal(0,.13,n); a,b=a*np.cos(t)-b*np.sin(t),a*np.sin(t)+b*np.cos(t)
    far=(lo+(hi-lo)*R.random(n)**pw)*(.52+.62*g)*(1-.26*np.abs(b)); r=R.uniform(r0,r1,n)*(.55+.6*far/hi); K=7
    sa,sr=R.uniform(0,6.3,(n,K)),R.random((n,K))**.6*.95; sub=np.stack([np.cos(sa)*sr,np.sin(sa)*sr],-1); sz=R.uniform(.20,.55,(n,K)); k=R.integers(0,K,(n,m)); i=np.arange(n)[:,None]
    o=sub[i,k]+R.normal(0,1,(n,m,2))*sz[i,k][...,None]*.72; e=lambda v:np.repeat(v,m).astype(F)
    return [e(x),e(y),e(a),e(b),e(far),e(r),o[...,0].ravel().astype(F),o[...,1].ravel().astype(F),(far.repeat(m)*R.normal(0,.05,n*m)).astype(F)]
P=[np.concatenate(z) for z in zip(puffs(620,820,70,205,14,30,.6),puffs(560,240,60,215,6,13,.75),puffs(200,560,55,180,30,50,.8))]; N=len(P[0]); J_=R.normal(0,1,N).astype(F); print(N,'particles')
def curl(s,a):
    n=B(R.normal(0,1,(DH+200,DW+200)),s); u,v=cv2.Sobel(n,cv2.CV_32F,0,1),-cv2.Sobel(n,cv2.CV_32F,1,0); k=a/np.hypot(u,v).std()/1.6; return u*k,v*k
C=[curl(5,1.1),curl(11,2.9),curl(24,6.5)]; grain=[B(R.normal(0,1,(DH,DW)),.7) for _ in range(DN)]
n=2400; q=R.random(n); x,y,a,b=edge(q); t=R.normal(0,.12,n); G=dict(x=x,y=y,a=a*np.cos(t)-b*np.sin(t),b=a*np.sin(t)+b*np.cos(t),far=np.minimum(R.gamma(4,46.,n),330)*(.6+.6*gust[(q*2048).astype(int)]),g=R.uniform(.35,1,n),life=R.integers(6,17,n),c=R.integers(0,3,n)); frames=[]; t0=time.time()
way=lambda t,tau=TAU:1-np.exp(-np.maximum(t,0)/tau)+.017*np.maximum(t,0)
for f in range(DN):
    x,y,a,b,far,r,ox,oy,df=P; t=f+.75-R.random(N).astype(F)*.55                       # the shutter is open for half a frame
    w=way(t); e0=np.exp(-t/1.6); d=np.abs(far+df*(1+5.5*e0))*w; tw=J_*.16*e0; a,b=a-b*tw,b+a*tw; rr=r*(.30+.70*(1-np.exp(-t/2.6)))*(1+.022*t); st=1+far*np.exp(-t/TAU)/TAU/75   # stretched along its way while it's fast
    al,ac=ox*rr*st,oy*rr/np.sqrt(st); X=CX+x*.97+a*d+a*al-b*ac; Y=CY+y*.97+b*d+b*al+a*ac
    A=min(1,(f+.5)/8)*1.1
    for u,v in C:                                                                      # the air curls more the longer it goes on
        i,j=np.clip(Y+100,0,DH+199).astype(int),np.clip(X+100,0,DW+199).astype(int); X,Y=X+u[i,j]*A,Y+v[i,j]*A
    i0,j0=np.floor(Y-.5),np.floor(X-.5); fy,fx=Y-.5-i0,X-.5-j0; h=np.zeros(DW*DH)
    for di in(0,1):
        for dj in(0,1): I,J=(i0+di).astype(int),(j0+dj).astype(int); ok=(I>=0)&(I<DH)&(J>=0)&(J<DW); h+=np.bincount((I[ok]*DW+J[ok]),((fy if di else 1-fy)*(fx if dj else 1-fx))[ok],DW*DH)
    h=h.reshape(DH,DW).astype(F)/6.; sm=B(h,1.0+.05*f); sm*=(.62,.85,1)[min(f,2)]; th=sm*.72+B(h,.55)*.28; fade=1 if f<5 else max(0,1-(f-4)/(DN-6))**1.2
    al=(1-np.exp(-1.5*th))*.95*fade; al*=np.clip(np.minimum.reduce([xx,DW-xx,yy,DH-yy])/40,0,1)**.8
    s1,s2=B(h,2.4),B(h,5.5); sl=lambda q:(cv2.Sobel(q,cv2.CV_32F,1,0)+cv2.Sobel(q,cv2.CV_32F,0,1))/8/(q+.35); lit=np.clip(.60+sl(s1)*1.2+sl(s2)*2.7-np.clip(B(h,12)-.5,-.4,1.4)*.13+grain[f]*.05,0,1)[...,None]
    D_,M_,L_=(np.array(c,F) for c in((132,108,78),(194,168,129),(238,223,194))); o=np.dstack([np.where(lit<.5,D_+(M_-D_)*lit*2,M_+(L_-M_)*(lit*2-1)),al*255])
    for i in np.nonzero(f<G['life'])[0]:                                               # single grains, streaks while they're fast
        d0,d1=(G['far'][i]*way(f+q,2.9) for q in(.3,.8)); n=int(max(1,min(9,(d1-d0)/2)))
        for j in range(n):
            e=d1-(d1-d0)*j/n; X,Y=int(CX+G['x'][i]+G['a'][i]*e),int(CY+G['y'][i]+G['b'][i]*e)
            if 0<=X<DW and 0<=Y<DH: k=G['g'][i]*min(1,(G['life'][i]-f)/5)*.85*(1-j/n*.8); o[Y,X,:3]=o[Y,X,:3]*(1-k)+np.array(((104,82,56),(160,133,95),(226,208,174))[G['c'][i]])*k; o[Y,X,3]=max(o[Y,X,3],o[Y,X,3]*(1-k)+255*k)
    o[...,3]=np.round(o[...,3]/8)*8; o[...,:3]=np.round(o[...,:3]/8)*8; o[o[...,3]<8]=0; frames.append(np.clip(o,0,255).astype(np.uint8))
print('made in',round(time.time()-t0,1),'s')
S=Image.new('RGBA',(DW*COL,DH*(DN//COL)),(0,0,0,0))
for f,a in enumerate(frames): S.paste(Image.fromarray(a),(DW*(f%COL),DH*(f//COL)))
S.save(OUT,quality=80,alpha_quality=75,method=4)

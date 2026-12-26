"""Scratch: the play bow in the new look. The rump and back legs are the approved standing ones; the front goes down onto the elbows."""
import numpy as np, math
import neck as N, fur as F, heads3b as B, paws as PW
from fur import *
from scipy.interpolate import RBFInterpolator as RBF
F.SIL=N.sil(N.NAPE[1],N.THR[1])
def head(mouth='tongue',tilt=0):
    c=hp('open','closed'); t=hp('open',mouth); o=B.detail(1,1,True); d=(c!=t).any(-1); o[d]=t[d]
    return o
class Pose:
    def __init__(s,sil,pairs):
        s.sil=sil; a=np.array([p[0] for p in pairs],float); b=np.array([p[1] for p in pairs],float); s.f=RBF(a,b,kernel='thin_plate_spline',smoothing=.5)
        g=np.array([(x,y) for y in range(97) for x in range(97)],float); s.M=s.f(g).reshape(97,97,2)
    def st(s,x,y): return s.M[int(y),int(x)]                                  # where this spot of his coat is when he stands
    def tone(s,x,y): u,v=s.st(x,y); r,l=N.body_tone(u,v); return ('coat',1.8+(sm(x,y,6,3,4)-.5)*2) if r=='rust' and v<56 else (r,l)
    def flow(s,x,y):
        x,y=min(int(x),95),min(int(y),95); J=np.stack([s.M[y,x+1]-s.M[y,x],s.M[y+1,x]-s.M[y,x]],1); u,v=s.M[y,x]
        d=np.array(blend(FLOW,u,v)); 
        try: r=np.linalg.solve(J+np.eye(2)*1e-3,d)
        except np.linalg.LinAlgError: return 1,.2
        return (r[0],r[1]) if abs(r).sum()>1e-6 else (1,.2)
    def where(s,x,y):
        x,y=s.st(x,y)
        if x<33 or y>68: return 0
        w=.35+.65*math.exp(-((x-38)**2/60+(y-60)**2/70))+.55*math.exp(-((x-58)**2/110+(y-58)**2/26))
        if y<51: w*=.3
        if x>66: w*=.6
        return w*(.25+1.3*sm(x,y,14,5,4))
def foreleg(el,wr,paw,sh,seed,r=(3.9,2.5)):
    """forearm lying forward along the floor; paw: (left end of the foot, sole row)"""
    L=Layer(sep=True,rim=False); m=rasterize(capsule(el,r[0],wr,r[1])); ax=np.array(wr)-np.array(el); n=np.hypot(*ax); ax=ax/n
    f=N.front_tone(38.6)
    def t(x,y):
        p=np.array([x,y])-el; u=(p@ax)/n; w=p@np.array([ax[1],-ax[0]]); return f(38.6-w,69.5+u*14)
    fur(L,m,lambda x,y:(ax[0],ax[1]+.12),t,seed,dens=.5,ln=(2,4),sh=sh,contrast=.8)
    x0,y0=paw; rows=[(1,"7665"),(0,"776554"),(0,"76t5t4"),(0,"65T5T4")]              # the little foot, toes forward
    for j,(o,s) in enumerate(rows):
        for i,ch in enumerate(s):
            x,y=x0+o+i,y0-3+j
            c=px('cream',1.6,sh) if ch=='t' else px('cream',0,.72) if ch=='T' else px('cream',int(ch)-1+(rnd(x,y,61)-.5)*1.2,sh)
            L.rgba[y,x]=(*c,255); L.mask[y,x]=True; L.fixed[y,x]=False
    return L
def hindleg(dx,sh,seed,yp):
    L=F.hind(dx,yp,sh,seed); return L
def tail(c,w,seed=31):
    L=Layer(sep=True,rim=False); a,b=[],[]
    for i,(x,y) in enumerate(c):
        p,q=c[max(0,i-1)],c[min(len(c)-1,i+1)]; dx,dy=q[0]-p[0],q[1]-p[1]; n=math.hypot(dx,dy)
        a.append((x+dy/n*w[i],y-dx/n*w[i])); b.append((x-dy/n*w[i],y+dx/n*w[i]))
    m=rasterize(spline(a+b[::-1])); C_=np.array(spline(c,closed=False,k=8)); Tn=np.gradient(C_,axis=0)
    near=lambda x,y:int(((C_-(x,y))**2).sum(1).argmin())
    def t(x,y):
        d=near(x,y)/len(C_)
        if d+(rnd(x,y,3)-.5)*.3>.62: return 'white',3.7+(sm(x,y,4,2,3)-.5)*2.4
        return 'coat',3.4+F.LIGHT*.8+d*4+(sm(x,y,4,2.5,3)-.5)*3
    fl=lambda x,y:tuple(Tn[near(x,y)]+1e-6)
    fur(L,m,fl,t,seed,dens=.55,ln=(3,5)); guard(L,m,fl,lambda x,y:.8 if near(x,y)/len(C_)<.6 else 0,32,7,(3,4)); return L
SIL1=[(38,57.2),(41.4,59.2),(45.6,60),(50.5,57.6),(55.5,53.6),(60.5,50.2),(65.5,48.6),(70,49.4),(73.4,52),(76,56.4),(77,61),(75.6,66.4),(72,70),(67,70.6),(64.4,71.2),(60.7,74.7),(57.3,79),(53.8,83.3),(49.4,87.4),(43,89),(36,87.8),(32,83),(30.4,77),(30.6,71),(32.4,65),(34.5,59)]
PAIR1=[((70,49.4),(70,49)),((77,61),(77,61)),((76,56),(76,56)),((67,70.6),(67,70.6)),((64.4,71.2),(62,67)),((60.5,50.4),(60,47.8)),((52,58),(51,47.8)),((45.6,61.4),(45,47.4)),((38.5,56.5),(37.5,41)),
       ((60,77),(56,66)),((54.8,83.6),(50,67.8)),((47,88.6),(44,70.8)),((36,87.6),(33,72)),((31,81),(26,67)),((30.4,75),(24.4,60)),((32,66),(27,51.6)),((40,74),(35,59))]
def legs_paws(a,shift=0):
    """the approved little back paws"""
    for rows,sh in((PW.HFAR,.6),(PW.HNEAR,1.0)):
        for y,(x0,s) in rows.items():
            for i,ch in enumerate(s):
                x=x0+i; c=(3,4,5) if ch=='#' else px('cream',1.6,sh) if ch=='t' else px('cream',0,.72) if ch=='T' else px('cream',int(ch)-1+((rnd(x,(y+x%2)//2,61)-.5)*(2.6 if y<88 else 1.2)),sh)
                a[y,x]=(*c,255)
    return a
def bow(sil,pairs,head_at,tilt,tl,near=((45.4,85.4),(31.5,88.8),(24,91)),far=((37,83.4),(24.6,87.6),(17,90)),mouth='tongue'):
    P_=Pose(sil,pairs)
    T=tail(*tl); ff=foreleg(*far,.62,21); fh=F.hind(-5.6,91,.58,22)
    Bd=Layer(sep=True,rim=False); m=rasterize(spline(sil)); fur(Bd,m,P_.flow,P_.tone,11,dens=.45,ln=(3,5),contrast=.8)
    guard(Bd,m,P_.flow,P_.where,12,36,(3,5),hi=(7.6,8.4,9)); guard(Bd,m,P_.flow,P_.where,13,34,(2,4),hi=(5,6,7))
    nh=F.hind(0,92,1,24); nh.merge_poly([(60,52),(80,52),(80,67),(74,68.5),(60,69)])
    nf=foreleg(*near,1,23); e=near[0]; nf.merge_poly([(e[0]-6,e[1]-8),(e[0]+10,e[1]-8),(e[0]+10,e[1]+1.6),(e[0]+1,e[1]+2.4),(e[0]-3,e[1]+1)])
    H=Layer(sep=False,rim=False); H.paste(head(mouth),(28,29),head_at,tilt)
    a=compose([T,ff,fh,Bd,nh]); hm=np.zeros((96,96),bool)
    a[86:96,60:82]=0; a[85,60:69]=0; legs_paws(a)
    U=Layer(sep=True,rim=False); U.rgba=a.copy(); U.mask=a[...,3]>0; U.fixed=U.mask.copy(); U.merge[:]=True
    return compose([U,nf,H])
TAIL1=([(73.5,52),(76.6,46.4),(79.6,40.4),(80.8,34),(79,28),(75.4,24.4)],[2.0,2.6,3.1,3.3,2.7,.7])
# 2: ready to pounce. Head low between the paws, looking up at you, one front paw reaching, tail curled over
SIL2=[(37.6,63.6),(41,64.6),(45.6,63),(50.5,59),(55.5,54.4),(60.5,50.6),(65.5,48.6)]+SIL1[7:19]+[(36.4,88),(32.4,85.4),(30.6,81),(30.8,76),(32.4,71),(34.4,67)]
PAIR2=[(a,b) for a,b in PAIR1 if b not in((45,47.4),(37.5,41),(27,51.6),(24.4,60),(35,59))]+[((45.6,64.8),(45,47.4)),((37.6,64),(37.5,41)),((32,71.5),(27,51.6)),((30.6,78.5),(24.4,60)),((40,77),(35,59))]
TAIL2=([(73.5,52),(77,46.8),(79.4,40.6),(78.6,34.4),(74.8,30.4),(70,29.6)],[2.0,2.6,3.1,3.3,2.7,.7])
if __name__=='__main__':
    from PIL import Image
    a=bow(SIL1,PAIR1,(37,58),0,TAIL1); np.save('bow1.npy',a)
    b=bow(SIL2,PAIR2,(35,66),0,TAIL2,near=((45.4,85.6),(30,88.8),(21,91)),far=((36,85),(23,87.8),(14,90)),mouth='closed'); np.save('bow2.npy',b)
    o=Image.new('RGBA',(1560,720),(178,212,150,255))
    for i,x in enumerate((a,b)): o.alpha_composite(Image.fromarray(x).crop((0,18,96,96)).resize((768,624),0),(i*780,40))
    o.save('z.png')

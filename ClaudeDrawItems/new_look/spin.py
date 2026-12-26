# ---------------------------------------------------------------- turning round in 3-D: the approved body, coat, legs and tail in every direction
import turn3d as T
def _sil(neck=(0.,0.)):
    o=[]
    for x,y in NEWSIL:
        if x<41 and y<52: k=1.0 if y<46 else .8; x,y=x+neck[0]*k,y+neck[1]*k
        o.append((x,y))
    return o
T._sil=_sil
for _k,(j,z,r) in list(T.LEGS.items()): T.LEGS[_k]=(j,z,[r[0]+.2,r[1]+.2,2.9,2.4])
_TP=[None]
def tail_points(lift=1.0,wag=0.0):
    pts=[np.array([73.,52.5,0.])]; a0=math.radians(-25+60*lift); bend=math.radians(55*lift-20); n=9
    for k in range(1,n):
        s=k/(n-1); a=a0+bend*s; p=pts[-1][:2]+2.55*np.array([math.cos(a),-math.sin(a)]); pts.append(np.array([p[0],p[1],wag*9*s**1.3]))
    _TP[0]=np.array(pts); return T.tube([tuple(p) for p in pts],[2.0,2.5,2.8,3.0,3.1,3.0,2.7,2.0,.9],None,6,0.,labels=[1]*8)
T.tail_points=tail_points
def _sheet(tone,flow,seed,y0,y1):
    L=_PL(sep=True,rim=False); m=np.zeros((96,96),bool); m[y0:y1,30:66]=True; fur(L,m,flow,tone,seed,dens=.5,ln=(3,5),contrast=.8); guard(L,m,flow,lambda x,y:0 if tone is _chest and 50<y<70 and abs(x-47.5)<8 else .5*(.3+1.2*sm(x,y,14,5,4)),seed+1,20,(3,4),hi=(6.6,7.4,8)); return L.rgba[...,:3].copy()
def _chest(x,y):
    u=abs(x-48+.5); j=(rnd(x,y//3,41)-.5)*2
    if y<51+(rnd(x,0,4)-.5): return ('rust',3.0+(sm(x,y,9,2.5,4)-.5)*2) if u<4.5 and y>47 else ('coat',2.6+(sm(x,y,6,3,4)-.5)*3)
    if 60.5+(rnd(x,1,4)-.5)*2<y<69.5+j*.4 and u<7.6+j*.5: return ('coat',1.8) if u<.9 else ('rust',3.5-.25*max(0,u-4)+(sm(x,y,9,2.5,4)-.5)*2)
    k=max(0.,min(1.,(8.4+j-u)/3)); v=4.2+(sm(x,y,6,3,4)-.5)*3; return 'coat',v*(1-k)+(1.4+(sm(x,y,6,3,4)-.5)*2)*k
def _rump(x,y):
    u=abs(x-48+.5); v=(2.3 if y<53 else 4.0)+(sm(x,y,3,4.5,2.6)-.5)*3.2-.12*max(0,u-6)
    if y>66+(rnd(x,2,4)-.5)*3 and u<5: return 'rust',3.0+(sm(x,y,9,2.5,4)-.5)*2
    return 'coat',v
CHESTS=_sheet(_chest,lambda x,y:((x-47.5)*.06,1),51,38,76); RUMP=_sheet(_rump,lambda x,y:((x-47.5)*.05,1),53,38,76)
_LAX={1:lambda v:np.interp(v,[61,68,81,87,91],[38.5,38.5,38.5,39,38.4]),2:lambda v:np.interp(v,[60,67,80,86,91],[33.5,33,32,31.9,31.8]),
      3:lambda v:np.interp(v,[60,69.5,79,87,91],[70,64.5,71,73.5,72.4]),4:lambda v:np.interp(v,[59,68.5,78,86,91],[66,60.5,66,68.5,67.4])}
_LZ={1:5.6,2:-5.6,3:6.2,4:-6.2}
def spin_paint(c):
    yaw,curl,dy=c.yaw; o=c.out; b=c.b; at=lambda S,y,x:S[int(np.clip(round(y),0,95)),int(np.clip(round(x),0,95))]
    ys,xs=np.nonzero((c.own==b)&~c.ring&(c.plain[...,3]>0)&np.isfinite(c.U)); K0=np.array(D.spline(TC,closed=False)); box={}
    for y,x in zip(ys,xs):
        u,v,z,p=c.U[y,x],c.V[y,x],c.Z[y,x],int(c.part[y,x]); a=math.radians(yaw+curl*np.clip((T.CX-u)/26.,-1.2,1.2)); ca,sa=math.cos(a),math.sin(a)
        if p==0:
            hw=float(np.interp(u,[25,28,33,40,48,56,62,68,73,77.5],[7,9.2,10.6,10.8,9.8,8.6,8.9,9.6,9.2,7.2])); 
            if v<54 and u<44: hw=float(np.interp(v,[36,42,48,54],[5,5.8,7.4,10])*(1-np.clip((u-33)/9,0,1))+hw*np.clip((u-33)/9,0,1))
            side=abs(z)/hw>.80+(rnd(int(v)//2,int(u),71)-.5)*.16 or abs(sa)<.3
            if side: col=at(BODY,v-.5,u-.5)
            elif u<51: col=at(CHESTS,v-.5,47.5+z*(1 if sa>0 else -1))
            else: col=at(RUMP,v-.5,47.5+z*(1 if sa>0 else -1))
        elif p in _LAX:
            ax=float(_LAX[p](v)); lat=(u-ax)*ca+(z-_LZ[p])*sa; lat=lat*(1 if abs(ca)<.5 or ca>0 else -1); fr=p<3
            if fr: q=at(FRONT,min(v-.5,87.4) if v<88 else v-.5,38.4+lat*(1.0 if v>70 else .9))
            else: X=float(np.interp(v,[60,69.5,79,87,91],[70,66.5,73,73.6,72.6])); q=at(HIND,min(v-.5,90),X+lat)
            col=(q*(.62 if c.zb[y,x]<-3 else 1.0)); box.setdefault(p,[]).append((x,y,v))
        else:
            d=((_TP[0]-(u,v,z))**2).sum(1); i=int(d.argmin()); n=_TP[0]; s=i
            if i<8:
                w=n[i+1]-n[i]; s=i+float(np.clip(((np.array((u,v,z))-n[i])@w)/(w@w),0,1))
            j=int(s/8*(len(K0)-1)); w=n[min(i+1,8)]-n[max(i-1,0)]; dx,dy_=w[0]*ca+w[2]*sa,w[1]; q=math.hypot(dx,dy_)
            qx,qy=(u-n[i][0])*ca+(z-n[i][2])*sa,v-n[i][1]; off=(qx*dy_-qy*dx)/q if q>.8 else qx
            t0=K0[min(j+1,len(K0)-1)]-K0[max(j-1,0)]; t0=t0/np.hypot(*t0); col=at(TAILS,K0[j][1]-off*t0[0],K0[j][0]+off*t0[1])
        o[y,x,:3]=np.asarray(col).astype(np.uint8)
    if c.head is not None:                                            # his white tail tip never melts into his muzzle
        hm=c.own==c.head.i; nb=np.zeros_like(hm); nb[1:]|=hm[:-1]; nb[:-1]|=hm[1:]; nb[:,1:]|=hm[:,:-1]; nb[:,:-1]|=hm[:,1:]
        o[nb&(c.own==b)&(c.part==6),:3]=INK
    far={p:np.median([c.zb[q[1],q[0]] for q in v])<-3 for p,v in box.items()}
    for p,v in box.items():                                          # the lines between his toes
        bot=max(q[1] for q in v); X=sorted(q[0] for q in v if q[1]==bot); X2=[q[0] for q in v if q[1]>=bot-1]
        if len(X)<4 or max(q[2] for q in v)<90: continue
        x0,x1=min(X2),max(X2); face=1 if ca_(yaw,curl)>.3 else -1 if ca_(yaw,curl)<-.3 else 0; w=x1-x0+1
        T_=[x0+1,x0+3] if face>0 else [x1-1,x1-3] if face<0 else [x0+w//3,x1-w//3] if w>=5 else [x0+w//2]
        if math.sin(math.radians(yaw))<-.8: continue
        for x in T_:
            for y in(bot,bot-1):
                if (c.own[y,x]==b) and not c.ring[y,x] and int(c.part[y,x])==p: o[y,x,:3]=px('cream',0 if y==bot else 1.6,(.72 if y==bot else 1)*(.62 if far[p] else 1))
def ca_(yaw,curl): return math.cos(math.radians(yaw))
import kiss_clips as KC
def inked(f):
    def g(*a,**k):
        r=f(*a,**k); im=r[0] if isinstance(r,tuple) else r; im[(im[...,:3]==(22,24,30)).all(-1)&(im[...,3]>0)]=(*INK,255); return r
    return g

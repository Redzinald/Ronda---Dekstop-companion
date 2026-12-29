"""the dog that turns, for spin.py. turn(): turn3d's dog with feet that stay planted and step, a spine that bends and leans, and a head that leads"""
import math, numpy as np
import fails2 as Y
from fails2 import W,TW,D,A,P,BS,T,HD,HT,LK,DR,TR,sm
import side_turn as ST
from fails import mix, EASE
CX=T.CX; LEG={1:'nf',2:'ff',3:'nh',4:'fh'}
wrap=lambda a:(a+180)%360-180
def body(s):
    lift={k:-v for k,v in s['lift'].items()}
    pts=np.concatenate([T.body_points((0.,0.)),T.legs_points(lift),T.tail_points(s['tl'],s['wag'])]); g=pts.copy(); part=pts[:,4].astype(int)
    if s['r'] or s['f']: g[:,:3]=Y.bend(pts,s['r'],s['f'])
    x,y,z=g[:,0],g[:,1],g[:,2]; hgt=np.clip((92-g[:,1])/45,0,1.1)
    ang=s['yaw']+s['curl']*np.clip((CX-x)/26,-1.2,1.2)
    for p,n in LEG.items():                                          # each foot keeps the way it was put down
        m=part==p; w=np.clip((pts[m,1]-60)/27,0,1); w=w*w*(3-2*w); c=s['curl']*np.clip((CX-np.median(x[m]))/26,-1.2,1.2); ang[m]=(s['yaw']+c)*(1-w)+s['feet'][n]*w
    a=np.radians(ang); u=CX+(x-CX)*np.cos(a)+z*np.sin(a); d=-(x-CX)*np.sin(a)+z*np.cos(a); v=y-s['up']*sm(5,24,92-g[:,1]); u=u+s['sway']*hgt
    px,py=np.floor(np.round(u,4)).astype(int),np.floor(np.round(v,4)).astype(int); ok=(px>=0)&(px<96)&(py>=0)&(py<96)
    px,py,d,q=px[ok],py[ok],d[ok],pts[ok]; o=np.lexsort((np.arange(len(d)),np.round(d,4))); i,j=py[o],px[o]
    zb=np.full((96,96),-1e9); LB=np.zeros((96,96),int); PT=np.full((96,96),-1); U,V,Z=(np.full((96,96),np.nan) for _ in range(3))
    zb[i,j]=d[o]; LB[i,j]=q[o,3].astype(int); PT[i,j]=q[o,4].astype(int); U[i,j],V[i,j],Z[i,j]=q[o,0],q[o,1],q[o,2]
    T._uvw=(U,V,Z,PT.copy(),zb.copy()); DR.SPIN=(s['yaw'],s['curl'],0.); return zb,LB,PT
def head(s):
    """his head at any angle; psi 0 = left, 90 = you, 180 = right, 270 = away"""
    psi=(s['yaw']+s['curl']*.85+s['lead'])%360; right=90<psi<270; pl=(180-psi)%360 if right else psi; dn=30.5*s['f']+3*s['r']*(1-s['f'])+s['hd']-s['up']; e,m=s['eyes'],s['mouth']
    side=pl<54 or pl>342; front=54<=pl<=126; an=A.HEAD_AT if not front and (side or pl>282) else LK.CHIN if front else HD.SKULL
    u,v,d=HD._rot_pt(an,s['yaw'],s['curl'],0.); top=(92-an[1])/45; u+=s['sway']*top+s['hx']; v+=dn; u=2*CX-u if right else u; tl=s['tilt']*(-1 if right else 1)
    h=D.Layer(sep=False,rim=False)
    if front: h.paste(HT.build(min(36.,max(0.,90-pl-(4 if pl>84 else 0))),m,e,LK.WIDTH),HT.ANCHOR,(u,v),tl)
    elif side:
        k=np.interp(pl if pl<180 else 0,[6,26,54],[0,.2,.46]); h=A.head_layer(ST.build(float(k),e,m,s['ear']) if k>.02 else A.head_img(e,m,s['ear']),(u+k*4.5,v),tl-s['nod'])
    elif pl>282: h=A.head_layer(HD.back34_img(.32),(u+1,v),tl)
    else: h.paste(HD.rear_img(),HD.REAR_C,(u,v),tl)
    if right: h=HD.flip_layer(h)
    return h,(not side and not front) or (d<-4 and not s.get('over')) ,psi
def draw(s):
    L,edge=T.to_layer(*body(s)); h,behind,_=head(s); im=D.compose([h,L] if behind else [L,h]); e=edge if behind else edge&~h.mask; im[e&(im[...,3]>0)]=(3,4,5,255); return im
# ---------------------------------------------------------------- keys -> every tick's numbers, then the feet
Z0=dict(yaw=0.,curl=0.,lead=0.,tilt=0.,nod=0.,hd=0.,hx=0.,sway=0.,up=0.,r=0.,f=0.,tl=.25,wag=0.,ear=0.,eyes='open',mouth='closed',over=False)
def lane(name,keys,n):
    """one number over the whole clip: [(tick, value[, ease])]"""
    out=[keys[0][1]]*n
    for a,b in zip(keys,keys[1:]):
        e=EASE[b[2] if len(b)>2 else 'io']
        for t in range(a[0],b[0]): out[t]=mix(a[1],b[1],e((t-a[0])/(b[0]-a[0])))
    for t in range(keys[-1][0],n): out[t]=keys[-1][1]
    return out
def feet(yaw,curl,dur=6,far=15.):
    """diagonal pairs step when his body has turned away from where they stand"""
    n=len(yaw); c={'nf':.48,'ff':.69,'nh':-.85,'fh':-.65}; want=lambda k,t:yaw[min(n-1,t)]+curl[min(n-1,t)]*c[k]
    ph={k:want(k,0) for k in c}; st={k:None for k in c}; out=[]; order=[('nf','fh'),('ff','nh')]; last=1
    for t in range(n):
        for k,v in st.items():
            if v and t>=v[0]+dur: ph[k]=v[2]; st[k]=None
        busy=[p for p in range(2) if any(st[k] for k in order[p])]
        lag=[max(abs(ph[k]-want(k,t+3)) for k in p) for p in order]; go=1-last if lag[1-last]>far else last if lag[last]>far*1.5 else None
        end=all(abs(yaw[min(n-1,t+q)]-yaw[t])<.3 for q in range(1,8))
        if go is None and end and max(lag)>4: go=int(np.argmax(lag))
        if go is not None and go not in busy and all(t-st[k][0]>=dur*.6 for p in busy for k in order[p]):
            for k in order[go]: st[k]=(t,ph[k],want(k,t+dur+3))
            last=go
        F_,L_={},{}
        for k in c:
            if st[k]: q=(t-st[k][0]+.5)/dur; q=min(1,q); F_[k]=st[k][1]+(st[k][2]-st[k][1])*q*q*(3-2*q); L_[k]=5.*math.sin(math.pi*q)*min(1,abs(st[k][2]-st[k][1])/16+.35)
            else: F_[k]=ph[k]
        out.append((F_,L_))
    return out

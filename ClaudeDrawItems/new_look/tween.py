"""real in-between poses: every drawn frame is logged as its parts (joints, outlines, paws, head, tail), a new frame is drawn from the parts halfway"""
import copy, math, numpy as np
import newdog as W, dog as D, dress as DR, turn3d as T, poses3 as P, anim as A
LC=W.Layer; _sh,_pa,_pl,_mp=LC.shape,LC.paste,LC.paste_leaning,LC.merge_poly; LOG=[]; REC=[False]
def ops(L):
    if not hasattr(L,'ops'): L.ops=[]
    return L.ops
_cap=D.capsule
def capsule(p1,r1,p2,r2): q=_cap(p1,r1,p2,r2); q.args=(tuple(p1),r1,tuple(p2),r2); return q
def _patch(name,f,g):
    import sys
    for m in list(sys.modules.values()):
        if getattr(m,name,None) is f: setattr(m,name,g)
_patch('capsule',_cap,capsule)
def shape(s,poly,tex,salt=0,at=(0,0)): ops(s).append(('cap',poly.args,tex,salt,at) if hasattr(poly,'args') else ('poly',np.array([tuple(v) for v in poly],float),tex,salt,at)); _sh(s,poly,tex,salt,at)
def paste(s,img,pivot,target,ang=0.0,flipx=False,flipy=False,shade=1.0): ops(s).append(('paste',img,tuple(pivot),tuple(target),float(ang),flipx,flipy,shade,DR.VIEW)); _pa(s,img,pivot,target,ang,flipx,flipy,shade)
def paste_leaning(s,img,pivot,target,ang,shade=1.0): ops(s).append(('lean',img,tuple(pivot),tuple(target),float(ang),shade)); _pl(s,img,pivot,target,ang,shade)
def merge_poly(s,poly): ops(s).append(('merge',np.array(poly,float))); _mp(s,poly)
LC.shape,LC.paste,LC.paste_leaning,LC.merge_poly=shape,paste,paste_leaning,merge_poly
_tl=P.tail_layer
def tail_layer(base,ang,hang=True,shade=1.0): L=_tl(base,ang,hang,shade); L.ops=[('tail',tuple(base),float(ang),hang,shade)]; return L
_patch('tail_layer',_tl,tail_layer)
_co=D.compose
def compose(layers):
    im=_co(layers)
    if REC[0]: LOG.append(dict(layers=layers,out=im,spin=DR.SPIN,grav=DR.GRAV))
    return im
_patch('compose',_co,compose); D.compose=DR.compose=compose
def record(name):
    DR.ITEM=None; DR.HANDS.clear(); DR.HAND_I=0; DR.EXTRA.clear(); LOG.clear(); DR.LIFT=[]; DR.CLIP=(name,12,8); REC[0]=True
    try: fr=list(W.GR[name]())
    finally: REC[0]=False
    return fr,list(LOG)
# ---------------------------------------------------------------- what else a frame is made of: heads, rope, bone, floor tail, raised paw, soft ruff, what a clip does to the finished picture
import sleep as S, pet as PT, pet2 as Q, bone as BN, rope as RP, happy as HP, packet as PK, heads as HM, run as R, os
HI={}
_hi=A.head_img
def head_img(eyes='open',mouth='closed',ear=0.0): im=_hi(eyes,mouth,ear); HI[id(im)]=(im,('A',eyes,mouth,ear)); return im
A.head_img=PT._HEAD_IMG=head_img
_ph=PT.head_img
def pet_head(eyes='open',mouth='closed',ear=0.0,far=0.0): im=_ph(eyes,mouth,ear,far); HI[id(im)]=(im,('P',eyes,mouth,ear,far)); return im
PT.head_img=pet_head
def tagged(mod,name,key):
    f=getattr(mod,name)
    def g(*a,**k): L=f(*a,**k); L.tag=(key,a,k); return L
    setattr(mod,name,g); return g
bone_layer=tagged(BN,'bone_layer','bone')
W.curve_tail=tagged(W,'curve_tail','ctail')
if not os.environ.get('NOSNACK'):
    import snack as SN; sn_tail=tagged(SN,'tail_layer','sntail')
_held=RP.held
def held(hl,mouth,at,tilt):
    back,top,p=_held(hl,mouth,at,tilt); s=RP.swing_now(); top.tag=('rope',mouth,s)
    if back: back.tag=('ropeback',)
    return back,top,p
RP.held=held
_hu=LC.held_up
def held_up(s,before,at,ang,elbow,wrist): ops(s).append(('held',)); _hu(s,before,at,ang,elbow,wrist)
LC.held_up=held_up
_sr=S.soften_ruff
def soften_ruff(head,under,at,u): head.ruff=u; _sr(head,under,at,u)
S.soften_ruff=soften_ruff
DER={}
def derived(mod,name):
    f=getattr(mod,name)
    def g(img,*a): o=f(img,*a); DER[id(o)]=(o,img,(name,*a)); return o
    setattr(mod,name,g); return f
SQ=derived(Q,'squash'); UPS=derived(Q,'upside'); SPN={}
_sf=T.spin_frame
def spin_frame(*a,**k): r=_sf(*a,**k); SPN[id(r[0])]=(r[0],k if not a else dict(yaw=a[0],**k)); return r
T.spin_frame=spin_frame
def post(im,ps):
    for p in ps:
        if p[0]=='squash': im=SQ(im,p[1])
        elif p[0]=='upside': im=UPS(im)
        elif p[0]=='mirror': im=im[:,::-1].copy()
        elif p[0]=='shift':
            k=p[1]; o=np.zeros_like(im)
            if k<0: o[:,:k]=im[:,-k:]
            elif k>0: o[:,k:]=im[:,:-k]
            else: o=im
            im=o
    return im
EDGE=(22,24,30,255)
class Take:
    def __init__(s,g,ps=(),kind=None,kw=None): s.layers,s.spin,s.grav,s.ps,s.kind,s.kw=g['layers'],g['spin'],g['grav'],list(ps),kind,kw; s.bow=[tuple(p) for p in W.BOWREST[0]] if g.get('bow') is None else g['bow']; s.tp=g.get('tp')
    def draw(s):
        """composed again (clothes and all, when one is set); the layers themselves stay as they are"""
        DR.SPIN=s.spin; g0=DR.GRAV; DR.GRAV=s.grav; W.BOWREST[0]=s.bow; W._TP[0]=s.tp; ls=[]
        for L in s.layers:
            q=copy.copy(L)
            if hasattr(L,'edge'): q.edge=L.edge.copy()
            ls.append(q)
        try: im=D.compose(ls)
        finally: DR.GRAV=g0
        for q in ls:
            if hasattr(q,'edge'): im=im.copy(); im[q.edge&(im[...,3]>0)]=EDGE
        return post(im,s.ps)
    def part(s,f): return next((L for L in s.layers if f(L)),None)
    @property
    def body(s): return s.part(lambda L:getattr(L,'pts',None) is not None)
    @property
    def head(s): return s.part(lambda L:getattr(L,'headp',None))
_c2=D.compose
def compose(layers):
    im=_c2(layers)
    if REC[0]: LOG[-1].update(bow=[tuple(p) for p in W.BOWREST[0]],tp=None if W._TP[0] is None else W._TP[0].copy())
    return im
_patch('compose',_c2,compose); D.compose=DR.compose=compose
def takes(name):
    """the clip's own frames as Takes"""
    DER.clear(); SPN.clear(); fr,lg=record(name); by={id(g['out']):g for g in lg}; out=[]
    for f in fr:
        ps=[]; q=f
        while id(q) in DER and id(q) not in by: _,q,p=DER[id(q)]; ps.insert(0,p)
        g=by.get(id(q))
        if g is None:                                              # packet.py: mirrored, or slid sideways
            for h in lg:
                if np.array_equal(h['out'][:,::-1],f): g,ps=h,[('mirror',)]; break
                for k in range(-7,1):
                    if np.array_equal(post(h['out'],[('shift',k)]),f): g,ps=h,[('shift',k)]; break
                if g: break
        assert g is not None,(name,len(out)); sp=SPN.get(id(g['out'])); out.append(Take(g,ps,'spin' if sp else None,sp[1] if sp else None))
    return out,fr
# ---------------------------------------------------------------- halfway between two frames
def rot(v,a): a=math.radians(a); return np.array([v[0]*math.cos(a)-v[1]*math.sin(a),v[0]*math.sin(a)+v[1]*math.cos(a)])
V=lambda p:np.array(p,float)
def near(a,b): return (b-a+180)%360-180
def ang(v): return math.degrees(math.atan2(v[1],v[0]))
def rest_of(t):
    B=t.body; W.BOWREST[0]=t.bow; r=list(DR.rest_points(len(B.pts))); src=list(B.pts)
    if getattr(B,'rig',None) is not None: src+=[B.rig.T(p) for p in DR.TRUNK]; r+=DR.TRUNK
    return DR.TPS(r,src)
class Rig:
    def __init__(s,f): s.T=f
class Mid:
    def __init__(s,a,b,d):
        s.a,s.b,s.d=a,b,V(d); A_,B_=a.body,b.body; pa,pb=np.array(A_.pts,float),np.array(B_.pts,float)
        if len(pa)!=len(pb) or len(pa)==26: st=np.array(P.STAND_SIL,float); pa,pb=(st if len(pa)==25 and 0 else pa) if len(pa)==25 else rest_of(a)(st),pb if len(pb)==25 else rest_of(b)(st)
        s.ca,s.cb=pa.mean(0),pb.mean(0); x,y=pa-s.ca,pb-s.cb; s.th=math.degrees(math.atan2((x[:,0]*y[:,1]-x[:,1]*y[:,0]).sum(),(x*y).sum())); s.cm=(s.ca+s.cb)/2+s.d; s.pa,s.pb=pa,pb
    def fa(s,p): return s.cm+rot(V(p)-s.ca,s.th/2)
    def fb(s,p): return s.cm+rot(V(p)-s.cb,-s.th/2)
    def pt(s,p,q): return (s.fa(p)+s.fb(q))/2
    def paw(s,h0,a0,h1,a1,toe,floor,k=.5):
        """heel and angle: a paw on the floor in both frames stays exactly where the floor is, any other goes with his body"""
        m=a0+near(a0,a1)/2; t0,t1=V(h0)+rot((toe,0),a0),V(h1)+rot((toe,0),a1)
        if abs(t0[1]-floor)<.9 and abs(t1[1]-floor)<.9: t=(t0+t1)/2+s.d; return t-rot((toe,0),m),m
        q=s.pt(h0,h1); q[1]=min(q[1],floor); return q,m
def rel(ps,bases,das): return sum(rot(V(p)-V(b),d) for p,b,d in zip(ps,bases,das))/len(ps)
PAW={}
def paws():
    return {id(D.FPAW_BIG):'f',id(D.FPAW_SM):'f',id(D.FPAW_LOW):'f',id(D.HLOW):'low',id(P.HMETA):'meta',id(D.HPAW):'hp'}
def units(L):
    """a legs' layer as front legs and hind legs"""
    out=[]; cur=None; pw=paws()
    for o in ops(L):
        if o[0]=='cap':
            if cur is None or cur['t']!='front' or o[3] in cur['caps'] or 'paste' in cur: cur=dict(t='front',caps={},order=[]); out.append(cur)
            cur['caps'][o[3]]=o; cur['order'].append(o[3])
        elif o[0]=='poly' and o[3] in(4,5):
            if cur is None or cur['t']!='hind' or o[3] in cur['poly'] or 'paste' in cur: cur=dict(t='hind',poly={}); out.append(cur)
            cur['poly'][o[3]]=o
        elif o[0] in('paste','lean'):
            k=pw.get(id(o[1]),'other')
            if cur is not None and cur['t']=='hind' and k in('low','meta','hp'): cur.setdefault('paste',{})[k]=o
            elif cur is not None and cur['t']=='front' and 'paste' not in cur: cur['paste']=o
            else: out.append(dict(t='foot',paste=o))
        elif o[0]=='held': cur['held']=True
    return out
def merges(L): return [o[1] for o in ops(L) if o[0]=='merge']
def put_paste(L,o,tgt,an): L.paste(o[1],o[2],tuple(tgt),an,o[5],o[6],o[7])
def front(L,M,u,w):
    if u is None or w is None:                                      # only in one of the two: it goes with his body
        x,f,g=(u,M.fa,1) if w is None else (w,M.fb,-1)
        for k in x['order']: o=x['caps'][k]; p1,r1,p2,r2=o[1]; L.shape(D.capsule(tuple(f(p1)),r1,tuple(f(p2)),r2),*o[2:5])
        o=x['paste']; put_paste(L,o,f(o[3]),o[4]+g*M.th/2); return
    ca,cb=u['caps'],w['caps']; E=M.pt(ca[1][1][0],cb[1][1][0]); W0=M.pt(ca[1][1][2],cb[1][1][2]); oa,ob=u['paste'],w['paste']; ln=lambda c:np.hypot(*(V(c[1][2])-V(c[1][0]))); l1=(ln(ca[1])+ln(cb[1]))/2
    floor=91 if oa[7]!=1.0 else 92; av=lambda f:(f(ca)+f(cb))/2; same=(2 in ca)==(2 in cb) and ('held' in u)==('held' in w)
    U=M.pt(ca[3][1][0],cb[3][1][0]); E3=E+((V(ca[3][1][2])-V(ca[1][1][0]))+(V(cb[3][1][2])-V(cb[1][1][0])))/2
    if same and 2 in ca:
        H,m=M.paw(oa[3],oa[4],ob[3],ob[4],-11,floor); pa,pb=ca[2][1][2],cb[2][1][2]; Pn=H+rel((pa,pb),(oa[3],ob[3]),(near(oa[4],m),near(ob[4],m)))
        l2=(np.hypot(*(V(pa)-V(ca[1][1][2])))+np.hypot(*(V(pb)-V(cb[1][1][2]))))/2; v=Pn-E; dd=np.hypot(*v)
        if dd>=l1+l2-.05 or dd<abs(l1-l2)+.05: Wr=E+v/max(dd,1e-6)*l1 if dd>=l1+l2-.05 else W0
        else:
            x=(l1*l1-l2*l2+dd*dd)/(2*dd); h=math.sqrt(max(0,l1*l1-x*x)); e=v/dd; n=np.array([e[1],-e[0]]); c=[E+e*x+n*h,E+e*x-n*h]; Wr=min(c,key=lambda q:np.hypot(*(q-W0)))
        o2=((V(ca[2][1][0])-V(ca[1][1][2]))+(V(cb[2][1][0])-V(cb[1][1][2])))/2; caps={1:(E,Wr),2:(Wr+o2,Pn),3:(U,E3)}; ref,held=u,False
    else:
        ref=u if 'held' in u or 'held' not in w else w; cr,x=(ca,oa) if ref is u else (cb,ob); l1=ln(cr[1]); v=W0-E; Wr=E+v/max(np.hypot(*v),1e-6)*l1; dphi=near(ang(V(cr[1][1][2])-V(cr[1][1][0])),ang(v)); base=V(cr[1][1][2]); held='held' in ref
        if same: m=oa[4]+near(oa[4],ob[4])/2; H=Wr+rel((oa[3],ob[3]),(ca[1][1][2],cb[1][1][2]),(0,0))
        else: m=x[4]+dphi; H=Wr+rot(V(x[3])-base,dphi)
        caps={1:(E,Wr),3:(U,E3)}
        if 2 in cr: caps[2]=tuple(Wr+rot(V(cr[2][1][i])-base,dphi) for i in(0,2))
    before=L.mask&L.fixed
    for k in ref['order']:
        o=ref['caps'][k]; oq=(cb if ref is u else ca).get(k,o); L.shape(D.capsule(tuple(caps[k][0]),(o[1][1]+oq[1][1])/2,tuple(caps[k][1]),(o[1][3]+oq[1][3])/2),*o[2:5])
        if k==3 and held: before=L.mask&L.fixed
    put_paste(L,ref['paste'],H,m)
    if held: q=rot((-5,1.5),m); L.held_up(before,tuple(caps[1][1]+q),m,tuple(E),tuple(caps[1][1]))
HE=(R.H_ENTRY[0]-P.HPAW_PIV[0],R.H_ENTRY[1]-P.HPAW_PIV[1])
def hj(u):
    """a hind leg's joints: heel, paw angle, angle of the bone over it, hock, stifle"""
    p=u['paste']; c4=np.array(u['poly'][4][1][::8]); c5=np.array(u['poly'][5][1][::8])
    if 'low' in p: o=p['low']; lean=o[0]=='lean'; H,a=V(o[3]),o[4]; K_=H+(V((-2+14*math.tan(math.radians(a)),-14)) if lean else rot((-2,-14),a)); return dict(k='L' if lean else 'F',H=H,a=a,m=a,K=K_,S=c4[0],c4=c4,c5=c5,sh=o[5] if lean else o[7],o=o)
    a,b=p['hp'],p['meta']; return dict(k='R',H=V(a[3]),a=a[4],m=b[4],K=V(b[3])+(0,.5),S=c4[2],c4=c4,c5=c5,sh=a[7],o=a)
def hind(L,M,u,w):
    if u is None or w is None:
        x,f,g=(u,M.fa,1) if w is None else (w,M.fb,-1)
        for k in(4,5): o=x['poly'][k]; L.shape(D.spline([tuple(f(q)) for q in o[1][::8]]),*o[2:5])
        for o in x['paste'].values(): (put_paste(L,o,f(o[3]),o[4]+g*M.th/2) if o[0]=='paste' else L.paste_leaning(o[1],o[2],tuple(f(o[3])),o[4],o[5]))
        return
    p,q=hj(u),hj(w); dark=p['sh']!=1.0; floor=91 if dark else 92; t4,t5=u['poly'][4][2:5],u['poly'][5][2:5]; kinds=p['k']+q['k']
    if 'L' in kinds and kinds!='LL': kinds=kinds.replace('L','F')
    if kinds=='LL':
        H=(p['H']+q['H'])/2+M.d; a=(p['a']+q['a'])/2; K_=H+V((-2+14*math.tan(math.radians(a)),-14)); an=(0,0)
        f=lambda x,y,hk:[tuple(K_+rel((x[i],y[i]),(p['K'],q['K']),(0,0))) if i in hk else tuple(M.pt(x[i],y[i])) for i in range(len(x))]
        L.shape(D.spline(f(p['c4'],q['c4'],(4,5,6,7))),*t4); L.shape(D.spline(f(p['c5'],q['c5'],(1,2,3,4))),*t5); L.paste_leaning(D.HLOW,p['o'][2],tuple(H),a,p['sh']); return
    H,a=M.paw(p['H'],p['a'],q['H'],q['a'],-8,floor); m=p['m']+near(p['m'],q['m'])/2; ent=H+rot(HE,a)
    if kinds=='FF':
        K_=H+rot((-2,-14),a); da=(near(p['a'],a),near(q['a'],a))
        f=lambda x,y,hk:[tuple(K_+rel((x[i],y[i]),(p['K'],q['K']),da)) if i in hk else tuple(M.pt(x[i],y[i])) for i in range(len(x))]
        L.shape(D.spline(f(p['c4'],q['c4'],(4,5,6,7))),*t4); L.shape(D.spline(f(p['c5'],q['c5'],(1,2,3,4))),*t5); L.paste(D.HLOW,P.HLOW_PIV,tuple(H),a,shade=p['sh']); return
    eo=[x['H']+rot(HE,x['a']) for x in(p,q)]; K_=ent+rel((p['K'],q['K']),eo,(near(p['m'],m),near(q['m'],m))); S0=M.pt(p['S'],q['S'])
    if kinds=='RR':
        l2=(np.hypot(*(p['K']-p['S']))+np.hypot(*(q['K']-q['S'])))/2; v=S0-K_; S_=K_+v/max(np.hypot(*v),1e-6)*l2; g=ang(K_-S_); dg=(near(ang(p['K']-p['S']),g),near(ang(q['K']-q['S']),g))
        def f(x,y,st,hk): return [tuple(K_+rel((x[i],y[i]),(p['K'],q['K']),dg)) if i in hk else tuple(S_+rel((x[i],y[i]),(p['S'],q['S']),dg)) if i in st else tuple(M.pt(x[i],y[i])) for i in range(len(x))]
        c4,c5=f(p['c4'],q['c4'],(1,2,5),(3,4)),f(p['c5'],q['c5'],(0,3),(1,2))
    else:                                                          # one drawn by the running rig, one by the standing rig: the standing one's outline on the joints halfway
        r,fr=(p,M.fa) if kinds[0]=='F' else (q,M.fb); dk=near(r['a'],m); mv=S0-fr(r['S']); c4=[tuple(K_+rot(r['c4'][i]-r['K'],dk)) if i in(4,5,6,7) else tuple(fr(r['c4'][i])+mv*(1 if i in(0,1,8) else 0)) for i in range(9)]
        c5=[tuple(K_+rot(r['c5'][i]-r['K'],dk)) if i in(1,2,3,4) else tuple(fr(r['c5'][i])+mv) for i in range(6)]
    L.shape(D.spline(c4),*t4); L.shape(D.spline(c5),*t5); L.paste(P.HMETA,P.HLOW_TOP,(K_[0],K_[1]-.5),m,shade=p['sh']); L.paste(D.HPAW,P.HPAW_PIV,tuple(H),a,shade=p['sh'])
TIP=np.array([0.,0.]); _pt=[W.TOUT[i] for i in range(len(W.TOUT))]; TIP=(V(_pt[5])+V(_pt[6]))/2
def tail_of(L):
    if getattr(L,'tag',(0,))[0]=='ctail': c=L.tag[1][0]; r=L.tag[1][2]; return None,V(c[0]),ang(rot(V(c[-1])-V(c[0]),r)),None
    o=next(o for o in ops(L) if o[0]=='tail'); hang=o[3]; f=(lambda q:(q[0],-q[1])) if hang else (lambda q:q); return hang,V(o[1]),ang(f(TIP))+o[2],o
def tail(M,x,y):
    if getattr(x,'tag',(0,))[0]=='sntail' and getattr(y,'tag',(0,))[0]=='sntail':
        g=lambda L:(list(L.tag[1])+[0.0])[:2]; a,b=g(x),g(y); return sn_tail((a[0]+b[0])/2,(a[1]+b[1])/2)
    if getattr(x,'tag',(0,))[0]=='sntail': return x
    if getattr(y,'tag',(0,))[0]=='sntail': return y
    ha,ba,ta,oa=tail_of(x); hb,bb,tb,ob=tail_of(y); hang=ha if ha is not None else hb; o=oa or ob; f=(lambda q:(q[0],-q[1])) if hang else (lambda q:q)
    if ha is not None and hb is not None and ha!=hb: ba,bb=[V(b)+((0,0) if h==hang else (4,2)*np.array(1 if hang else -1)) for b,h in((ba,ha),(bb,hb))]
    return P.tail_layer(tuple(M.pt(ba,bb)),ta+near(ta,tb)/2-ang(f(TIP)),hang,o[4])
def mouth_mid(a,b):
    if a==b: return a
    shut,open_=('closed','tongue'),('bark','yawn')
    return 'chew' if (a in shut and b in open_) or (a in open_ and b in shut) else a
def head(M,x,y,rope):
    ox,oy=[next(o for o in ops(L) if o[0]=='paste') for L in(x,y)]; ix,iy=HI[id(ox[1])][1],HI[id(oy[1])][1]; mo=ix[2] if rope or 'bone' in(ix[2],iy[2]) or 'window' in(ix[2],iy[2]) else mouth_mid(ix[2],iy[2]); ear=(ix[3]+iy[3])/2
    fa=[(i[4] if i[0]=='P' else 0) for i in(ix,iy)]; im=PT.head_img(ix[1],mo,ear,sum(fa)/2) if any(fa) else A.head_img(ix[1],mo,ear)
    L=LC(sep=False,rim=False); tx,ty=[V(o[3])-V(o[2]) if 0 else V(o[3]) for o in(ox,oy)]
    if tuple(ox[2])!=tuple(oy[2]):                                  # pasted by another point of his head: go by the middle of it
        c=lambda o:V(o[3])+rot(V(A.HEAD_C)-V(o[2]),o[4]); tx,ty=c(ox),c(oy); piv=A.HEAD_C
    else: piv=ox[2]
    DR.VIEW=('side',0.0); L.paste(im,piv,tuple(M.pt(tx,ty)),ox[4]+near(ox[4],oy[4])/2); return L,mo
def anchor(L):
    p=L.headp; c=V(p['at'])+rot(V(A.HEAD_C)-V(p['piv']),p['ang']); return (c[0]-A.HEAD_C[0]+A.NECK_SRC[0],c[1]-A.HEAD_C[1]+A.NECK_SRC[1]),p['ang']
def roles(t):
    bi=t.layers.index(t.body); d={}
    for i,L in enumerate(t.layers):
        if L is t.body or L is t.head: continue
        if getattr(L,'tag',(0,))[0] in('rope','ropeback','bone'): d.setdefault(L.tag[0],L); continue
        if L.istail or getattr(L,'tag',(0,))[0] in('ctail','sntail'): d['tail']=L; continue
        side='n' if i>bi else 'f'
        for u in units(L): d.setdefault(side+u['t'],u)
    return d
def between(a,b,d=(0,0)):
    """the pose halfway from a to b; d: how much further than half the app has moved him by then (whole px)"""
    M=Mid(a,b,d); ra,rb=roles(a),roles(b); out=[]; bi=a.layers.index(a.body); H_=None; body=None; rope='rope' in ra and 'rope' in rb
    for i,L in enumerate(a.layers):
        if L is a.body:
            body=LC(sep=L.sep,rim=L.rim,side=L.side); pts=[tuple(M.pt(p,q)) for p,q in zip(M.pa,M.pb)]; at=next(o for o in ops(L) if o[0]=='poly')[4]; body.shape(D.spline(pts),'coat',7,at)
            if len(pts)==29 and getattr(L,'rig',None) is not None and getattr(b.body,'rig',None) is not None: r0,r1=L.rig,b.body.rig; body.rig=Rig(lambda p:tuple(M.pt(r0.T(p),r1.T(p))))
            out.append(body); continue
        if L is a.head:
            H_,mo=head(M,L,b.head,rope); out.append(H_); continue
        tg=getattr(L,'tag',(0,))[0]
        if tg in('rope','ropeback'):
            if tg=='rope' and rope: out.append('ROPE')
            elif not rope: out.append(L)
            continue
        if tg=='bone':
            if 'bone' in rb: x,y=[(v.tag[1] if len(v.tag[1])==3 else (v.tag[2]['x'],v.tag[2]['y'],v.tag[2]['ang'])) for v in(L,rb['bone'])]; out.append(BN.bone_layer(*[(p+q)/2 for p,q in zip(x,y)]))
            else: out.append(L)
            continue
        if L.istail or tg in('ctail','sntail'): out.append(tail(M,L,rb['tail'])); continue
        us=units(L)
        if not us: out.append(L); continue                          # his folded haunch
        N_=LC(sep=L.sep,rim=L.rim,side=L.side); side='n' if i>bi else 'f'
        for u in us:
            w=rb.get(side+u['t'])
            if u['t']=='foot': o=u['paste']; put_paste(N_,o,o[3],o[4])
            else: (front if u['t']=='front' else hind)(N_,M,u,w)
        for q in merges(L): N_.merge_poly([tuple(M.fa(p)) for p in q])
        out.append(N_)
    ru=(getattr(a.head,'ruff',0) or 0)+(getattr(b.head,'ruff',0) or 0)
    if 'ROPE' in out:
        RP.STATE['swing']=lambda n:(ra['rope'].tag[2]+rb['rope'].tag[2])/2; back,top,_=held(H_,ra['rope'].tag[1],*anchor(H_)); RP.STATE['swing']=None; k=out.index(H_); out=[x for x in out if not isinstance(x,str)]; k=out.index(H_); out=out[:k]+([back] if back else [])+[H_,top]+out[k+1:]
    if ru: S.soften_ruff(H_,[L for L in out if L is body or L is out[-2]],anchor(H_)[0],ru/2)
    return Take(dict(layers=out,spin=None,grav=a.grav,bow=a.bow))
def grab(f):
    """draw something new and keep its parts"""
    LOG.clear(); REC[0]=True; it,DR.ITEM=DR.ITEM,None
    try: im=f()
    finally: REC[0]=False; DR.ITEM=it
    return LOG[-1],im
LP=lambda x,y:tuple(LP(p,q) for p,q in zip(x,y)) if isinstance(x,(tuple,list)) else x if isinstance(x,str) or x is None else (x+y)/2
def spin_mid(a,b):
    """turning: the same dog turned halfway; the paws that were up are nearly down again"""
    k=dict(a.kw) if a.kw else {}; o=dict(b.kw) if b.kw else {}; mir=('mirror',) in b.ps or ('mirror',) in a.ps
    if not k: k=dict(yaw=o['yaw']-(o['yaw'] if o['yaw']<=60 else 30),curl=0,head_lead=0,tail=(o['tail'][0],0),lift={},mouth=o.get('mouth','closed'),eyes=o.get('eyes','open'),ndy=0)
    if not o: o=dict(yaw=180 if mir else 360*round((k['yaw']+20)/360),curl=0,head_lead=0,tail=(k['tail'][0],0),lift={},ndy=0)
    q=dict(yaw=(k['yaw']+o['yaw'])/2,tail=LP(tuple(k['tail']),tuple(o['tail'])),lift={n:v/3 for n,v in (k.get('lift') or {}).items() if n not in (o.get('lift') or {})}|{n:v for n,v in (k.get('lift') or {}).items() if n in (o.get('lift') or {})},mouth=mouth_mid(k.get('mouth','closed'),o.get('mouth',k.get('mouth','closed'))),eyes=k.get('eyes','open'))
    for n in('curl','head_lead','ndy'): q[n]=(k.get(n,0)+o.get(n,0))/2
    g,_=grab(lambda:_sf(**q)[0]); sh=[p[1] for t in(a,b) for p in t.ps if p[0]=='shift']; ps=[]
    if sh or mir: s0=next((p[1] for p in a.ps if p[0]=='shift'),0); s1=next((p[1] for p in b.ps if p[0]=='shift'),-6 if mir else 0); ps=[('shift',int(round((s0+s1)/2)))]
    return Take(g,ps,'spin',q)
def mid(a,b,d=(0,0)):
    if a.kind=='spin' or b.kind=='spin': return spin_mid(a,b)
    ta,tb=[next((L for L in t.layers if getattr(L,'tag',(0,))[0]=='ctail'),None) for t in(a,b)]
    if ta is not None and tb is not None and getattr(a,'bowkw',None) and getattr(b,'bowkw',None):
        q={k:LP(a.bowkw[k],b.bowkw[k]) for k in a.bowkw}; q['eyes'],q['mouth']=a.bowkw['eyes'],a.bowkw['mouth']; g,_=grab(lambda:W.bow_frame(**q)); t=Take(g); t.bowkw=q; return t
    pa,pb=dict((p[0],p) for p in a.ps),dict((p[0],p) for p in b.ps); sa,sb=pa.get('squash',(0,1.))[1],pb.get('squash',(0,1.))[1]; legs=lambda t:any(u['t']!='foot' for L in t.layers if not L is t.body and not L is t.head and not L.istail for u in units(L))
    if ('upside' in pa)!=('upside' in pb): t=a if sa<=sb else b; r=Take(dict(layers=t.layers,spin=None,grav=t.grav,bow=t.bow),[p for p in t.ps if p[0]!='squash']); r.ps.append(('squash',(sa+sb)/2)); return r
    if (sa,sb)!=(1.,1.) and legs(a)!=legs(b): t=a if legs(a)<legs(b) else b; r=Take(dict(layers=t.layers,spin=None,grav=t.grav,bow=t.bow),[p for p in t.ps if p[0]!='squash']); r.ps.append(('squash',(sa+sb)/2)); return r
    if a.ps[:1]==[('mirror',)] or b.ps[:1]==[('mirror',)]: r=between(a,b,(-d[0],d[1])); r.ps=[('mirror',)]; return r
    r=between(a,b,d); r.ps=[p for p in a.ps if p[0]!='squash']
    if (sa+sb)/2<1: r.ps.append(('squash',(sa+sb)/2))
    return r
_bf=W.bow_frame; BKW={}
def bow_frame(w=1.0,m=0.0,lift=0.0,wag=0.0,tilt=0.0,eyes='open',mouth='tongue',dy=0.0,ear=0.0):
    k=dict(w=w,m=m,lift=lift,wag=wag,tilt=tilt,eyes=eyes,mouth=mouth,dy=dy,ear=ear); im=_bf(**k); BKW[id(im)]=(im,k); return im
W.bow_frame=bow_frame
NEXT=dict(start_run='run_loop',carry_start='carry_loop',rope_trot_start='rope_trot_loop',bone_trot_start='bone_trot_loop',tug_rear_start='tug_rear_loop',wait_bow_start='wait_bow_loop',paw_up='paw_offer_loop',high_five_start='high_five_loop')
def split(m): return (m/2,m/2) if m!=int(m) else (math.ceil(m/2),math.floor(m/2)) if m>=0 else (math.floor(m/2),math.ceil(m/2))
def doubled(name,c):
    """the clip's frames and the new ones: takes, new takes (one after each; None = hold the frame), the moves split in two"""
    ts,fr=takes(name)
    for t,f in zip(ts,fr):
        if id(f) in BKW: t.bowkw=BKW[id(f)][1]
    n=len(ts); mv=c.get('movePxPerFrame') or [0]*n; up=c.get('moveUpPxPerFrame') or [0]*n; ms=[]; sm=[split(v) for v in mv]; su=[split(v) for v in up]
    if c.get('loop'): nx=ts[0]
    elif name in NEXT:
        t2,f2=takes(NEXT[name]); nx=t2[0]
        if id(f2[0]) in BKW: nx.bowkw=BKW[id(f2[0])][1]
    else: nx=None
    for i in range(n):
        b=ts[i+1] if i+1<n else nx
        ms.append(None if b is None else mid(ts[i],b,(sm[i][0]-mv[i]/2,su[i][0]-up[i]/2)))
    return ts,fr,ms,sm,su

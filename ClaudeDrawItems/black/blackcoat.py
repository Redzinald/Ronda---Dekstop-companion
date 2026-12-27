# ================================================================ the black coat. Runs inside newdog.py, after everything else there:
# the same hooks, but every picture the coat is taken from is the black one. black_stand.npy: the approved standing picture, black_head.npy: his head in it.
COATB=[(6,6,9),(11,11,15),(17,18,23),(25,27,34),(37,40,50),(54,59,72),(79,86,102),(114,123,140),(158,167,182),(208,215,225)]
SOCKB=[(58,61,72),(88,93,106),(124,130,143),(163,170,181),(198,205,213),(225,230,236),(244,246,248)]
PALEB=[(66,71,83),(96,102,115),(126,132,145),(155,161,173),(182,188,198),(206,212,220),(227,232,238),(242,245,247)]
EARB=[(20,15,16),(33,24,24),(49,36,34),(68,51,46),(90,69,61),(110,86,76)]
BLUE_COLS={tuple(int(q) for q in v) for r in (*F.RAMP.values(),*B.RM.values()) for v in r}|{tuple(int(q) for q in w) for w in __import__('rig').PAL}
HERE_=where.HERE; APPB=np.load(HERE_+'/black_stand.npy'); HB=np.load(HERE_+'/black_head.npy')
gb=lambda x,y,cx,cy,sx,sy,a=0: math.exp(-(((x-cx)*math.cos(a)+(y-cy)*math.sin(a))**2/sx**2+((y-cy)*math.cos(a)-(x-cx)*math.sin(a))**2/sy**2))
def lightb(x,y):
    """how much light falls on this spot of his side (the picked standing picture's own shading)"""
    f=2.15+2.0*gb(x,y,58,51.8,14,2.2,.02)+2.6*gb(x,y,39,57,3.6,9.5,-.28)+2.7*gb(x,y,70,58.5,4.2,7.5,-.35)+2.2*gb(x,y,56,58.5,8.5,4.2,.05)+2.0*gb(x,y,37,46,3,6,-.75)+.7*gb(x,y,28.2,57,1.6,6,.12)
    return f-1.5*gb(x,y,46.3,60,2.2,8)-1.3*gb(x,y,63.5,62,2.0,6)
# from here on px() answers in black: rust (throat, chest, upper legs) is dark coat, cream is the silver socks
F.RAMP['coat'][:]=COATB; F.RAMP['rust'][:]=[COATB[0],COATB[1],COATB[1],COATB[2],COATB[3],COATB[3],COATB[4]]; F.RAMP['cream'][:]=SOCKB; F.RAMP['white'][:]=SOCKB[1:]
F.LIGHT=.2
def body_black():
    L=_PL(sep=True,rim=False); m=np.ones((96,96),bool); fl=lambda x,y:blend(FLOW,x,y); fur(L,m,fl,lambda x,y:('coat',lightb(x,y)+(sm(x,y,3,4.5,2.6)-.5)*1.6),11,dens=.45,ln=(3,5),contrast=.75)
    mm=np.zeros((96,96),bool); mm[40:80,24:80]=True; guard(L,mm,fl,lambda x,y:float(np.clip((lightb(x,y)-1.7)/2.6,0,1))*(.1+1.3*sm(x,y,14,6,4)),12,60,(2,4),hi=(6.4,7.2,8))
    s=L.rgba[...,:3].copy(); hd=np.zeros((96,96),bool); h=B.ORG[...,3]>0; hh,hw=h.shape; hd[10:10+min(hh,86),6:6+hw]=h[:86,:90]
    yy,xx=np.mgrid[0:96,0:96]; vis=bodym&~flat&~hd&~((yy>67)&(xx<44))&~((yy>63)&(xx>59)); s[vis]=APPB[vis][:,:3]; return s
def legs_black(x0,x1,y0,y1,drop=None):
    ok=np.zeros((96,96),bool); ok[y0:y1,x0:x1]=True; ok&=(APPB[...,3]>0)&~flat
    if drop is not None: ok&=~drop
    return filled(APPB[...,:3],ok)
_yy,_xx=np.mgrid[0:96,0:96]
# ---------------------------------------------------------------- his drawing stays the blue one down to the outline; heads and tails carry
# their black colour as a tag in the alpha channel (1..), read at the very end. So every clip has exactly the outline of the app's clip.
import rig as RG
TAGS=[]; _TI={}
def tag_of(c):
    c=tuple(int(q) for q in c[:3])
    if c not in _TI: TAGS.append(c); _TI[c]=len(TAGS); assert len(TAGS)<250
    return _TI[c]
def tagged_img(blue,black):
    assert ((blue[...,3]>0)==(black[...,3]>0)).all(); o=blue.copy()
    for y,x in zip(*np.nonzero((blue[...,3]>0)&(blue[...,:3]!=black[...,:3]).any(-1))): o[y,x,3]=tag_of(black[y,x])
    return o
def _opaque(p): return np.where(p&255,p|255,p)
def scale2x(p):
    """rig.scale2x; colours are compared without their tags"""
    P_=np.pad(p,1,mode='edge'); Q_=_opaque(P_); f=lambda M:(M[:-2,1:-1],M[1:-1,2:],M[1:-1,:-2],M[2:,1:-1],M[1:-1,1:-1]); A1,B1,C1,D1,E1=f(P_); a,b,c,d,e=f(Q_)
    h,w=p.shape; o=np.empty((h*2,w*2),p.dtype)
    o[0::2,0::2]=np.where((c==a)&(c!=d)&(a!=b),A1,E1); o[0::2,1::2]=np.where((a==b)&(a!=c)&(b!=d),B1,E1)
    o[1::2,0::2]=np.where((d==c)&(d!=b)&(c!=a),C1,E1); o[1::2,1::2]=np.where((b==d)&(b!=a)&(d!=c),D1,E1); return o
RG.scale2x=scale2x
def swap(old,new):
    for m in list(sys.modules.values()):
        for k,v in list(getattr(m,'__dict__',{}).items()):
            if v is old and k not in('_newhead','_htb','_rri','_mpx','_tl0'): setattr(m,k,new)
BODY=body_black(); FRONT=legs_black(34,43,56,92,drop=(_xx==34)&(_yy>=83)&(_yy<=87)); HIND=legs_black(60,80,52,92,drop=(_yy>76)&(_xx<71)|(_yy>70)&(_xx<62))
TAILS_=(TAILS,filled(APPB[...,:3],tm)); _blue=APP; APP=APPB
_h=np.zeros_like(D.HLOW); _h[...]=rows(low,67,78,13,15)
for y in range(78,86):
    for x in [x for x in range(69,81) if APPB[y,x,3] and not (x<70 and y>80)]:
        if not flat[y,x]: _h[y-78,x-67]=APPB[y,x]
PAWB=dict(FPAW_BIG=rows({k:v for k,v in PW.NEAR.items() if k>=85},31,85,13,8),FPAW_SM=rows({k:v for k,v in PW.NEAR.items() if k>=86},31,86,13,7),HLOW=_h,HPAW=_h[9:15],HMETA=_h[0:11]); APP=_blue
for k_ in PAWB: assert ((PAWB[k_][...,3]>0)==((D.__dict__[k_] if k_!='HMETA' else P.HMETA)[...,3]>0)).all(),k_
# seen from the front and from behind: near black, a sheen on each side, the silver hairs
def _cb(x,y): u=abs(x-47.5); return 'coat',1.5+1.5*math.exp(-((u-6.5)/2.6)**2)+(sm(x,y,6,3,4)-.5)*2.4
def _rb(x,y): u=abs(x-47.5); return 'coat',(1.9 if y<53 else 2.4)+1.6*math.exp(-((u-5.2)/2.4)**2-((y-58)/7)**2)+(sm(x,y,3,4.5,2.6)-.5)*2.6
CHESTS=_sheet(_cb,lambda x,y:((x-47.5)*.06,1),51,38,76); RUMP=_sheet(_rb,lambda x,y:((x-47.5)*.05,1),53,38,76)
# ---------------------------------------------------------------- his face from the front: the same mix of black and silver hairs
RMP=dict(mask=COATB,blaze=PALEB,cheek=COATB,ear=EARB)
def _bb(k,x,y):
    u=abs(x-13)
    if k=='#': return 3.7-.10*max(0,u-7)+(.4 if y<=9 else 0)-(1.6 if y>=12 and 3<=u<=8 else 0)
    if k=='+': return 3.6-1.3*(u>=1)*(1 if y>9 else 1.3)
    if k=='%': return 3.7-.10*max(0,u-8)-.06*max(0,y-20)
    if k=='=': return 4.7-.24*u-.10*max(0,y-20)
    if k=='-': return 1.6
    return 3.2-.05*max(0,y-20)
FCOL_=(FCOL,strands(FREG,_bb,_fflow,FRAMP,{'#':1.15,'+':.8,'%':1.15,'=':.7,'-':.6,'p':.9},9,.6))
_sb=SRC2.copy(); _sb[:HB.shape[0],:HB.shape[1]][_m]=HB[_m]; SRC2_=(SRC2,_sb)
_rs=strands
def _rearb(w,h,er): return _rs(np.full((h,w),'#',object),lambda k,x,y:1.2 if y<er else 2.6+.1*(y-er),lambda k,x,y:((x-w/2)*.12,-1) if y<er else ((x-w/2)*.1,1),{'#':'mask'},{'#':1.1},17,.55)
RCOL_=(RCOL,_rearb(20,17,7)); BCOL_=(BCOL,_rs(np.full(HB.shape[:2],'#',object),lambda k,x,y:2.9,lambda k,x,y:(.4,-1),{'#':'mask'},{'#':1.1},23,.55))
# ---------------------------------------------------------------- expressions: the few pixels a mouth or an eye changes come in the old colours
_LT={k:tuple(int(q) for q in v[:3]) for k,v in PC.items() if v[3]}; _IL={v:k for k,v in _LT.items()}; _IL.update({_LT[k]:k for k in 'PMmuDa' if k in _LT})
FURLET='bcdefghijklnopqrstvwxyzABC'; KEEP=set(k for k in _LT if k not in FURLET)                    # outline, shine in the eye, tongue, mouth, bones and snacks
def black_of(c,x=None,y=None):
    """an old colour of his fur -> black coat"""
    c=tuple(int(q) for q in c); k=_IL.get(c)
    if k in KEEP or k is None: return c
    l=c[0]*.3+c[1]*.59+c[2]*.11
    if k in 'hijkpqvwy': return COATB[int(np.clip(round((l-28)/27+1.4),0,9))]          # tan
    return PALEB[int(np.clip(round((l-70)/24),0,7))] if l>112 else COATB[int(np.clip(round(l/26),0,9))]
LID=(114,123,140)
_hb={}
def head_black(eyes='open',mouth='tongue'):
    if (eyes,mouth) not in _hb:
        c=_hp('open','closed'); t=_hp(eyes,mouth); o=HB.copy(); d=(c!=t).any(-1)
        for y,x in zip(*np.nonzero(d)):
            o[y,x]=t[y,x]
            if t[y,x,3]:
                o[y,x,:3]=black_of(t[y,x,:3]); q=[tuple(int(v) for v in t[Y,X,:3]) for Y,X in((y-1,x),(y+1,x),(y,x-1),(y,x+1)) if 0<=Y<t.shape[0] and 0<=X<t.shape[1] and t[Y,X,3]]
                if _IL.get(tuple(int(v) for v in t[y,x,:3])) in set('hijkpqvwy') and sum(v in(_LT['m'],_LT['u'],_LT['P']) for v in q)>=2 and mouth=='tongue': o[y,x,:3]=_LT['P']      # the light on his tongue
        if eyes=='closed':
            for x,y in((13,30),(15,30),(16,30),(14,31),(15,31),(16,31),(17,31),(13,29),(14,29),(15,29),(16,29),(17,29),(17,30),(14,30)): o[y,x,:3]=COATB[2 if y<31 else 3]
            for x,y in((13,30),(14,31),(15,31),(16,31),(17,30)): o[y,x,:3]=LID                   # one light lid line, so it shows on black
            o[30,9,:3]=COATB[1]; o[30,10,:3]=COATB[5]; o[32,14:18,:3]=COATB[2]
        if eyes=='half':
            for x in(14,15,16): o[29,x,:3]=COATB[2]
            o[30,15,:3]=(112,71,47); o[30,16,:3]=(70,43,30)
            for x in(14,15,16,17): o[29,x,:3]=(79,86,102)
            o[31,16,:3]=(60,42,36); o[30,9,:3]=COATB[1]
        _hb[eyes,mouth]=o
    return _hb[eyes,mouth].copy()
_newhead=newhead; _hd={}
def newhead(eyes='open',mouth='tongue'):
    if (eyes,mouth) not in _hd: _hd[eyes,mouth]=tagged_img(_newhead(eyes,mouth),head_black(eyes,mouth))
    return _hd[eyes,mouth].copy()
swap(_newhead,newhead)
_htb=HT.build; _PC=PC
PCB={k:(v if k in KEEP or k=='i' or not v[3] else (*black_of(v[:3]),255)) for k,v in PC.items()}
def ht_build(*a,**k):
    global FCOL,SRC2,PC
    b=_htb(*a,**k); FCOL,SRC2,PC=FCOL_[1],SRC2_[1],PCB
    try: d=_htb(*a,**k)
    finally: FCOL,SRC2,PC=FCOL_[0],SRC2_[0],_PC
    return tagged_img(b,d)
swap(_htb,ht_build); HT.build=ht_build
_rri=HD.rear_img
def rear_img():
    global RCOL
    b=_rri(); RCOL=RCOL_[1]
    try: d=_rri()
    finally: RCOL=RCOL_[0]
    return tagged_img(b,d)
swap(_rri,rear_img); HD.rear_img=rear_img
_mpx=HD._mask_px
def mask_px(x,y): v=_mpx(x,y).copy(); v[3]=tag_of(BCOL_[1][y,x]); return v
swap(_mpx,mask_px); HD._mask_px=mask_px
def tail_tagged(f):
    def g(*a,**k):
        global TAILS
        L=f(*a,**k); TAILS=TAILS_[1]
        try: M=f(*a,**k)
        finally: TAILS=TAILS_[0]
        for y,x in zip(*np.nonzero(L.mask)): L.rgba[y,x,3]=tag_of(M.rgba[y,x])
        return L
    return g
_tl0=tail_layer; tail_layer=tail_tagged(_tl0); swap(_tl0,tail_layer); P.tail_layer=tail_layer
curve_tail=tail_tagged(curve_tail)
# ---------------------------------------------------------------- what the maps miss: the colour of his own fur next to it, never a light sock colour up on his leg
FARSH=np.array([.38,.40,.455])                                              # his far legs: cooler and darker
def coat_black(s,c):
    global TAILS
    if c.spin:
        TAILS=TAILS_[1]
        try: spin_paint(c)
        finally: TAILS=TAILS_[0]
        o=c.out; f=(c.own==c.b)&~c.ring&(c.part>=1)&(c.part<=4)&(c.zb<-3)&(o[...,:3].astype(int).sum(-1)>16); o[f,:3]=(o[f,:3]*(FARSH/.62)).astype(np.uint8)
    o=c.out; H=c.head
    for y,x in zip(*np.nonzero((c.plain[...,3]>0)&~c.ring)):
        k=c.kind[y,x]; i=c.own[y,x]
        if i<0: continue
        L=c.layers[i]; sh=1.0 if i>=c.b else FARSH
        if (H is not None and i==H.i) or L.istail: continue
        if c.spin and i==c.b: continue
        u,v=c.U[y,x],c.V[y,x]
        if k in(DR.K_UP,DR.K_THIGH,DR.K_LOW) and np.isfinite(L.LU[y,x]):
            S=FRONT if L.FR[y,x] else HIND; q=S[int(np.clip(round(L.LV[y,x]),0,95)),int(np.clip(round(L.LU[y,x]),0,95))]; o[y,x,:3]=np.maximum(q*(sh if q.sum()>200 else 1. if i>=c.b else .75),(5,5,8)).astype(np.uint8); o[y,x,3]=255
        elif k in(DR.K_PAW,DR.K_HIND):
            if L.elbow is not None: continue
            for p in L.pastes:
                im=PAWB[p['name']]; X,Y=DR.paw_local(p); X,Y=int(math.floor(X[y,x])),int(math.floor(Y[y,x]))
                if 0<=X<im.shape[1] and 0<=Y<im.shape[0] and im[Y,X,3]: q=im[Y,X,:3]; o[y,x,:3]=q if q.sum()<20 else (q*(sh if q.sum()>200 else 1. if i>=c.b else .75)).astype(np.uint8)
        elif np.isfinite(u) and (k==DR.K_BODY or k==DR.K_OTHER): o[y,x,:3]=BODY[int(np.clip(round(v-.5),0,95)),int(np.clip(round(u-.5),0,95))]
def paint(s,c):
    coat_black(s,c); o=c.out; tag=(o[...,3]>0)&(o[...,3]<255); hold=np.array([getattr(L,'elbow',None) is not None for L in c.layers]+[False])[c.own]
    dog_=np.array([getattr(L,'side',False) or getattr(L,'pts',None) is not None or c.spin and i==c.b for i,L in enumerate(c.layers)]+[False])[c.own]&~c.ring&~tag
    code=c.plain[...,0].astype(int)*65536+c.plain[...,1].astype(int)*256+c.plain[...,2]
    miss=dog_&(o[...,:3]==c.plain[...,:3]).all(-1)&(c.plain[...,:3].astype(int).sum(-1)>20)&np.isin(code,BLUECODES)
    held=miss&hold; miss&=~hold
    for y,x in zip(*np.nonzero(held)): o[y,x,:3]=paw_of(c.plain[y,x,:3])
    if miss.any():
        good=dog_&~miss&(o[...,:3].astype(int).sum(-1)>14)
        for i in np.unique(c.own[miss]):
            q=miss&(c.own==i); g_=good&(c.own==i)
            if g_.sum()>=6: idx=edt(~g_,return_distances=False,return_indices=True); o[q,:3]=o[idx[0][q],idx[1][q],:3]
            else:
                for y,x in zip(*np.nonzero(q)): o[y,x,:3]=black_of(c.plain[y,x,:3])
    if c.head is not None:                                               # flecks painted straight onto a head in the old colours
        q=(c.own==c.head.i)&~c.ring&~tag&np.isin(code,FURCODES)
        for y,x in zip(*np.nonzero(q)): o[y,x,:3]=black_of(c.plain[y,x,:3])
    if tag.any(): T_=np.array([(0,0,0)]+TAGS,np.uint8); o[tag,:3]=T_[o[tag,3]]; o[tag,3]=255
    if LEFT is not None: LEFT.append(0)
def paw_of(c):
    """the paw he holds up to you: its own drawing, as a silver sock"""
    c=tuple(int(q) for q in c); k=_IL.get(c)
    if k in KEEP or k is None: return c
    l=c[0]*.3+c[1]*.59+c[2]*.11
    if l<40: return COATB[1]
    return SOCKB[int(np.clip(round((l-52)/24),0,6))]
_cd=lambda v:v[0]*65536+v[1]*256+v[2]
BLUECODES=np.array([_cd(v) for v in BLUE_COLS]); FURCODES=np.array([_cd(v) for k,v in _LT.items() if k not in KEEP and k not in 'bci'])
Coat.paint=paint

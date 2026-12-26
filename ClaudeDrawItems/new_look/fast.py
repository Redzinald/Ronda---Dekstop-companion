"""for the clothes only: the dog's colours don't matter there, so his fill is worked out in one go, and shapes, tails and 3-D bodies are drawn once per place"""
import copy, functools, numpy as np
import newdog as W, flip, dog as D, dress as DR, turn3d as T, poses3 as P
_ori={k:np.array(v[2]) for k,v in D.TEX.items()}
def tex(name,x,y,salt):
    src,B,_=D.TEX[name]; o=_ori[name]; h=((x//B+31*salt)*73856093^(y//B+17*salt)*19349663)%len(o); return src[o[h,1]+y%B,o[h,0]+x%B]
def fill(s,mask,tx,salt=0,at=(0,0)):
    ys,xs=np.nonzero(mask); X,Y=xs-at[0]-flip.TEX_AT[0][0],ys-at[1]-flip.TEX_AT[0][1]
    s.rgba[ys,xs]=tex(tx,X.astype(np.int64),Y.astype(np.int64),salt); s.mask|=mask; s.fixed&=~mask
W._PL.fill=fill
key=lambda v:tuple(key(q) for q in v) if isinstance(v,(list,tuple)) else tuple(np.asarray(v).ravel().tolist()) if isinstance(v,np.ndarray) else float(v) if isinstance(v,(np.floating,np.integer)) else tuple(sorted((k,key(q)) for k,q in v.items())) if isinstance(v,dict) else v
def memo(f,cp,n=6000):
    d={}
    def g(*a,**k):
        q=(key(a),key(k))
        if q not in d:
            if len(d)>n: d.clear()
            d[q]=f(*a,**k)
        return cp(d[q])
    return g
def patch(name,f,g):
    import sys
    for m in list(sys.modules.values()):
        if getattr(m,name,None) is f: setattr(m,name,g)
    if getattr(D,name,None) is f: setattr(D,name,g)
def cpl(L): o=copy.copy(L); [setattr(o,k,v.copy()) for k,v in L.__dict__.items() if isinstance(v,np.ndarray)]; o.pastes=[dict(p) for p in L.pastes]; o.segs=list(L.segs); return o
patch('spline',D.spline,memo(D.spline,list)); 
_r=D.rasterize; patch('rasterize',_r,memo(_r,lambda m:m))
patch('capsule',D.capsule,memo(D.capsule,lambda q:q))
patch('rotsprite',D.rotsprite,memo_rs:=(lambda f,d={}:(lambda src,piv,ang,*a,**k:((lambda q:d.setdefault(q,None) or d.__setitem__(q,f(src,piv,ang,*a,**k)) or d[q])((src.tobytes(),src.shape,key(piv),float(ang))) )))(D.rotsprite))
patch('tail_layer',P.tail_layer,memo(P.tail_layer,cpl))
_rb=T.render_body
def rb(*a,**k):
    q=(key(a),key(k))
    if q not in _RB: r=_rb(*a,**k); _RB[q]=(r,T._uvw,DR.SPIN)
    r,T._uvw,DR.SPIN=_RB[q]; T._uvw=tuple(x.copy() for x in T._uvw); return tuple(x.copy() for x in r)
_RB={}; T.render_body=rb

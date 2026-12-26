"""python3 meta32.py: for every doubled clip the new per-frame values and the planted-paw check -> meta/<clip>.json"""
import sys,os,json,numpy as np
import tween as TW, newdog as W, allw, sel
J=allw.J['clips']; os.makedirs('meta',exist_ok=True); A=TW.A; V=TW.V
def loc(t,p): h=t.head.headp; return TW.rot(V(p)-V(h['at']),-h['ang'])
def glo(t,q): h=t.head.headp; return V(h['at'])+TW.rot(q,h['ang'])
def toes(t):
    if t.kind=='spin': return {}
    o={}; r=TW.roles(t)
    for s in 'nf':
        for k,u in((s+'front',r.get(s+'front')),(s+'hind',r.get(s+'hind'))):
            if not u: continue
            if k.endswith('front'): p=u['paste']; x=V(p[3])+TW.rot((-11,0),p[4]); a=p[4]
            else: h=TW.hj(u); x=h['H']+TW.rot((-8,0),h['a']) if h['k']!='L' else h['H']+(-8,0); a=h['a'] if h['k']!='L' else 0
            fl=91 if s=='f' else 92
            if abs(x[1]-fl)<.6 and abs(a)<35 and not t.ps: o[k]=float(x[0])
    return o
for n in sel.ALL:
    if n.startswith('bone_')!=bool(os.environ.get('NOSNACK')): continue
    c=J[n]; ts,fr,ms,sm,su=TW.doubled(n,c); N=len(ts); d=dict(move=[v for p in sm for v in p],up=[v for p in su for v in p],hold=[m is None for m in ms])
    for kx in('ballX','ropeX','teethX','boneX'):
        if kx not in c: continue
        ky=kx[:-1]+'Y'; X,Y=[],[]; isint=all(isinstance(v,int) or v is None for v in c[kx])
        for i in range(N):
            a=(c[kx][i],c[ky][i]); X.append(a[0]); Y.append(a[1]); m=ms[i]; j=(i+1)%N if i+1<N or c.get('loop') else None
            b=(c[kx][j],c[ky][j]) if j is not None else (J[TW.NEXT[n]][kx][0],J[TW.NEXT[n]][ky][0]) if n in TW.NEXT and kx in J[TW.NEXT[n]] else None
            if m is None or a[0] is None: X.append(a[0]); Y.append(a[1]); continue
            loose=next((L for L in m.layers if getattr(L,'tag',(0,))[0]=='bone'),None)
            if loose is not None: q=[float(v) for v in loose.tag[1][:2]]
            else:
                qs=[loc(ts[i],a)]; nt=ts[j] if j is not None else None
                if b and b[0] is not None and nt is not None and not any(getattr(L,'tag',(0,))[0]=='bone' for t in(ts[i],nt) for L in t.layers): qs.append(loc(nt,b))
                q=glo(m,sum(qs)/len(qs))
            r=(lambda v:int(round(v))) if isint else (lambda v:round(float(v),1)); X.append(r(q[0])); Y.append(r(q[1]))
        d[kx],d[ky]=X,Y
    seq=[t for i in range(N) for t in(ts[i],ms[i] or ts[i])]; T_=[toes(t) for t in seq]; w=0; bad=[]
    for i in range(N):
        t0,tm=T_[2*i],T_[2*i+1]; j=(2*i+2)%(2*N)
        if ms[i] is None or (j==0 and not c.get('loop')): continue
        t1=T_[j]
        for k in t0:
            if k in tm and k in t1:
                s0,s1,s=tm[k]-t0[k]-sm[i][0],t1[k]-tm[k]-sm[i][1],t1[k]-t0[k]-sum(sm[i]); 
                if max(abs(s0),abs(s1))>abs(s)/2+.51: bad.append((i,k,round(s0,2),round(s1,2),round(s,2)))
            elif k in t1 and k not in tm: bad.append((i,k,'lifted in between'))
    if bad: print(n,'paw',bad)
    json.dump(d,open(f'meta/{n}.json','w'))

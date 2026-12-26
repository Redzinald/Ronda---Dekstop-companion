"""checks on the new frames: between their neighbours, floor, edges, stray bits, area"""
import where
import numpy as np, json, os, sys, sel
from scipy.ndimage import binary_dilation as dil, label
J=json.load(open(where.BASE+'ronda_anim.json'))['clips']; bad=[]
sh=lambda a,dx,dy:np.roll(np.roll(a,int(dx),1),int(dy),0)
for n in sel.ALL:
    o,m=np.load(f'out16/{n}.npy')[...,3]>0,np.load(f'mid/{n}.npy')[...,3]>0; c=J[n]; mv=c.get('movePxPerFrame') or [0]*len(o); up=c.get('moveUpPxPerFrame') or [0]*len(o)
    for i in range(len(o)):
        a=o[i]; last=i+1==len(o); b=o[(i+1)%len(o)] if not last or c.get('loop') else m[i]; x=m[i]; r=[]
        h=mv[i]/2; u=up[i]/2; un=dil(sh(a,round(h),round(u))|sh(b,-round(h),-round(u)),iterations=4); q=(x&~un).sum(); 
        ar=x.sum()/((a.sum()+b.sum())/2)
        if q>12: r.append(('out',int(q)))
        if abs(ar-1)>.12: r.append(('area',round(float(ar),2)))
        la=[np.nonzero(v.any(1))[0].max() for v in(a,x,b)]
        if la[1]>max(la[0],la[2])+1: r.append(('low',[int(v) for v in la]))
        k=[label(v,np.ones((3,3)))[1] for v in(a,x,b)]
        if k[1]>max(k[0],k[2]): r.append(('bits',k))
        e=[v[:,95].sum()+v[:,0].sum()+v[0].sum() for v in(a,x,b)]
        if e[1]>max(e[0],e[2])+2: r.append(('edge',[int(v) for v in e]))
        if r: bad.append((n,i,r))
for v in bad: print(*v)

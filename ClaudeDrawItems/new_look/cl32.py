"""the clothes on the new frames: there at all, and in size and place between their neighbours; finished frames as they were"""
import json,numpy as np,sel,collections
from PIL import Image
L=lambda p:np.array(Image.open(p).convert('RGBA')); bad=[]; miss=[]; dif=0; same=0
def rd(root):
    o={}
    for e0 in json.load(open(root+'wear.json'))['items']:
        for key,e in [(e0['key'],e0)]+([(e0['key']+'_r',e0['right'])] if 'right' in e0 else []):
            im=L(root+e['file']); R=[im[y:y+h,x:x+w] for x,y,w,h in e['rects']]
            for n,v in e['clips'].items(): o[key,n]=[(R[v[i]],v[i+1],v[i+2]) if v[i]>=0 else None for i in range(0,len(v),3)]
    return o
a,b=rd('final16/'),rd('final32/'); loops={n for n,c in json.load(open('final32/ronda_anim.json'))['clips'].items() if c.get('loop')}
for q in a:
    x,y=a[q],b[q]; eq=lambda p,r:(p is None and r is None) or (p is not None and r is not None and p[1:]==r[1:] and np.array_equal(p[0],r[0]))
    if q[1] not in sel.ALL: dif+=sum(not eq(p,r) for p,r in zip(x,y)); continue
    assert len(y)==2*len(x),q; dif+=sum(not eq(p,r) for p,r in zip(x,y[::2])); N=len(x)
    for i in range(N):
        p,m=y[2*i],y[2*i+1]; r=y[(2*i+2)%(2*N)] if i+1<N or q[1] in loops else p; s=lambda v:0 if v is None else int((v[0][...,3]>0).sum())
        sp,sm,sr=s(p),s(m),s(r); same+=eq(p,m)
        if sm<.72*min(sp,sr)-15 or sm>1.25*max(sp,sr)+20: bad.append((q,i,sp,sm,sr))
        if p and m and r:
            bx=lambda v:(v[1],v[2],v[1]+v[0].shape[1],v[2]+v[0].shape[0]); P,M,R=bx(p),bx(m),bx(r); e=max(max(min(u,w)-v,v-max(u,w)) for u,v,w in zip(P,M,R))
            if e>5: bad.append((q,i,'place',e))
print('finished frames changed',dif,'| new frames',sum(len(b[q])//2 for q in b if q[1] in sel.ALL),'| flagged',len(bad)); print(collections.Counter((v[0][0]) for v in bad).most_common(14)); print(collections.Counter((v[0][1],v[1]) for v in bad).most_common(14)); print(bad[:10])

"""the kiss close-up in the black coat. python3 kiss_black.py test | main -> kissout/dog_black.png, every picture where dog.png has it (as silver/kiss_close.py)"""
import sys, os, json, numpy as np
from PIL import Image
sys.argv, ARG = ['kiss_make.py','none'], sys.argv[1]
import kiss_make as KM, newdog as W
F, K, KC = KM.kissface, KM.kiss, KM.kiss.KC
CO,PA,EA=W.COATB,W.PALEB,W.EARB; mx=lambda r,w:[(c,k) for c,k in zip(r,w) if k]
F.MIX.clear(); F.MIX.update(mask=mx(CO,(2,10,18,24,20,13,8,5)),white=mx(PA,(0,0,4,14,26,28,18,6)),grey=mx(PA,(8,14,20,24,20,14))+mx(CO,(0,0,0,0,6,8,8)),cream=mx(PA,(10,18,22,18,10))+mx(CO,(0,0,0,6,8,10,10)),
    tan=mx(CO,(0,6,14,22,24,18,12,8)),tan_dk=mx(CO,(4,18,28,28,16,6)),earin=mx(EA,(4,20,30,28,14,4)))
F.C={k:(v if k in W.KEEP or k in 'ip' or not v[3] else (*W.black_of(v[:3]),255)) for k,v in F.C.items()}
F.C['l']=(*CO[2],255); F.C['x']=(*PA[3],255); F.C['t']=(*PA[1],255); F.C['p']=(134,88,56,255); F.C['i']=(84,51,33,255)      # the rim round his eye dark, the light in it brown
_e=F.ears
def ears(*a):
    keep=dict(F.C); F.C.update({c:(*v,255) for c,v in zip('vwyx',(EA[4],EA[5],CO[6],EA[4]))})
    try: _e(*a)
    finally: F.C.clear(); F.C.update(keep)
F.ears=ears
def dec(im):
    im=im.copy(); t=(im[...,3]>0)&(im[...,3]<255); T=np.array([(0,0,0)]+W.TAGS,np.uint8); im[t,:3]=T[im[t,3]]; im[t,3]=255; c=im[...,0].astype(int)*65536+im[...,1].astype(int)*256+im[...,2]
    for y,x in zip(*np.nonzero(~t&(im[...,3]>0)&np.isin(c,W.FURCODES))): im[y,x,:3]=W.black_of(im[y,x,:3])
    return im
_f=KC.face; KC.face=lambda *a,**k: dec(_f(*a,**k))
K.LUTS['fur']=K.lut(np.array(sorted({tuple(v) for v in (*CO,*PA,*EA,*W.SOCKB)}|{(3,4,5),(254,254,252),(52,28,22),(84,51,33),(134,88,56)}|{tuple(int(v*f) for v,f in zip(q,W.FARSH)) for q in W.SOCKB}),np.float32))
W.DR.ITEM=W.Coat()
if ARG=='test':
    fr=[]
    for i,f in enumerate(K.frames()):
        if i>=48 and (i-48)%8==0: fr.append(f)
        if len(fr)>=12: break
    o=Image.new('RGB',(4*640,3*360),(178,212,150))
    for i,f in enumerate(fr): im=Image.fromarray(f).resize((640,360),0); o.paste(im,(i%4*640,i//4*360),im)
    o.save('z.png')
else:
    folder=W.where.APP+'Sprites/kiss'; doc=json.load(open(folder+'/kiss.json')); d=doc['dog']; ref=np.array(Image.open(folder+'/dog.png').convert('RGBA')); out=np.zeros_like(ref); done=np.zeros(len(d['rects']),bool); off=i=0
    for im in K.frames():
        cur=dict(K.CUR); K.CUR.clear()
        if K.MARK.get('come') is None: continue
        if i==doc['dogFrames']: break
        for part,where in (('body',d['under']),('head',d['over'])):
            p,x,y=where[3*i:3*i+3]
            if p<0 or done[p]: continue
            rx,ry,w,h=d['rects'][p]; q=cur[part][y:y+h,x:x+w]; r=ref[ry:ry+h,rx:rx+w]; assert q.shape[:2]==(h,w),(i,part); off+=int(((q[...,3]>0)!=(r[...,3]>0)).sum())
            q=q.copy(); m=r[...,3]>0; q[m&(q[...,3]==0)]=(3,4,5,255); q[~m]=0; out[ry:ry+h,rx:rx+w][m]=q[m]; done[p]=True
        i+=1
    assert done.all(); v=out.view(np.uint32)[...,0]; cols,ix=np.unique(v,return_inverse=True); c=cols.view(np.uint8).reshape(-1,4); im=Image.fromarray(ix.reshape(v.shape).astype(np.uint8),'P'); im.putpalette(c[:,:3].tobytes()); os.makedirs('kissout',exist_ok=True); im.save('kissout/dog_black.png',transparency=c[:,3].tobytes(),optimize=True)
    b=np.array(Image.open('kissout/dog_black.png').convert('RGBA')); assert np.array_equal(b[...,3],ref[...,3]); print(len(done),'pictures',off,'edge pixels moved to match',len(cols),'colours')

"""draws him as the app does: final32/strips + final32/wear.json. dress(clip,i,keys) -> 128x128"""
import json,numpy as np
from PIL import Image
L=lambda p:np.array(Image.open(p).convert('RGBA'))
WJ=json.load(open('final32/wear.json')); IT={e['key']:e for e in WJ['items']}; _c={}
def ld(p):
    if p not in _c: _c[p]=L(p)
    return _c[p]
def over(d,s):
    a=s[...,3:]/255.; m=s[...,3]>0; b=d[...,3:]/255.; o=a+b*(1-a); c=np.where(o>0,(s[...,:3]*a+d[...,:3]*b*(1-a))/np.maximum(o,1e-6),0); d[m]=np.concatenate([c,o*255],-1)[m].round().astype(np.uint8)
def dress(n,i,keys=()):
    s=ld(f'final32/strips/{n}.png'); q=np.zeros((128,128,4),np.uint8); i=min(i,s.shape[1]//96-1); q[16:112,16:112]=s[:,i*96:i*96+96]
    for k in sorted(keys,key=lambda k:WJ['order'].index(IT[k]['slot'])):
        e=IT[k]; r,x,y=e['clips'][n][3*i:3*i+3]
        if r>=0: X,Y,w,h=e['rects'][r]; sub=q[y+16:y+16+h,x+16:x+16+w]; over(sub,ld('final32/'+e['file'])[Y:Y+h,X:X+w][:sub.shape[0],:sub.shape[1]])
    return q

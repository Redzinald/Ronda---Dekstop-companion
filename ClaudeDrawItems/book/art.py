"""Small helpers and the little things on the tabs."""
from paths import *
import sys,random,math
from menu_look import *
from menu_look import P as PAL
import numpy as np
from PIL import Image,ImageDraw
p=PAL['day']; SP=REPO+'/src/App/Assets/Sprites/strips/'
def frame(n,k,box=None):
    s=Image.open(SP+n+'.png').convert('RGBA'); f=s.crop((k*96,0,k*96+96,96)); return f.crop(f.getbbox()) if box is None else f
def hexa(c): return rgba(c)
def vec(w,h,draw,outline='2a1a10'):
    """shapes at 8x, sampled at pixel centres, with a dark pixel edge"""
    S=8; im=Image.new('RGBA',(w*S,h*S),CLEAR); draw(ImageDraw.Draw(im),S); a=np.array(im)[S//2::S,S//2::S]
    o=np.zeros((h+2,w+2,4),np.uint8); o[1:-1,1:-1]=a; m=o[...,3]>0; e=np.zeros_like(m)
    e[1:]|=m[:-1]; e[:-1]|=m[1:]; e[:,1:]|=m[:,:-1]; e[:,:-1]|=m[:,1:]; o[e&~m]=hexa(outline); return Image.fromarray(o)
PAW=['..kk..kk..','.kkkk.kkkk','.kkkk.kkkk','..kk..kk..','kk......kk'[:10],'kkk.kk.kkk','.k.kkkk.k.','..kkkkkk..','..kkkkkk..','...k..k...']
PAW=['...kk.kk...','..kkk.kkk..','..kkk.kkk..','kk.kk.kk.kk','kkk.....kkk','kkk.kkk.kkk','.k.kkkkk.k.','..kkkkkkk..','..kkkkkkk..','..kkk.kkk..']
def paw(c,alpha=255,seed=None,scale=1,rot=0):
    a=glyph(PAW,{'k':c}).im
    if scale!=1 or rot:
        a=a.resize((a.width*8,a.height*8),0).rotate(rot,expand=True,resample=0); w,h=a.width*scale/8,a.height*scale/8; a=a.resize((round(w),round(h)),0)
    n=np.array(a); r=np.random.RandomState(seed or 1)
    m=n[...,3]>0; n[...,3]=np.where(m,alpha,0)
    if seed: n[m&(r.rand(*m.shape)<.09),3]=0
    return Image.fromarray(n)
# ---- things he buried
def E(d,S,x,y,w,h,c): d.ellipse([x*S,y*S,(x+w)*S-1,(y+h)*S-1],fill=hexa(c))
def R(d,S,x,y,w,h,c): d.rectangle([x*S,y*S,(x+w)*S-1,(y+h)*S-1],fill=hexa(c))
def G(d,S,pts,c): d.polygon([(a*S,b*S) for a,b in pts],fill=hexa(c))
def bowl(d,S):
    E(d,S,2,1,24,10,'8a5228'); E(d,S,5,0,18,7,'a5642f'); 
    for x,y in((8,2),(14,1),(18,3),(11,4)): R(d,S,x,y,2,1,'c98a48')
    G(d,S,[(0,6),(28,6),(25,21),(3,21)],'f3e6cd'); G(d,S,[(20,6),(28,6),(25,21),(19,21)],'d8c096'); R(d,S,0,5,28,2,'fffaf0'); R(d,S,3,9,2,6,'fffaf0')
    for x,y,w,h in((11,10,2,2),(14,9,2,2),(17,10,2,2),(12,13,6,4)): R(d,S,x,y,w,h,'8a5228')
def tball(d,S):
    E(d,S,0,0,24,24,'c9e03a'); E(d,S,2,2,19,18,'dcf04e'); E(d,S,5,4,8,6,'eefa95')
    d.arc([-14*S,3*S,8*S,27*S],-80,60,fill=hexa('fffaf0'),width=2*S); d.arc([15*S,-6*S,38*S,18*S],100,240,fill=hexa('fffaf0'),width=2*S)
def shoe(d,S):
    G(d,S,[(0,15),(3,11),(12,7),(17,2),(27,2),(29,8),(29,16),(0,18)],'4f8fd0'); G(d,S,[(14,8),(18,4),(26,4),(27,9),(20,12)],'2b4c78'); G(d,S,[(2,14),(12,9),(16,11),(8,15)],'8fc0ec')
    R(d,S,0,16,30,3,'fffaf0'); R(d,S,0,18,30,1,'d8c096')
    for x,y in((26,-2),(22,-3),(27,2)): d.ellipse([x*S,y*S,(x+5)*S,(y+6)*S],fill=CLEAR)      # bitten heel
    d.ellipse([-3*S,10*S,3*S,15*S],fill=CLEAR)
    for x in(5,9,13): R(d,S,x,12-(x-5)//3,1,1,'3569a4')
def hoop(d,S):
    for k in range(12):
        d.arc([0,0,25*S-1,25*S-1],k*30,k*30+30,fill=hexa('d8433a' if k%2 else 'fffaf0'),width=4*S)
def bell(d,S):
    G(d,S,[(6,5),(18,5),(23,21),(1,21)],'d9a23a'); G(d,S,[(7,6),(11,6),(8,20),(3,20)],'f3cf73'); G(d,S,[(16,6),(18,5),(23,21),(18,21)],'a87422'); R(d,S,1,20,22,2,'a87422'); R(d,S,9,22,6,3,'5f6a73')
    R(d,S,2,1,20,4,'a82c2a'); R(d,S,2,1,20,1,'d8433a'); R(d,S,10,0,4,6,'b9c3ca')
def bed(d,S):
    E(d,S,0,4,32,16,'a82c2a'); E(d,S,0,2,32,15,'d8433a'); E(d,S,4,4,24,10,'8f2423'); E(d,S,6,6,20,8,'f0c68a')
    for x in(3,9,21,27): R(d,S,x,14,1,3,'fffaf0')
def tag(d,S):
    d.ellipse([8*S,0,15*S,7*S],outline=hexa('9aa5ad'),width=int(1.6*S)); E(d,S,1,5,21,20,'d9a23a'); E(d,S,2,6,18,17,'f3cf73')
    for x,y,w,h in((6,11,2,3),(9,9,2,3),(12,9,2,3),(15,11,2,3),(8,14,7,5)): R(d,S,x,y,w,h,'8a5228')
def ruler(d,S):
    R(d,S,3,0,11,26,'d09556'); R(d,S,3,0,2,26,'f0c68a')
    for i,y in enumerate(range(3,26,4)): R(d,S,8 if i%2 else 10,y,6,1,'3a2113')
OBJ={'breed':vec(23,26,tag),'feed':vec(28,22,bowl),'play':vec(24,24,tball),'bored':vec(30,20,shoe),'train':vec(25,25,hoop),'nip':vec(24,26,bell),'sleep':vec(32,21,bed),'grow':vec(17,26,ruler)}
def bitemask(im,circles):
    a=np.array(im); yy,xx=np.mgrid[:im.height,:im.width]
    for x,y,r in circles: a[(xx-x)**2+(yy-y)**2<=r*r]=0
    return Image.fromarray(a)
def edged(im,c):
    a=np.array(im); m=a[...,3]>0; q=np.pad(m,1); inn=q[:-2,1:-1]&q[2:,1:-1]&q[1:-1,:-2]&q[1:-1,2:]; a[m&~inn]=hexa(c); return Image.fromarray(a)
def drop(im,o,x,y,dx=0,dy=2,a=80):
    s=np.zeros((o.height,o.width,4),np.uint8); s[np.array(o)[...,3]>0,3]=a; t=Image.new('RGBA',im.size,CLEAR); t.paste(Image.fromarray(s),(x+dx,y+dy)); im.alpha_composite(t); im.alpha_composite(o,(x,y))

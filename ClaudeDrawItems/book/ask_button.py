"""The ? button, carved into the wood of the menu's own corner button (18 x 19, like gear and close) -> Assets/Menu/ask_button_day_2f.png, _night_2f.png (normal, lit) and preview/ask.png (normal, lit, pressed at 2x)"""
from paths import *
import numpy as np
from PIL import Image
M=REPO+'/src/App/Assets/Menu/'; pic=lambda n:Image.open(M+n+'.png').convert('RGBA')
Q=["..XXXX..",".XXXXXX.","XXX..XXX","XX....XX",".....XXX","....XXX.","...XXX..","...XX...","........","...XX...","...XX..."]
rgb=lambda h:np.array([int(h[i:i+2],16) for i in(0,2,4)])
# grain: (x, y, length), they run on through the letter's edge like in a real board
GRAIN=[(2,3,3),(12,2,4),(1,6,4),(13,5,4),(2,9,5),(12,9,3),(14,11,3),(1,12,4),(6,13,2),(12,13,4),(4,14,5)]
mix=lambda p,q,k:(p*(1-k)+q*k).round().astype(int)
def carve(a,x0,y0,wood,dark,hi,edge):
    """cuts the ? into the wood that's there: the near wall lies in shadow, the far one in the light, and the far edge catches it"""
    s=np.zeros(a.shape[:2],bool)
    for y,r in enumerate(Q):
        for x,c in enumerate(r): s[y0+y,x0+x]=c=='X'
    n=lambda dy,dx:np.roll(s,(dy,dx),(0,1)); lip=(n(1,1)|n(1,0)|n(0,1))&~s; a[lip,:3]=mix(wood,hi,.95)
    top=s&~(n(1,0)&n(0,1)); low=s&~(n(-1,0)&n(0,-1))&~top; a[s&~top&~low,:3]=mix(edge,dark,.38); a[low,:3]=mix(edge,dark,.75); a[top,:3]=mix(edge,rgb('120803'),.35)
def light(im,x0,y0,day=False):
    """the mouse is over it: a soft warm light in the cut, a dark shadow around the ? so it stays clear, and only a breath of light on the wood"""
    a=np.array(im); s=np.zeros(a.shape[:2],bool)
    for y,r in enumerate(Q):
        for x,c in enumerate(r): s[y0+y,x0+x]=c=='X'
    n=lambda m:m|np.roll(m,1,0)|np.roll(m,-1,0)|np.roll(m,1,1)|np.roll(m,-1,1); r1=n(s)&~s; r2=n(n(s))&~n(s); r3=n(n(n(s)))&~n(n(s)); face=np.zeros_like(s); face[1:18,1:17]=1; roll=lambda dy,dx:np.roll(s,(dy,dx),(0,1)); wall=s&~(roll(1,0)&roll(0,1)); tone=lambda m,c,k:a.__setitem__((m&face,slice(0,3)),mix(a[m&face,:3].astype(int),rgb(c),k))
    tone(r1,'2a1408',.72 if day else .78); tone(r2,'f2a03a',.20 if day else .16); tone(r3,'f2a03a',.09 if day else .07); a[s,:3]=rgb('ffdf98'); a[wall,:3]=rgb('f2b655')
    return Image.fromarray(a)
def colours(t): a=np.array(pic(f'corner_buttons_{t}_3f').crop((0,38,18,57)))[...,:3].astype(int); return a[13,8].copy(),a[15,8].copy(),a[1,8].copy(),a[0,8].copy()
def sign(t):
    """the other idea: cut right into the Ronda sign, behind his name"""
    a=np.array(pic(f'sign_{t}')); carve(a,93,20,*colours(t)); return Image.fromarray(a)
def button(t):
    a=np.array(pic(f'corner_buttons_{t}_3f').crop((0,38,18,57))); wood=a[13,8,:3].astype(int).copy(); dark=a[15,8,:3].astype(int); hi=a[1,8,:3].astype(int); edge=a[0,8,:3].astype(int)
    a[2:15,1:17,:3]=wood
    for x,y,l in GRAIN: a[y,x:min(17,x+l),:3]=mix(wood,dark,.55)
    a[7,2:4,:3]=mix(wood,dark,.55); a[4,15,:3]=mix(wood,dark,.8)
    carve(a,5,3,wood,dark,hi,edge)
    return Image.fromarray(a)
tint=lambda im,c,k:Image.fromarray(np.dstack([(np.array(im)[...,:3]*(1-k)+rgb(c)*k).round().astype(np.uint8),np.array(im)[...,3]]))
up=lambda q,n:q.resize((q.width*n,q.height*n),0); B={}
for t in('day','night'):
    b=button(t); B[t]=(b,light(b,5,3,t=='day')); S=Image.new('RGBA',(18,38),(0,0,0,0)); S.paste(B[t][0],(0,0)); S.paste(B[t][1],(0,19)); S.save(M+f'ask_button_{t}_2f.png')      # normal, lit
S=Image.new('RGBA',(18,57),(0,0,0,0)); [S.paste(b,(0,19*i)) for i,b in enumerate((B['day'][0],B['day'][1],light(tint(B['day'][0],'281405',.22),5,3,True)))]; up(S,2).save(HERE+'/preview/ask.png')      # normal, lit, pressed

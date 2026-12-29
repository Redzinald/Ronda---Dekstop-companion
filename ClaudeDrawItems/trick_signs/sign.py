"""The two signs after a try at a trick, for the grown dog -> Sprites/trick_sign.png and trick_sign.json (docs/clips/trick-signs.md). Run build.py first.

signs_base.png + .json: the puppy's boards, names, rosette, nails and earth, drawn by claude/trick_message.py in the claude.ai Project.
Here they get longer posts (learned 27 of his pixels, failed 21) and photos of the grown dog."""
import json, math, os, sys
import numpy as np
from PIL import Image, ImageDraw
HERE=os.path.dirname(os.path.abspath(__file__)); REPO=os.path.dirname(os.path.dirname(HERE)); sys.dont_write_bytecode=True; sys.path[:0]=[os.path.dirname(HERE),HERE]
import raven
from menu_look import P, Art, picture
from sfx_signs import SIGN
APP=REPO+'/src/App/Assets/Sprites/'; NAMES=dict(paw='GivePaw',spin='Spin',roll='RollOver',five='HighFive',flip='Backflip',kiss='Kiss'); TRICKS=('paw','spin','roll','five','flip','kiss'); LONGER={1:27,0:21}; PH=64
FILES=dict(paw='fail_give_paw',spin='fail_spin',roll='fail_roll_over',five='fail_high_five',flip='fail_backflip',kiss='fail_kiss')
SHOT=dict(paw=(62,8,None),spin=(94,-4,-11),roll=(29,-6,None),five=(128,-4,None),flip=(112,-5,None),kiss=(100,-6,None))      # frame, his 96 px frame's left and top in the photo (None: he's on the grass)
GOOD=dict(paw=('paw_offer_loop',8,8,'head'),spin=('happy_spin',9,-8,-11),roll=('trick_roll',26,-6,None),five=('high_five_loop',4,1,'head'),flip=('trick_flip',29,2,'air'),kiss=('kiss_wag',20,-9,-14))      # clip, frame, left, top ('head': his ears just fit, his feet don't)
TILT=(0,7,17,9,14,12)
def strip(p,w=96): a=np.array(Image.open(p).convert('RGBA')); a[a[...,3]==0]=0; return [a[:,i:i+w].copy() for i in range(0,a.shape[1],w)]
FAIL={k:strip(APP+f'strips/{v}.png') for k,v in FILES.items()}; RAVEN=raven.flap()
rgb=lambda h:tuple(int(h.lstrip('#')[i:i+2],16) for i in (0,2,4)); mix=lambda a,b,t:'%02x%02x%02x'%tuple(round(x+(y-x)*t) for x,y in zip(rgb(a),rgb(b)))
big=lambda im:im.resize((im.width*2,im.height*2),0); YARD=picture('foreground_day')
def nailhead(im,x,y,p):
    n=p['nail']; hi,lo=mix(n,'ffffff',.62),mix(n,'000000',.5); q=im.load(); dark=(60,40,25)
    for dx,dy,c in ((0,-1,n),(1,-1,n),(-1,0,n),(0,0,hi),(1,0,mix(n,'ffffff',.3)),(2,0,n),(-1,1,n),(0,1,mix(n,'ffffff',.3)),(1,1,n),(2,1,lo),(0,2,lo),(1,2,lo)): q[x+dx,y+dy]=rgb(c)+(255,)
    for dx,dy in ((-1,3),(0,3),(1,3),(2,2),(3,1),(3,0)): q[x+dx,y+dy]=dark+(255,)
def yard(t,look,good):
    im=Image.new('RGBA',(84,PH),'#93cdea'); d=ImageDraw.Draw(im); o=PH-56
    for y,c in ((8+o,'#a3d6ee'),(16+o,'#b5dff1')): d.rectangle((0,y,83,PH),fill=c)
    for cx,cy in ((16,7+o//2),(64,11+o//2)): d.rectangle((cx-8,cy,cx+8,cy+2),fill='#ffffff'); d.rectangle((cx-5,cy-2,cx+3,cy),fill='#ffffff'); d.rectangle((cx-6,cy+3,cx+7,cy+3),fill='#dcedf5')
    d.rectangle((0,44+o,83,PH),fill='#5fa544'); im.alpha_composite(YARD.crop((4,60,88,116)),(0,o)); im.alpha_composite(Image.new('RGBA',im.size,(214,236,232,96)))
    if t=='flip':                                            # the wall he slid down
        d.rectangle((0,0,10,PH),fill='#bf8348'); d.line((10,0,10,PH),fill='#3a2113'); d.line((9,0,9,PH),fill='#8a5a30')
        for y in range(6,PH,9): d.line((0,y,9,y),fill='#3a2113'); d.line((0,y+1,8,y+1),fill='#d79f60')
    n,x,y=GOOD[t][1:] if good else SHOT[t]; f=Image.fromarray(strip(APP+f'strips/{GOOD[t][0]}.png')[n] if good else FAIL[t][n]); b=f.getbbox(); y=PH-3-b[3] if y is None else 5-b[1] if y=='head' else PH-10-b[3] if y=='air' else y; foot=y+b[3]
    if foot<PH: sh=Image.new('RGBA',im.size); ImageDraw.Draw(sh).ellipse((x+b[0]+3,foot-4,x+b[2]-4,foot+1),fill=(20,50,20,80)); im.alpha_composite(sh)
    if t=='spin' and not good: r=Image.fromarray(RAVEN[8]); im.paste(r,(0,-24),r)                    # and the culprit
    im.paste(f,(x,y),f)
    s=Image.new('RGBA',im.size); e=ImageDraw.Draw(s); e.polygon((56,0,66,0,40,PH,30,PH),fill=(255,255,255,26)); e.polygon((70,0,73,0,47,PH,44,PH),fill=(255,255,255,26)); im.alpha_composite(s)
    if look=='night': im.alpha_composite(Image.new('RGBA',im.size,(12,14,50,62)))
    return im
def photo(t,look,good=0):
    p=P[look]; h=PH+18; o=Image.new('RGBA',(96,h),'#'+p['co']); d=ImageDraw.Draw(o)
    d.rectangle((2,2,93,h-3),fill='#'+p['cf']); d.rectangle((2,2,93,3),fill='#'+p['cl']); d.rectangle((2,h-4,93,h-3),fill='#'+p['cd']); d.rectangle((4,4,91,h-11),fill='#'+p['cd']); o.alpha_composite(yard(t,look,good),(6,6))
    for x in (0,94):
        for y in (0,h-2): d.rectangle((x,y,x+1,y+1),fill=(0,0,0,0))
    d.line((88,h-3,93,h-8),fill='#'+p['cd']); return o
def tilted(ph,deg,look):
    """turned round its left nail, nearest pixels only, with its shadow; the photo's corner at 10, 8"""
    k=4; S=(136,134); b=Image.new('RGBA',S); b.paste(ph,(10,8)); im=b.resize((S[0]*k,S[1]*k),0).rotate(-deg,Image.NEAREST,center=(20*k,16*k)).resize(S,0); n=3 if deg==0 else 6
    s=Image.new('RGBA',S); s.paste((25,12,4,95),(2,n),im.getchannel('A').point(lambda v:255 if v else 0)); s.alpha_composite(im); lay=Image.new('RGBA',(68,67)); nailhead(lay,9,7,P[look])
    if deg==0: nailhead(lay,48,7,P[look])
    s.alpha_composite(big(lay)); return s
def longer(im,good=0):
    """the posts, LONGER of his pixels more: a piece of them once again, a grain's step (17) from its own place so that no seam shows"""
    a=np.array(im); k=LONGER[good]; cut=2*(5+(48 if good else 52)+4+k); n=2*k; return Image.fromarray(np.vstack([a[:cut],a[cut-n:cut],a[cut:]]))
def pack(pics,w,png,js=None):
    x=y=h=0; M={}; at=[]
    for k,im in sorted(pics.items(),key=lambda v:-v[1].height):
        if x+im.width>w: x,y,h=0,y+h,0
        at.append((im,x,y)); M[k]=[x,y,im.width,im.height]; x+=im.width; h=max(h,im.height)
    S=Image.new('RGBA',(w,y+h)); [S.paste(i,(a,b)) for i,a,b in at]; S.save(png,optimize=True); return M
if __name__=='__main__':
    old=Image.open(HERE+'/signs_base.png').convert('RGBA'); M=json.load(open(HERE+'/signs_base.json')); cut=lambda k:old.crop((M[k][0],M[k][1],M[k][0]+M[k][2],M[k][1]+M[k][3])); pics={}
    for l,L in (('day','Day'),('night','Night')):
        for t,T in NAMES.items():
            pics[f'learned{T}{L}']=longer(cut(f'{t}_1_{l}'),1); pics[f'failed{T}{L}']=longer(cut(f'{t}_0_{l}')); pics[f'name{T}{L}']=cut(f'name_{t}_{l}'); pics[f'goodPhoto{T}{L}']=tilted(photo(t,l,1),0,l); ph=photo(t,l)
            for j,g in enumerate(TILT): pics[f'badPhoto{T}{j}{L}']=tilted(ph,g,l)
        for g,G in ((1,'Learned'),(0,'Failed')):
            pics[f'earth{G}{L}']=cut(f'ridge{g}_{l}')
            for j,s in enumerate(('Left','Right')): pics[f'heap{G}{s}{L}']=cut(f'ground{g}{j}_{l}')
    for j in range(8): pics[f'rosette{j}']=cut(f'ros{j}')
    for j in range(4): pics[f'nail{j}']=cut(f'nail{j}')
    P_=pack(pics,2040,APP+'trick_sign.png')
    J=dict(file='trick_sign.png',fps=32,leadFrames=26,shakeFrames=36,
        riseY=[130,125,119,114,110,109,110,111,111,110,104,96,86,78,72,70,70,72,73,73,72,66,56,44,32,20,10,3,-2,-4,-4,-3,-1,0,1,0],dropY=[0,1,4,9,16,25,36,49,64,81,100,121,134],stayMs=5000,
        earthY=[16,14,12,11,12,12,11,10,9,9,10,10,9,8,7,7,8,8,7,6,5,5,6,6,5,4,3,3,4,4,3,2,1,1,2,1,0,0,0,0,0,0,0,1,1,2,2,3,4,5,6,7,8,9,10,11,12,13,14,15,16],
        clods=[dict(frame=f,speed=v,count=n,allAlong=a) for f,v,n,a in ((6,50,5,True),(13,65,7,True),(19,80,8,True),(25,95,10,True),(31,105,11,True),(36,120,9,False),(46,135,9,False),(57,160,12,False))],
        learned=dict(width=179,height=134,rosetteAfterMs=200,rosetteFrameMs=50,rosette=[0,1,1,2,2,2,2,2,2,2,2,2,3,4,5,6,7,2]),failed=dict(width=184,height=128,slipAfterMs=380,slipFrameMs=60,slipDegrees=list(TILT)),
        sounds=SIGN,at=dict(name=[136,17],photo=[22,12],rosette=[262,14]),pictures=P_)
    t=json.dumps(J,indent=1); import re; t=re.sub(r'\[\s+([-\d,\s]+?)\s+\]',lambda m:'['+re.sub(r'\s+','',m[1])+']',t); open(APP+'trick_sign.json','w',encoding='utf-8',newline='\n').write(t+'\n')

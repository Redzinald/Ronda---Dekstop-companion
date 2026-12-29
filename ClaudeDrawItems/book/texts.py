"""The texts of the book and where they stand (CH). assets.py runs it."""
from paths import *
import os; MARKED=os.environ.get('MARKS')=='1'      # MARKS=1: with page counter and dog marks
import json,os,sys,re
WI='#2e180b';BR='#6e4c28'
from PIL import ImageFont
import html as H
FT={b:ImageFont.truetype(REPO+'/src/App/Assets/Fonts/Jersey%d-Regular.ttf'%(15 if b else 10),27 if b else 18.667) for b in(0,1)}
def t(x,y,txt,c=WI,big=0,w=None,al='',tag='div',o=(0,0)):
    if al:                                  # whole pixels, so the letters stay sharp
        if '<br>' in txt: return ''.join(t(x,y+28*i,q,c,big,w,al,tag if i==0 else 'div',o) for i,q in enumerate(txt.split('<br>')))
        n=FT[big].getlength(H.unescape(txt)); x=round(x+(w-n)/(2 if al=='center' else 1)); w=None; al=''
    f="font-family: 'Jersey 15', monospace; font-size: 27px; line-height: 28px" if big else "font-family: 'Jersey 10', monospace; font-size: 18.667px; line-height: 20px"
    return f'<{tag} style="position: absolute; margin: 0; left: {x+o[0]}px; top: {y+o[1]}px; {"width: %dpx; "%w if w else "white-space: nowrap; "}{"text-align: %s; "%al if al else ""}color: {c}; font-weight: 400; {f}">{txt}</{tag}>\n'
def a(x,y,w,h,to,label): return f'<a href="{to}.dc.html" aria-label="{label}" style="position: absolute; left: {x}px; top: {y}px; width: {w}px; height: {h}px"></a>\n'


T_=lambda x,y,s,**k:t(x,y,s,**k)
def para(y,txt,c=WI,x=384,w=272):
    n=len(wrap(txt,w)); return t(x,y,txt,c=c,w=w),y+20*n
def wrap(txt,w):
    out=[];cur=''
    for q in H.unescape(txt).split():
        if FT[0].getlength((cur+' '+q).strip())<=w: cur=(cur+' '+q).strip()
        else: out.append(cur); cur=q
    return out+[cur]
CH=[('About','Meet Ronda','Where are the sheep?',['An Australian Cattle Dog. He lives on your desktop and hates being bored.','Click him to open his menu. Drag him to put him somewhere else.','Look after his food, energy, mood and bond. You find them on Stats.'],None,None),
('Grow','Growing up','Was I ever that small?',['He starts as a puppy. After two weeks he&#39;s grown.','Puppies trip, miss and fall over. It gets a little better every day.','Look after him well and he learns faster.','The bigger he gets, the more he can do.'],None,None),
('Feed','Feeding','Can I eat?',['Press Feed and a bowl drops down. He can have a meal every 6 hours.'],['Full, ready for anything.','Getting hungry.','Too hungry to play.'],['Too early for a meal? Give him a snack.']),
('Energy','Energy','Do not disturb.',['Everything he does makes him tired. Sleep fills him up again.'],['Ready to play.','Getting tired.','Needs a nap.'],['Press Rest for a nap. At zero he drops down and sleeps, and nothing wakes him for about 15 minutes.']),
('Mood','Mood','Duck? Duck. DUCK!',['Pet him, feed him, play or do a trick. Mix it up, the same thing gets boring.'],['Happy, finds more bones.','Wants attention.','Misses you, no bones.'],['Do something together every day and your bond grows too.']),
('Bond','Bond','Act normal. He has snacks.',['Look after him every day and your bond grows. At each of these he brings you a reward and something new unlocks.'],[('Bond 20','He trusts you.'),('Bond 50','You&#39;re friends.'),('Bond 75','Best friends.'),('Bond 100','You&#39;re his human.')],['Leave him alone for days and it drops.']),
('Tricks','Tricks','That counts, right?',['Pick a trick on the Tricks tab and pay with bones. Then he gives it a go.','Teaching him can work or not. It depends on how young he is, how well you treat him, and your luck.'],None,None),
('Clothing','Clothing','You can&#39;t see me.',['Open Clothes and click something to put it on. Click again to take it off.','He wears one thing on each part: head, face, neck, body and paws.','Want more? Have a look in the Shop.','Some things belong together. See if you can find out which.'],None,None),
('Shop','The shop','I brought the money.',['You pay with bones. He finds them, and you click the one he brings.'],[('Snacks','three for one bone'),('Clothing','trying it on is free'),('Toys','new ways to play')],['A happy dog brings more bones.'])]
P_=lambda n:f'Short{n+1}'
tabs=lambda:''.join(a(680,38+42*i,62,36,P_(i),'Chapter '+CH[i][0]) for i in range(len(CH)))+a(624,36,36,36,'ShortCover','Close the book')
def spread(i):
    n,title,cap,P,M_,E=CH[i]; s=t(384,44,title,big=1,tag='h1')+t(40,362,cap,c=BR,w=294,al='center')+t(384,393,str(i+1),c=BR,big=1,w=226,al='center'); y=82
    for q in P: r,y=para(y,q); s+=r; y+=10
    if M_:
        if y>164: print('intro long',n,y)
        S_=n=='Shop'
        for j,q in enumerate(M_):
            if n=='Bond': s+=t(518,152+48*j,q[0])+t(518,170+48*j,q[1],c=BR); continue
            if S_: s+=t(502,145+68*j,q[0])+t(502,165+68*j,q[1],c=BR); continue
            L=wrap(q,168 if S_ else 142); s+=t(500 if S_ else 518,(150+66*j+31 if S_ else 146+52*j+21)-10*len(L),q,w=172 if S_ else 146); 
            if len(L)>2: print('row long',n,q,L)
        y=346 if S_ else 348 if n=='Bond' else 312
        for q in E: r,y=para(y,q); s+=r; y+=10
    if y>384: print('long',n,y)
    return s
B={}
B['ShortCover']=('scover','The closed book',392,468,t(66,47,'How to raise<br>a cattle dog',big=1,w=236,al='center',tag='h1')+a(14,330,336,104,'ShortContents','Open the book'))
B['ShortContents']=('s0','Contents',760,468,t(52,48,'How to raise<br>a cattle dog',big=1,tag='h1')+t(52,114,'Nine things to know.')+t(258,344,'It wasn&#39;t<br>me.',c=BR)
 +''.join(t(412,47+38*i,q[0],big=1) for i,q in enumerate(CH))+''.join(a(404,43+38*i,262,36,P_(i),'Open '+q[0]) for i,q in enumerate(CH))+tabs()+a(610,376,52,52,'Short1','Next page'))
for i in range(len(CH)): B[P_(i)]=(f's{i+1}',CH[i][1],760,468,spread(i)+tabs()+a(34,376,52,52,P_(i-1) if i else 'ShortContents','Back a page')+a(324,128,52,62,'ShortContents','To the contents')+a(610,376,52,52,P_(i+1) if i<len(CH)-1 else 'ShortCover','Next page' if i<len(CH)-1 else 'Close the book'))
for k,(img,title,w,h,body) in B.items():
    src=f'../../outw/{img}.png'
    open(f'site/project/{k}.dc.html','w').write(f'''<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8">
<title>{title}</title>
<script src="./support.js"></script>
</head>
<body>
<x-dc>
<helmet>
<link rel="stylesheet" href="https://fonts.googleapis.com/css2?family=Jersey+10&family=Jersey+15&display=swap">
<style>
body{{margin:0}}
a{{color:#2e180b}}a:hover{{background:rgba(120,70,20,.10)}}a:focus-visible{{outline:3px solid #ffd94f}}
</style>
</helmet>
<div style="position: relative; width: {w}px; height: {h}px; overflow: hidden">
<img src="{src}" alt="" style="position: absolute; left: 0; top: 0; width: {w}px; height: {h}px; image-rendering: pixelated">
{body}</div>
</x-dc>
<script type="text/x-dc" data-dc-script data-props='{{"$preview":{{"width":{w},"height":{h}}}}}'>
class Component extends DCLogic {{
renderVals() {{ return {{}}; }}
}}
</script>
</body>
</html>
''')

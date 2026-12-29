"""Draws the whole book into src/App/Assets/Book/: python3 ClaudeDrawItems/book/assets.py. What each file is: docs/clips/book.md."""
from paths import *
import os,sys,re,subprocess,shutil,math,random
import numpy as np
from PIL import Image,ImageDraw
import scipy.ndimage as nd
R=WORK+'/'; O=ASSETS+'Book/'
from playwright.sync_api import sync_playwright
F=REPO+'/src/App/Assets/Fonts/'
def shoot(L):
    ff=''.join(f"@font-face{{font-family:'Jersey {n}';src:url(file://{F}Jersey{n}-Regular.ttf)}}" for n in(10,15))
    with sync_playwright() as p:
        b=p.chromium.launch(executable_path='/usr/bin/google-chrome'); g=b.new_page(viewport={'width':760,'height':468})
        for k,o in L:
            h=open(f'site/project/{k}.dc.html').read(); m=re.search(r'</helmet>(.*)</x-dc>',h,re.S).group(1); f=f'site/project/_{k}.html'; open(f,'w').write(f'<style>{ff}body{{margin:0;background:transparent}}</style>'+m); g.goto('file://'+R+f); g.wait_for_timeout(250); g.screenshot(path=O+o,omit_background=True,clip=dict(x=0,y=0,width=392 if 'Cover' in k else 760,height=468)); os.remove(f)
def bare(x): subprocess.run([sys.executable,HERE+'/book.py'],env={**os.environ,'BARE':x},check=True,stdout=subprocess.DEVNULL)
if 1:
    subprocess.run([sys.executable,HERE+'/texts.py'],check=True)
    bare('cb'); shoot([('ShortContents','p0.png')]+[(f'Short{i}',f'p{i}.png') for i in range(1,10)]+[('ShortCover','front.png')]); bare('ct'); shoot([('ShortContents','p0n.png')])
    bare('')      # the whole cover
    shoot([('ShortCover','cover.png')])
from pages import *
up=lambda q,n=2:q.resize((q.width*n,q.height*n),0)
up(strap(64,11,True)).save(O+'strap.png'); up(bigtag()).save(O+'tag.png')
pg=Image.new('RGBA',(PW,PH),CLEAR); ImageDraw.Draw(pg).rectangle([6,0,PW-7,PH-6],fill=(255,255,255,255)); pb=bitemask(pg,[(-7,-5,20),(12,-8,14),(-9,16,12)]); m=Image.new('RGBA',(BW,BH),CLEAR); m.alpha_composite(pb,(PX,PY)); up(m).save(O+'mask.png')
subprocess.run([sys.executable,HERE+'/ask_button.py'],check=True)      # the ? button, carved
# --- eaten: the closed book after every bite
cov=np.array(Image.open(O+'cover.png').convert('RGBA')); H,W=234,196; al=cov[::2,::2,3]>120; yy,xx=np.mgrid[:H,:W]
BI=[(162,32,32),(118,26,32),(68,24,36),(20,44,38),(172,92,38),(20,112,40),(97,92,52),(170,146,36),(22,176,40),(162,198,40),(52,212,34),(97,176,60)]
def bite(x,y,r,k,s):
    a=np.arctan2(yy-y,xx-x); d=np.hypot(xx-x,yy-y); n=int(r*.34)+4; return d<r+k+np.abs(np.sin(a*n/2+s))*4.4-1
S=Image.new('RGBA',(392*4,468*3),CLEAR); pag=np.zeros((H,W),bool); led=np.zeros((H,W),bool)
for i,(x,y,r) in enumerate(BI):
    led|=bite(x,y,r,4,i); pag|=bite(x,y,r,-1,i+.8); left=al&~pag
    l,n=nd.label(left); z=nd.sum(left,l,range(1,n+1)) if n else []
    for q,v in enumerate(z):
        if v<420 or i==len(BI)-1: pag|=l==q+1
    left=al&~pag; c=cov.copy(); L=left&led; col=np.zeros((H,W,4),np.uint8); col[L]=hexa('f8edda'); dd=nd.distance_transform_edt(left); q=dd.astype(int); col[L&(q%2==0)]=hexa('d8c49c'); lid=left&~led; e=L&nd.binary_dilation(lid); col[e]=hexa('5a1515')
    o=left&~nd.binary_erosion(left,border_value=0)&nd.binary_dilation(pag&al); col[o]=hexa('2a1a10'); C=np.repeat(np.repeat(col,2,0),2,1); k=C[...,3]>0; c[k]=C[k]; c[~np.repeat(np.repeat(left|(~al&~nd.binary_dilation(pag,iterations=1)),2,0),2,1)]=0; sh=(c[...,3]>0)&(c[...,3]<240); keep=np.repeat(np.repeat(nd.binary_dilation(left,iterations=4),2,0),2,1); c[sh&~keep]=0; S.paste(Image.fromarray(c),(392*(i%4),468*(i//4)))
S.save(O+'eaten.png')
for f in sorted(os.listdir(O)): print(f,os.path.getsize(O+f)//1024,'KB',Image.open(O+f).size if f.endswith('png') else '',end=' | ')

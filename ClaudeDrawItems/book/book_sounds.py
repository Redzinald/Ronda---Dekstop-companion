"""The rulebook's sounds, cut out of real recordings (books, paper, a dog's collar tag, dogs eating). All from Freesound under CC0 (public domain: free in a game that's sold, no credit needed).
python3 ClaudeDrawItems/book/book_sounds.py fetches the recordings into WORK the first time (needs curl and ffmpeg) and writes Assets/Sounds/book_*.wav. Which sound comes when: docs/clips/book.md.
Nothing is glued on top of the drop or the chews: they're as recorded, only cut and levelled. Loudness is the app's kind: loudest 125 ms, A-weighted (sfx4.py)."""
from paths import *
import json,subprocess
import numpy as np
from scipy.io import wavfile
from sfx2 import SR,hp,lp
from sfx4 import finish,unit,loudest
REC=WORK+'/snd/rec/'; OUT=ASSETS+'Sounds/'
SOURCES={829502:('qubodup','Dog Munching Bell Pepper','829/829502_71257'),
 686544:('Troube','wooden button','686/686544_12843138'),391448:('saturdaysoundguy','Shirt Whoosh 1','391/391448_7280678'),836521:('Valerie-Vivegnis','Book dropped on table','836/836521_15375955'),
 393844:('envirOmaniac2','Book_open','393/393844_3082984'),
 573069:('j1987','book_open_close','573/573069_367313'),611827:('AKFeniks','Dog Collar Jingling','611/611827_7493314'),391350:('VithorMoraes','Flipping Pages','391/391350_1903647'),399669:('SoundsForHim','Close book','399/399669_7386498')}
def recording(i,C={}):
    p=f'{REC}{i}.wav'
    if not os.path.exists(p):
        os.makedirs(REC,exist_ok=True); subprocess.run(['curl','-sfL','-o',f'{REC}{i}.ogg',f'https://cdn.freesound.org/previews/{SOURCES[i][2]}-hq.ogg'],check=True); subprocess.run(['ffmpeg','-v','error','-y','-i',f'{REC}{i}.ogg','-ac','1','-ar',str(SR),p],check=True)
    if i not in C: C[i]=wavfile.read(p)[1]/32768
    return C[i]
def cut(i,a,b,up=.002,down=.06,low=50):
    """seconds a to b of a recording, eased in and out, without the rumble below `low` Hz"""
    x=recording(i); s=max(0,int((a-.2)*SR)); x=hp(x[s:int((b+.05)*SR)],low)[int(a*SR)-s:int(b*SR)-s].copy(); n,m=max(1,int(up*SR)),int(down*SR); x[:n]*=np.linspace(0,1,n); x[-m:]*=np.linspace(1,0,m)**1.5; return x
def lay(*parts):
    """(when, sound, how loud) on top of each other"""
    o=np.zeros(max(int(t*SR)+len(x) for t,x,_ in parts))
    for t,x,v in parts: s=int(t*SR); o[s:s+len(x)]+=unit(x)*v
    return o
fade=lambda x,t:x*np.exp(-np.arange(len(x))/SR/t)
def raw(i,a,b,up=.0005,down=.05):
    """as recorded: only cut, no filter, nothing on top"""
    x=recording(i)[int(a*SR):int(b*SR)].copy(); n,m=max(1,int(up*SR)),int(down*SR); x[:n]*=np.linspace(0,1,n); x[-m:]*=np.linspace(1,0,m)**1.5; return x
def start(i,a,b):
    """where the hit starts between a and b"""
    x=np.abs(recording(i)[int(a*SR):int(b*SR)]); return a+int(np.argmax(x>x.max()*.08))/SR
def level(x,la,peak): return x*10**(min(la-loudest(x),peak-20*np.log10(np.abs(x).max()))/20)      # only louder or softer
J=lambda a,b:cut(611827,a,b,.002,.1,300)
# name: how loud, highest peak, [(sound, seconds until the moment that has to fit)]
SET={
 'book_button':(-33,-8,[(lambda:lay((0,cut(686544,.028,.115,.001,.03),1),(.1,cut(686544,.313,.36,.001,.02),.55)),0)]),
 'book_fall':(-36,-8,[(lambda:lp(cut(391448,8.02,8.56,.05,.2,70),3000),0),(lambda:lp(cut(391448,1.96,2.5,.05,.16,70),3000),0)]),
 'book_open':(-27,-7,[(lambda:cut(393844,1.17,2.0,.08,.12,90),1.812-1.17),(lambda:cut(573069,7.62,8.36,.08,.14,90),8.143-7.62)]),
 'book_tag':(-33,-10,[(lambda:J(14.02,14.42),0),(lambda:J(19.2,19.5),0),(lambda:J(12.66,12.98),0)]),
 'book_page':(-30.5,-9,[(lambda a=a,b=b:lp(cut(391350,a,b,.015,.06,120),9000),0) for a,b in((1.33,1.82),(2.55,2.98),(3.22,3.64),(4.4,4.8),(4.97,5.4),(5.56,5.98),(6.1,6.5))]),
 'book_close':(-25,-5,[(lambda:cut(399669,1.0,1.8,.05,.16,60),1.49-1.0),(lambda:cut(573069,5.0,5.78,.08,.18,60),5.518-5.0)])}
# the drop: one real take of a heavy leather-bound book on wood, the user's pick
# the dog: single chews out of one recording of a dog munching a slice of pepper. (from, to), cut so that the crunch is there at once; one for each of the 12 bites, in this order. A chew that comes back is played a little slower
CHEW=dict(a=(.055,.335),b=(.379,.64),c=(.805,1.01),d=(1.018,1.215),e=(1.222,1.38),f=(1.387,1.6),g=(1.931,2.145),h=(2.855,2.99),k=(.655,.80))
MUNCH=[('b',1,1),('d',1,-1),('f',1,-1),('c',1,-1),('e',1,-1),('h',1,-1),('a',1,1),('g',1,-1),('d',.95,-1),('f',.95,-2),('e',.94,-2),('b',.95,1)]      # which, how fast, dB more or less
def chew(n,speed,db):
    a,b=CHEW[n]; x=hp(recording(829502)[:int(3.15*SR)],70); s=int((a-.012)*SR); y=x[s:int(b*SR)]; e=np.abs(y[:int(.05*SR)]); y=y[max(0,int(np.argmax(e>e.max()*.3))-int(.0015*SR)):].copy()       # 1.5 ms before it bites
    if speed!=1: y=np.interp(np.arange(0,len(y)-1,speed),np.arange(len(y)),y)
    n=int(.0012*SR); m=int(.05*SR); y[:n]*=np.linspace(0,1,n); y[-m:]*=np.linspace(1,0,m)**1.3; return level(y,-25+db,-3)
def about(x):
    P=np.abs(np.fft.rfft(x))**2; f=np.fft.rfftfreq(len(x),1/SR); s=lambda a,b:P[(f>=a)&(f<b)].sum()/P.sum()*100; return f'{len(x)/SR:5.2f} s  loud {loudest(x):6.1f}  peak {20*np.log10(np.abs(x).max()):5.1f}  <200 {s(0,200):3.0f}%  200-1k {s(200,1000):3.0f}%  1-4k {s(1000,4000):3.0f}%  >4k {s(4000,3e4):3.0f}%'
if __name__=='__main__':
    os.makedirs(OUT,exist_ok=True); W={}
    for n,(la,pk,v) in SET.items():
        W[n]=[(finish(f(),la,pk,fade=.001,tail=.02),h) for f,h in v]
        for i,(x,h) in enumerate(W[n],1): wavfile.write(f'{OUT}{n}_{i}.wav',SR,(np.clip(x,-1,1)*32767).astype(np.int16)); print(f'{n}_{i}'.ljust(14),about(x))
    t=start(836521,1.2,1.27); W['book_drop']=[(level(raw(836521,t-.002,2.1,.0005,.12),-19,-3),.002)]; W['book_bite']=[(chew(*c),.0015) for c in MUNCH]
    for n in('book_drop','book_bite'):
        for i,(x,h) in enumerate(W[n],1): wavfile.write(f'{OUT}{n}_{i}.wav',SR,(np.clip(x,-1,1)*32767).astype(np.int16)); print(f'{n}_{i}'.ljust(14),about(x),'moment',round(h,3))

"""Scratch: front paws redrawn by hand: the pastern runs straight into a compact foot that reaches forward, arched toes, no line over the ankle."""
import numpy as np
from fur import px, rnd
FAR={82:(28,"#54433#"),83:(28,"#544332"),84:(28,"#544332"),85:(28,"#554332"),86:(29,"#54432"),87:(29,"#54432"),88:(28,"#65443#"),89:(27,"#765443#"),90:(27,"#65t433#"),91:(28,"#######")}
NEAR={80:(34,"#766554#"),81:(34,"#766554#"),82:(34,"#766544#"),83:(35,"#66544#"),84:(35,"#66544#"),85:(35,"#66543#"),86:(35,"#66543#"),87:(35,"#76543#"),88:(34,"#765543#"),89:(33,"#7765543#"),90:(33,"#766t5t3#"),91:(33,"#65T5T43#"),92:(34,"#######")}
HFAR={85:(65,"#5443"),86:(65,"#5443#"),87:(65,"#54432"),88:(64,"#654433"),89:(63,"#765443"),90:(63,"#65t443"),91:(64,"######")}
HNEAR={86:(70,"#665443#"),87:(71,"#66543#"),88:(70,"#765543#"),89:(69,"#7765543#"),90:(69,"#766t5t3#"),91:(69,"#65T5T43#"),92:(70,"#######")}
def paws(a):
    """small round paws: a narrow ankle, then a foot only two pixels longer than it, with two short lines between the toes"""
    a=a.copy(); a[80:96,34:44]=0; a[82:96,20:35]=0; a[86:96,60:82]=0; a[85,60:69]=0
    for rows,sh in((FAR,.62),(NEAR,1.0),(HFAR,.6),(HNEAR,1.0)):
        for y,(x0,s) in rows.items():
            for i,ch in enumerate(s):
                x=x0+i
                if ch=='#': c=(3,4,5)
                elif ch=='t': c=px('cream',1.6,sh)
                elif ch=='T': c=px('cream',0,.72)
                else: c=px('cream',int(ch)-1+((rnd(x,(y+x%2)//2,61)-.5)*(2.6 if y<88 else 1.2)),sh)
                if (x,y) in((38,81),(38,82),(40,84),(74,86)): c=px('coat',6.8)      # a few blue-grey hairs, as on the rest of the legs
                a[y,x]=(*c,255)
    return a
if __name__=='__main__':
    from PIL import Image
    a=np.load('d1.npy'); b=paws(a); np.save('d1p.npy',b)
    o=Image.new('RGBA',(1500,1180),(178,212,150,255))
    for i,x in enumerate((np.load('d1p_twist.npy'),b)):
        o.alpha_composite(Image.fromarray(x[74:96,20:52]).resize((736,506),0),(i*760,10)); o.alpha_composite(Image.fromarray(x[14:96]).resize((672,574),0),(i*760,590))
    o.save('z.png')

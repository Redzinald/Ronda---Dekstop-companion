"""writes build2.py and atlas2.py: the repo's clothes/build.py and atlas.py on the new dog. make.py runs them"""
import where
import os
CL=where.GEN+'/clothes/'; s=open(CL+'build.py').read()
a=s.index("import dress as DR, allclips"); b=s.index("APP = os.path.join")
s=s[:a]+"import where, newdog as W, wearfix, allw, fast\nimport dress as DR, items as I, items2 as I2, items3, items4\nG = W.GR; NEW = os.path.abspath('out')\n"+s[b:]
for x,y in(("open(APP + 'ronda_anim.json')","open(where.BASE + 'ronda_anim.json')"),("ref = np.array(Image.open(APP + f'strips/{n}.png').convert('RGBA')); assert np.array_equal(np.concatenate(plain, 1), ref), n","assert np.array_equal(plain[..., 3], np.load(f'{NEW}/{n}.npy')[..., 3]), n"),
 ("names = [n for n in J['clips'] if not n.endswith('_zzz')]","names = [n for n in J['clips'] if not n.endswith('_zzz') and n in G and n.startswith(('bone_', 'bowl_')) == bool(os.environ.get('NOSNACK'))]"),
 ("    a, b = int(sys.argv[1])","    if os.environ.get('ONLY'): names = [n for n in names if n in os.environ['ONLY'].split(',')]\n    a, b = int(sys.argv[1])")):
    assert x in s; s=s.replace(x,y)
open('build2.py','w').write(s)
s=open(CL+'atlas.py').read(); s=s.replace("import json, io, os, sys, numpy as np, items as I","import json, io, os, sys\nimport where, newdog as W, wearfix\nimport numpy as np, items as I"); assert 'wearfix' in s
s=s.replace("open(A + 'ronda_anim.json')","open(where.BASE + 'ronda_anim.json')").replace("L(A + f'strips/","L('final/' + f'strips/").replace("else A\n","else 'final/'\n"); open('atlas2.py','w').write(s)

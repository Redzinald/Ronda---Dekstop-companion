"""Draws Ronda's look from start to end: python make.py [step ...]   (no step = all of them, about 1.5 hours on 2 cores)

clips     every clip at 16 fps -> out/, final/strips and the menu pictures of him
clothes   every piece on every clip -> ov/, final/clothes, final/wear.json (picks up where it stopped)
kiss      the kiss trick's close-up -> kissout/kiss
fast      32 fps for the clips in sel.py: a new pose after each frame, their clothes, moves and cues -> final32/
install   final32/ and kissout/kiss -> the app's Assets (not the silver coat)"""
import os, shutil, subprocess, sys
import where
CORES = max(1, min(4, os.cpu_count() or 1)); os.chdir(where.HERE)

def run(script, *args, snack=True):
    env = dict(os.environ, PYTHONUTF8='1')
    if not snack: env['NOSNACK'] = '1'                       # the bone and bowl clips are drawn without snack.py (clothes/README.md)
    return subprocess.Popen([sys.executable, script, *map(str, args)], env=env)

def wait(*jobs):
    if any([j.wait() for j in jobs]): sys.exit('stopped: ' + ' '.join(map(str, jobs[0].args[1:])))

def parts(script):
    for snack in (True, False): wait(*[run(script, i, CORES, snack=snack) for i in range(CORES)])

def clips():
    parts('allw.py'); wait(run('mk.py'))

def clothes():
    wait(run('mkbuild.py')); parts('build2.py'); wait(run('cl.py', 'clean')); wait(run('atlas2.py', 'final'))

def kiss():
    wait(run('kiss_make.py', 'dog')); wait(*[run('kiss_make.py', 'wear', i, CORES) for i in range(CORES)]); wait(run('kiss_make.py', 'json'))

def fast():
    for a, b in (('out', 'out16'), ('final', 'final16')): shutil.copytree(a, b, dirs_exist_ok=True)
    if not os.path.exists('build2.py'): wait(run('mkbuild.py'))
    parts('d32.py'); wait(run('chk32.py'))
    for snack in (True, False): wait(run('meta32.py', snack=snack))
    parts('build32.py'); wait(run('asm32.py')); wait(run('atlas32.py', 'final32')); wait(run('cl32.py'))

def install():
    for a, b in (('final32/strips', 'Sprites/strips'), ('final32/clothes', 'Sprites/clothes'), ('final32/Sounds', 'Sounds'), ('final32/Menu', 'Menu'), ('kissout/kiss', 'Sprites/kiss')):
        shutil.copytree(a, where.APP + b, dirs_exist_ok=True)
    for f in ('ronda_anim.json', 'wear.json'): shutil.copy(f'final32/{f}', where.APP + 'Sprites/' + f)

if __name__ == '__main__':
    steps = dict(clips=clips, clothes=clothes, kiss=kiss, fast=fast, install=install)
    for s in sys.argv[1:] or steps: steps[s]()

"""Draws the black coat (Coat.Silver in the app) into the app: python ClaudeDrawItems/black/make.py   (15 to 20 minutes on 2 cores)

pip install numpy pillow scipy opencv-python-headless

Every clip of ronda_anim.json -> Sprites/strips_silver/, the kiss close-up -> Sprites/kiss/dog_silver.png: the same names, frames and
outline as the default coat's (checked on every frame), so wear.json, ronda_anim.json and kiss.json hold for both. Run it after a
clip in strips/ has changed. The two puppy strips aren't touched.

It works in a copy of ClaudeDrawItems in a temporary folder: new_look/ draws him, blackcoat.py gives him the coat.
    black_stand.npy, black_head.npy   the approved standing picture and his head in it; every pose takes its colours from there
    blackcoat.py                      the coat, his face from every side, his expressions
    finish.py                         puts the 16 and 32 fps frames together and compares them with strips/
    kiss_black.py                     the close-up ("test" instead of "main": a sheet of it, z.png)"""
import os, shutil, subprocess, sys, tempfile
HERE = os.path.dirname(os.path.abspath(__file__)); GEN = os.path.dirname(HERE); APP = os.path.join(os.path.dirname(GEN), 'src', 'App', 'Assets')
CORES = max(1, min(4, os.cpu_count() or 1))


def main(tmp):
    skip = shutil.ignore_patterns('previews', '__pycache__', 'out', 'out16', 'mid', 'ov*', 'final*', 'dout', 'dov')
    shutil.copytree(GEN, os.path.join(tmp, 'ClaudeDrawItems'), ignore=skip); shutil.copytree(APP, os.path.join(tmp, 'src', 'App', 'Assets'))
    work = os.path.join(tmp, 'ClaudeDrawItems', 'new_look')
    for f in ('blackcoat.py', 'finish.py', 'kiss_black.py', 'black_stand.npy', 'black_head.npy'): shutil.copy(os.path.join(HERE, f), work)
    with open(os.path.join(work, 'newdog.py'), 'a', encoding='utf-8') as f: f.write("\nexec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'blackcoat.py'), encoding='utf-8').read())\n")

    def run(script, *args, parts=1, snack=True):
        env = dict(os.environ, PYTHONUTF8='1')
        if not snack: env['NOSNACK'] = '1'                                 # the bone and bowl clips are drawn without snack.py (clothes/README.md)
        jobs = [subprocess.Popen([sys.executable, script, *args, *([str(i), str(parts)] if parts > 1 or script != 'finish.py' and not args else [])], cwd=work, env=env) for i in range(parts)]
        if any([j.wait() for j in jobs]): sys.exit(f'stopped: {script}')

    for snack in (True, False): run('allw.py', parts=CORES, snack=snack)
    shutil.copytree(os.path.join(work, 'out'), os.path.join(work, 'out16'))
    for snack in (True, False): run('d32.py', parts=CORES, snack=snack)
    run('duck32.py', 'coat', parts=CORES); run('finish.py'); run('kiss_black.py', 'main')
    shutil.copytree(os.path.join(work, 'black', 'strips'), os.path.join(APP, 'Sprites', 'strips_silver'), dirs_exist_ok=True)
    shutil.copy(os.path.join(work, 'kissout', 'dog_black.png'), os.path.join(APP, 'Sprites', 'kiss', 'dog_silver.png')); print('done')


if __name__ == '__main__':
    with tempfile.TemporaryDirectory() as t: main(t)

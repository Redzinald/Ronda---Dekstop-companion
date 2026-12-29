"""The buy sound (buy_1, buy_2): two bones put down on the shop's counter, then his collar tag jingles.

    python ClaudeDrawItems/sfx_buy.py

Real recordings from Freesound under CC0 (public domain: free in a game that's sold, no credit needed), only cut, levelled and laid on top of each other.
It fetches them the first time (needs curl and ffmpeg), writes the WAVs to src/App/Assets/Sounds/ and sets `buy` in sounds.json."""
import json, os, subprocess, tempfile
import numpy as np
from scipy.io import wavfile
from sfx2 import SR, hp
from sfx4 import finish, loudest, unit

SOUNDS = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'src', 'App', 'Assets', 'Sounds')
REC = os.path.join(tempfile.gettempdir(), 'ronda_buy_recordings')
SOURCES = {  # number: (who, title, preview file)
    817568: ('SilverDubloons', 'scrabblePieceOnWood', '817/817568_15868577'),
    611827: ('AKFeniks', 'Dog Collar Jingling', '611/611827_7493314')}
LOUD = -25  # like collect_bone


def recording(i):
    p = os.path.join(REC, f'{i}.wav')
    if not os.path.exists(p):
        os.makedirs(REC, exist_ok=True)
        subprocess.run(['curl', '-sfL', '-o', p[:-3] + 'ogg', f'https://cdn.freesound.org/previews/{SOURCES[i][2]}-hq.ogg'], check=True)
        subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', p[:-3] + 'ogg', '-ac', '1', '-ar', str(SR), p], check=True)
    return wavfile.read(p)[1] / 32768


def cut(i, a, b, up, down, low):
    """seconds a to b, eased in and out, without what's below `low` Hz"""
    x = hp(recording(i), low)[int(a * SR):int(b * SR)].copy()
    n, m = int(up * SR), int(down * SR)
    x[:n] *= np.linspace(0, 1, n)
    x[-m:] *= np.linspace(1, 0, m) ** 1.5
    return x


def bone(speed):
    x = cut(817568, .015, .30, .001, .05, 120)
    return np.interp(np.arange(0, len(x) - 1, speed), np.arange(len(x)), x)


def tag(a, b):
    return cut(611827, a, b, .002, .22, 900)


def lay(*parts):
    """(when, sound, how loud) on top of each other"""
    o = np.zeros(max(int(t * SR) + len(x) for t, x, _ in parts))
    for t, x, v in parts:
        s = int(t * SR)
        o[s:s + len(x)] += unit(x) * v
    return o


def main():
    versions = [lay((0, bone(.94), .8), (.11, bone(1.06), .6), (.21, tag(7.735, 8.4), .75)),
                lay((0, bone(1.03), .8), (.12, bone(.9), .65), (.22, tag(10.01, 10.7), .75))]
    path = os.path.join(SOUNDS, 'sounds.json')
    doc = json.load(open(path, encoding='utf-8'))
    doc['files']['buy'] = [f'buy_{i}.wav' for i in range(1, len(versions) + 1)]
    doc['labels']['buy'] = {'label': 'Buy', 'usedFor': 'you buy something with bones'}
    for file, x in zip(doc['files']['buy'], versions):
        x = finish(x, LOUD)
        wavfile.write(os.path.join(SOUNDS, file), SR, (x * 32767).astype(np.int16))
        print(file, f'{len(x) / SR:.2f} s, {loudest(x):.1f} dB')
    open(path, 'w', encoding='utf-8', newline='\n').write(json.dumps(doc, indent=2) + '\n')


if __name__ == '__main__':
    main()

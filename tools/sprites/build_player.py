"""Fill player_template.html with every clip strip (idle, walk, drag and drop) -> ronda_idle_player.html"""
import base64, io, json, sys
sys.path.insert(0, '/home/claude/v3'); sys.path.insert(0, '/home/claude/v2')
import numpy as np
from PIL import Image
import anim, walk, fall, grab


def data_url(frames):
    buf = io.BytesIO()
    Image.fromarray(np.concatenate(frames, axis=1), 'RGBA').save(buf, 'PNG', optimize=True)
    return 'data:image/png;base64,' + base64.b64encode(buf.getvalue()).decode()


clips = {n: anim.render(n) for n in anim.SEQ}
clips.update({n: walk.render(n) for n in walk.SEQ})
clips.update({n: fall.render(n) for n in fall.SEQ})
clips.update({n: grab.render(n) for n in grab.SEQ})

LOOPS = {'idle_loop', 'idle_blink', 'walk_loop', 'fall_loop', 'dragged_loop', 'dragged_blink'}
spec = {}
for n, fr in clips.items():
    spec[n] = {'frames': len(fr), 'loop': n in LOOPS, 'move': walk.MOVE.get(n, [0] * len(fr))}
    if n in ('fall_start', 'fall_loop') or n in grab.SEQ:
        spec[n]['low'] = [fall.lowest_row(f) for f in fr]      # lowest opaque row: floor contact / clamp
    if n in grab.SEQ:
        spec[n]['anchor'] = [list(a) for a in grab.anchors(n)]  # scruff pixel kept under the pointer
html = open('/home/claude/v3/player_template.html').read()
html = html.replace('__SPRITES__', json.dumps({n: data_url(f) for n, f in clips.items()}))
html = html.replace('__SPEC__', json.dumps(spec))
open('/home/claude/v3/ronda_idle_player.html', 'w').write(html)
print('clips', {n: s['frames'] for n, s in spec.items()})
print('low', {n: s['low'] for n, s in spec.items() if 'low' in s}, 'bytes', len(html))

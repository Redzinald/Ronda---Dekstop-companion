"""A tiny copy of the app's drag-and-drop logic, used to render preview GIFs exactly the way the app should behave.

modes: ground (idle_loop) -> drag (pick_up | regrab -> dragged_loop) -> fall (fall_start -> fall_loop) -> land -> ground
- grab from ground/land plays pick_up, grab while falling plays regrab; both continue into dragged_loop
- while held, the frame's anchor (scruff) follows the cursor plus a grab offset that fades out (tau 0.3 s),
  and the window never goes below the floor (frame's lowest row stays above it)
- release: fall_start, then fall_loop under gravity; lowest row reaches the floor -> snap row 92 onto it, play land
- land ends on the idle rest frame -> idle_loop
"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
import sys, math
sys.path.insert(0, HERE)
import numpy as np
from PIL import Image, ImageDraw
import anim, fall, grab, walk
import sfx_map

FS, GROUND = 96, 92
CLIPS = {n: anim.render(n) for n in anim.SEQ}
CLIPS.update({n: walk.render(n) for n in walk.SEQ})
MOVE = walk.MOVE
FPS = {n: walk.FPS for n in walk.SEQ}           # walk clips play at 16 fps, the rest at 8
CLIPS.update({n: fall.render(n) for n in fall.SEQ})
CLIPS.update({n: grab.render(n) for n in grab.SEQ})
LOW = {n: [fall.lowest_row(f) for f in fr] for n, fr in CLIPS.items()}
ANCHOR = {n: grab.anchors(n) for n in grab.SEQ}
for n in ('fall_start', 'fall_loop'):
    ANCHOR[n] = grab.fall_anchors(n)
NEXT = {'pick_up': 'dragged_loop', 'regrab': 'dragged_loop', 'dragged_loop': 'dragged_loop', 'dragged_blink': 'dragged_loop',
        'fall_start': 'fall_loop', 'fall_loop': 'fall_loop', 'land': 'idle_loop', 'idle_loop': 'idle_loop', 'idle_blink': 'idle_loop',
        'ear_flick': 'idle_loop', 'glance': 'idle_loop', 'head_tilt': 'idle_loop', 'sniff': 'idle_loop', 'yawn': 'idle_loop',
        'start_walk': 'walk_loop', 'walk_loop': 'walk_loop', 'stop_walk': 'idle_loop'}


class Sim:
    def __init__(self, W, H, floor, S=2, x0=None, g=2200.0, bg=(196, 208, 222), taskbar=True):
        self.W, self.H, self.floor, self.S, self.g, self.bg, self.taskbar = W, H, floor, S, g, bg, taskbar
        self.mode, self.clip, self.f, self.acc = 'ground', 'idle_loop', 0, 0.0
        self.wx = (W - FS * S) / 2 if x0 is None else x0
        self.wy = floor - (GROUND + 1) * S
        self.vy, self.off = 0.0, (0.0, 0.0)
        self.cursor, self.down, self.loops = None, False, 0
        self.blink_next = 2
        self.t, self.events, self.walk_left = 0.0, [], 0

    # ---- input
    def anchor_screen(self):
        a = ANCHOR.get(self.clip, [None] * 99)[self.f]
        if a is None:                       # idle / land frames: the standing scruff
            a = grab.SCRUFF_STAND
        return (self.wx + (a[0] + 0.5) * self.S, self.wy + (a[1] + 0.5) * self.S)

    def _sound(self):
        for fr, snd, p in sfx_map.CLIP_EVENTS.get(self.clip, []):
            if fr == self.f and (p >= 1.0 or (hash((self.clip, round(self.t, 2))) % 100) / 100 < p):
                self.events.append((self.t, snd))

    def fidget(self, name):
        self.clip, self.f, self.acc = name, 0, 0.0
        self._sound()

    def walk(self, loops):
        self.clip, self.f, self.acc, self.walk_left = 'start_walk', 0, 0.0, loops
        self._sound()

    def press(self, cx, cy):
        """grab: the window stays put at the press (no jump); the offset between the new frame's scruff and the
        cursor then fades out, so the dog slides into the hand"""
        self.cursor, self.down = (cx, cy), True
        self.clip = 'regrab' if self.mode == 'fall' else 'pick_up'
        self.mode, self.f, self.acc, self.vy = 'drag', 0, 0.0, 0.0
        a = ANCHOR[self.clip][0]
        self.off = (self.wx + (a[0] + 0.5) * self.S - cx, self.wy + (a[1] + 0.5) * self.S - cy)
        self._sound()

    def move(self, cx, cy):
        self.cursor = (cx, cy)

    def release(self):
        self.down = False
        if self.mode == 'drag':
            self.mode, self.clip, self.f, self.acc, self.vy = 'fall', 'fall_start', 0, 0.0, 0.0
            self._sound()

    # ---- time
    def _advance(self):
        if self.mode in ('ground', 'land'):
            self.wx -= MOVE.get(self.clip, [0] * 99)[self.f] * self.S          # walking: 2 px a frame, facing left
        self.f += 1
        if self.f >= len(CLIPS[self.clip]):
            c = self.clip
            nxt = NEXT[c]
            if c == 'walk_loop':
                self.walk_left -= 1
                nxt = 'walk_loop' if self.walk_left > 0 else 'stop_walk'
            if c == 'land':
                self.mode = 'ground'
            if nxt == 'dragged_loop':
                self.loops += 1
                if self.loops >= self.blink_next:
                    nxt, self.loops, self.blink_next = 'dragged_blink', 0, 3
            if nxt == 'idle_loop' and c == 'idle_loop':
                self.loops += 1
                if self.loops >= 2:
                    nxt, self.loops = 'idle_blink', 0
            self.clip, self.f = nxt, 0
        self._sound()

    def step(self, dt):
        if self.mode == 'drag':
            k = math.exp(-dt / 0.3)
            self.off = (self.off[0] * k, self.off[1] * k)
        if self.mode == 'fall':
            self.vy += self.g * dt
            self.wy += self.vy * dt
            if self.wy + (LOW[self.clip][self.f] + 1) * self.S >= self.floor:
                self.wy = self.floor - (GROUND + 1) * self.S
                self.mode, self.clip, self.f, self.acc, self.vy = 'land', 'land', 0, 0.0, 0.0
                self._sound()
        self.t += dt
        self.acc += dt
        while self.acc >= 1 / FPS.get(self.clip, 8):
            self.acc -= 1 / FPS.get(self.clip, 8)
            self._advance()
        if self.mode == 'drag':
            a = ANCHOR[self.clip][self.f]
            cx, cy = self.cursor
            self.wx = cx + self.off[0] - (a[0] + 0.5) * self.S
            self.wy = cy + self.off[1] - (a[1] + 0.5) * self.S
            self.wy = min(self.wy, self.floor - (LOW[self.clip][self.f] + 1) * self.S)   # paws stay above the floor

    # ---- drawing
    def render(self, show_cursor=True):
        im = Image.new('RGBA', (self.W, self.H), self.bg + (255,))
        d = ImageDraw.Draw(im)
        if self.taskbar:
            d.rectangle([0, self.floor, self.W, self.H], fill=(46, 52, 64))
            d.line([(0, self.floor), (self.W, self.floor)], fill=(90, 100, 118))
        spr = Image.fromarray(CLIPS[self.clip][self.f], 'RGBA').resize((FS * self.S, FS * self.S), Image.NEAREST)
        im.alpha_composite(spr, (int(round(self.wx)), int(round(self.wy))))
        if show_cursor and self.cursor:
            x, y = self.cursor
            hand(d, x, y, self.down)
        return im.convert('RGB')


def hand(d, x, y, down):
    """small arrow cursor; yellow while the button is held"""
    x, y = int(x), int(y)
    pts = [(x, y), (x, y + 17), (x + 4, y + 13), (x + 7, y + 20), (x + 10, y + 19), (x + 7, y + 12), (x + 12, y + 12)]
    d.polygon(pts, fill=(255, 226, 120) if down else (255, 255, 255), outline=(0, 0, 0))


def save_gif(frames, path, dur=40, end_hold=600):
    durs = [dur] * len(frames)
    durs[-1] = end_hold
    frames[0].save(path, save_all=True, append_images=frames[1:], duration=durs, loop=0, optimize=True, disposal=1)


def run(script, W=360, H=560, S=2, floor=None, dt=0.04, x0=None, cursor_start=None, show_cursor=True):
    """script: list of (time_s, action, args). actions: 'press' (x,y | 'scruff'), 'move' (x,y | ('rel',dx,dy)), 'release'.
    Cursor glides linearly between successive 'move' targets."""
    floor = floor or H - 34
    sim = Sim(W, H, floor, S, x0=x0)
    sim.cursor = cursor_start
    frames, t, i = [], 0.0, 0
    end = script[-1][0]
    glide = None
    while t <= end + 1e-9:
        while i < len(script) and script[i][0] <= t + 1e-9:
            when, act, arg = script[i]
            if act == 'press':
                if arg == 'scruff':
                    arg = sim.anchor_screen()
                sim.press(*arg)
            elif act == 'release':
                sim.release()
            elif act in ('end', 'release_none'):
                pass
            elif act == 'fidget':
                sim.fidget(arg)
            elif act == 'walk':
                sim.walk(arg)
            elif act == 'move':
                tgt, dur = arg
                if tgt == 'scruff':
                    tgt = sim.anchor_screen()
                glide = (t, dur, sim.cursor if sim.cursor else tgt, tgt)
            i += 1
        if glide:
            t0, dur, a, b = glide
            u = 1.0 if dur <= 0 else min(1.0, (t - t0) / dur)
            u = u * u * (3 - 2 * u)
            sim.move(a[0] + (b[0] - a[0]) * u, a[1] + (b[1] - a[1]) * u)
            if u >= 1.0:
                glide = None
        sim.step(dt)
        frames.append(sim.render(show_cursor))
        t += dt
    return frames, sim

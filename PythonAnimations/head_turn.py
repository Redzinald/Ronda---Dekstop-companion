"""In-between heads for Ronda turning to the camera: the front head (front_head2) turned by a yaw angle.
The face is treated as a curved surface (cheeks fall away, the muzzle sticks out), its region map is rotated
and re-projected with a depth buffer, then re-filled with the same speckle textures and re-outlined, so the
turned head is drawn exactly like the front head rather than smeared. theta > 0 turns the muzzle to the image left
(toward where he faces when standing)."""
import sys, math
import os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
from rig import C
from parts import SRC
import front_head2 as FH

PAD = 4
W, H = FH.FW + 2 * PAD, FH.FH
CX = 13.0                       # face centre column in front_head2


EYE_COLS = ((7, 8, 9, 10), (16, 17, 18, 19))


def code_grid(mouth='closed', eyes='open'):
    g = [['.'] * FH.FW for _ in range(FH.FH)]
    for y, row in FH.ROWS.items():
        for x, ch in enumerate(row):
            g[y][x] = ch
    if eyes in ('closed', 'half'):
        for cols in EYE_COLS:
            for x in cols:
                if g[13][x] == 'a':
                    g[13][x] = '#'                       # upper lid comes down
                g[14][x] = 'a'                           # lid line
                if eyes == 'closed' and g[15][x] in 'ic':
                    g[15][x] = '%'
    if mouth == 'tongue':
        for y, (x0, s) in FH.TONGUE.items():
            for i, ch in enumerate(s):
                g[y][x0 + i] = ch
    return g


def muzzle(x, y):
    """how far the muzzle stands out of the face toward the viewer (front view), px"""
    return 7.0 * math.exp(-(((x - CX) / 3.4) ** 2) - (((y - 21.0) / 4.6) ** 2))


def build(theta=25.0, mouth='closed', eyes='open', width=1.0):
    """theta: yaw in degrees, 0 = front view; > 0 turns the muzzle to the image left. The head is a ball per
    row (its width read off the front view); features slide around it, the hidden side of the head (the dog's
    left cheek and mask, on the image right) rolls into view, and the muzzle swings out to the left."""
    g = code_grid(mouth, eyes)
    t = math.radians(theta)
    zbuf = np.full((H, W), -1e9)
    out = [['.'] * W for _ in range(H)]
    N = 4
    for y in range(FH.FH):
        xs = [x for x in range(FH.FW) if g[y][x] != '.']
        if not xs:
            continue
        L, Rr = min(xs), max(xs)
        c, R = (L + Rr + 1) / 2.0, (Rr - L + 1) / 2.0
        K = width                                          # face width scale (the skull's depth stays)

        def put(px, dz, ch, fy):
            ix, iy = int(math.floor(px + PAD)), int(math.floor(fy))
            if 0 <= ix < W and 0 <= iy < H and dz > zbuf[iy, ix]:
                zbuf[iy, ix] = dz
                out[iy][ix] = ch
        for x in xs:
            ch = g[y][x]
            if ch == '@':
                ch = '#' if y < 16 else '%'
            for sy in range(N):
                for sx in range(N):
                    fx, fy = x + (sx + 0.5) / N, y + (sy + 0.5) / N
                    sn = max(-1.0, min(1.0, (fx - c) / R))
                    ph = math.asin(sn)
                    b = muzzle(fx - 0.5, fy - 0.5)
                    px = c + K * R * math.sin(ph - t) - b * math.sin(t)
                    dz = R * math.cos(ph - t) + b * math.cos(t)
                    if ch not in '#+%=-p':
                        dz += 0.8                     # eyes, nose, lids win over the fur around them
                    if math.cos(ph - t) > -0.05 or b > 1.5:
                        put(px, dz, ch, fy)
        # the side of the head behind the right edge rolls into view
        inner = [g[y][x] for x in range(Rr, L - 1, -1) if g[y][x] not in '@.']
        edge_code = inner[0] if inner else '#'
        if edge_code not in '#%+=-p':
            edge_code = '#' if y < 16 else '%'
        for k in range(40):
            ph = math.radians(90 + k * (theta + 4) / 39.0)
            for sy in range(N):
                fy = y + (sy + 0.5) / N
                put(c + K * R * math.sin(ph - t), R * math.cos(ph - t), edge_code, fy)
    # close 1-px holes inside the face
    for y in range(H):
        for x in range(1, W - 1):
            if out[y][x] == '.' and out[y][x - 1] != '.' and out[y][x + 1] != '.':
                out[y][x] = out[y][x - 1]
    face = np.array([[c != '.' for c in row] for row in out])
    img = np.zeros((H, W, 4), np.uint8)
    for y in range(H):
        for x in range(W):
            ch = out[y][x]
            if ch == '.':
                continue
            edge = any(not (0 <= y + dy < H and 0 <= x + dx < W and face[y + dy, x + dx])
                       for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            if edge:
                img[y, x] = C['a']
            elif ch in '#+%=-':
                img[y, x] = FH._tex(ch, x - PAD, y)
            else:
                img[y, x] = C[ch]
    # ears ride on the skull: slide each by how far the skull top under it turns
    ear = SRC[17:27, 18:29].copy()
    ys, xs_ = np.mgrid[0:ear.shape[0], 0:ear.shape[1]]
    ear[~((ear[..., 3] > 0) & ((ys <= 4) | (xs_ >= 3 + (ys - 4))))] = 0
    for ox, e in [(14, ear), (2, ear[:, ::-1])]:
        h, w = e.shape[:2]
        xm, zm = ox + w / 2.0 - CX - 0.5, -2.0          # ear base: on the skull top, a little behind the face
        shift = int(round(width * (xm * math.cos(t) - zm * math.sin(t)) - xm))
        for y in range(h):
            for x in range(w):
                X = ox + x + shift + PAD
                if e[y, x, 3] and 0 <= X < W and (img[y, X, 3] == 0 or y < 10):
                    img[y, X] = e[y, x]
    return img


ANCHOR = (FH.ANCHOR[0] + PAD, FH.ANCHOR[1])      # chin centre in the front view

if __name__ == '__main__':
    from PIL import Image
    S = 12
    ims = [build(a) for a in (0, 12, 20, 28, 36)]
    out = Image.new('RGBA', ((W * S + 20) * len(ims), H * S), (162, 204, 130, 255))
    for i, a in enumerate(ims):
        out.alpha_composite(Image.fromarray(a).resize((W * S, H * S), Image.NEAREST), (i * (W * S + 20), 0))
    out.save('/tmp/head_turn.png')

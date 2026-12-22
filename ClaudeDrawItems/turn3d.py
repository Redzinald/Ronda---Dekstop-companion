"""Ronda turning on the spot, seen from the side camera: the side-view body is 'inflated' into a 3-D volume
(every point of the standing silhouette gets a thickness that rounds off toward its outline), legs, paws and
tail are tubes in 3-D, and the whole lot is rotated about a vertical axis and drawn back into 96x96 pixels with
the same speckle textures, outlines and rim light as the hand-built sprites. The head is not modelled: the
existing head art (side, turned, face-on) is placed on the rotated neck, and a back-of-head is drawn for when
he faces away.

yaw 0 = facing left (the sprites), 90 = facing you, 180 = facing right, 270 = facing away.
curl > 0 bends him into a C with the head leading (a dog spinning after his tail)."""
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
from PIL import Image, ImageDraw
from dog import Layer, compose, spline, tex_px, W, H
import poses3 as P
import anim as A

CX = 51.0                 # turn axis (mid-body column)
SS = 2                    # sub-pixel sampling
LAB = ['', 'coat', 'saddle', 'coat_dk', 'saddle_dk', 'chest', 'tan', 'tail_dk']
L_COAT, L_SAD, L_BELLY, L_NAPE, L_CHEST, L_TAN, L_TDK = range(1, 8)
DARK = {'coat': 'coat_dk', 'saddle': 'saddle_dk', 'tan': 'tan_dk', 'chest': 'tan_dk', 'coat_dk': 'coat_dk',
        'saddle_dk': 'saddle_dk', 'tail_dk': 'saddle_dk'}


def _edge_distance(mask):
    """Euclidean distance from each inside pixel to the nearest outside pixel (numpy only). The nearest outside
    pixel always touches the shape, so only those are searched."""
    pad = np.pad(mask, 1)
    near = np.zeros_like(mask)
    for dy in (-1, 0, 1):
        for dx in (-1, 0, 1):
            near |= pad[1 + dy:1 + dy + mask.shape[0], 1 + dx:1 + dx + mask.shape[1]]
    oy, ox = np.nonzero(~mask & near)
    iy, ix = np.nonzero(mask)
    out = np.zeros(mask.shape)
    for k in range(0, len(iy), 2048):
        d2 = (iy[k:k + 2048, None] - oy[None]) ** 2 + (ix[k:k + 2048, None] - ox[None]) ** 2
        out[iy[k:k + 2048], ix[k:k + 2048]] = np.sqrt(d2.min(1))
    return out


def _rast(poly, ss=SS):
    m = Image.new('L', (W * ss, H * ss), 0)
    ImageDraw.Draw(m).polygon([((x - .5) * ss, (y - .5) * ss) for x, y in poly], fill=1)
    return np.asarray(m).astype(bool)


def _sil(neck=(0.0, 0.0)):
    out = []
    for x, y in P.STAND_SIL:
        if x < 41 and y < 52:
            k = 1.0 if y < 46 else 0.8
            x, y = x + neck[0] * k, y + neck[1] * k
        out.append((x, y))
    return out


SAD = [(47, 47.3), (58, 47.4), (66, 48.6), (72, 51.5), (76, 56), (76.5, 60), (72, 58.5), (64, 53.5), (56, 51.6), (50, 50.6)]
BELLY = [(40, 69.6), (50, 65.6), (57, 64.4), (60, 65.6), (52, 67.6), (44, 69.4)]
NAPE = [(33.5, 42.5), (36.5, 40.5), (39.5, 44.5), (41, 48.5), (38.5, 49.5), (35, 47.5)]
CHEST = [(26, 54), (28.4, 50.5), (29.4, 56), (29, 64), (27.6, 67), (25.8, 62), (25.4, 57)]


def body_points(neck=(0.0, 0.0)):
    """sample points (x, y, z, label) filling the body volume"""
    m = _rast(spline(_sil(neck)))
    lab = np.where(m, L_COAT, 0)
    for poly, l in ((SAD, L_SAD), (BELLY, L_BELLY), (NAPE, L_NAPE)):
        lab[_rast(spline(poly)) & m] = l
    dist = _edge_distance(m) / SS
    jj, ii = np.nonzero(m)
    x, y = (ii + 0.5) / SS, (jj + 0.5) / SS
    hw = np.interp(x, [25, 28, 33, 40, 48, 56, 62, 68, 73, 77.5], [7.0, 9.2, 10.6, 10.8, 9.8, 8.6, 8.9, 9.6, 9.2, 7.2])
    neckw = np.interp(y, [36, 42, 48, 54], [5.0, 5.8, 7.4, 10.0])
    t = np.clip((x - 33) / 9.0, 0, 1)
    hw = np.where((y < 54) & (x < 44), neckw + (hw - neckw) * t, hw)
    R = 5.5
    d = np.minimum(dist[jj, ii], R) / R
    D = hw * np.sqrt(np.clip(1 - (1 - d) ** 2, 0, 1))
    # forechest: the front few px of the chest are the tan/white chest patch on both sides
    front = np.full(H * SS, 1e9)
    for j, i in zip(jj, ii):
        front[j] = min(front[j], i)
    chest = (y > 50) & (y < 68) & ((ii - front[jj]) / SS < 4.5)
    L = lab[jj, ii]
    L = np.where(chest, L_CHEST, L)
    pts = []
    for zf in np.linspace(-1, 1, 21):
        pts.append(np.stack([x, y, zf * D, L, np.zeros_like(x)], 1))
    return np.concatenate(pts)


def tube(path, radii, label, part, z0=0.0, labels=None):
    """points filling a tube along path [(x, y, z)], radius per path point"""
    out = []
    for k in range(len(path) - 1):
        (x0, y0, za), (x1, y1, zb) = path[k], path[k + 1]
        r0, r1 = radii[k], radii[k + 1]
        n = max(2, int(math.hypot(x1 - x0, y1 - y0, zb - za) * SS * 1.5))
        for s in np.linspace(0, 1, n, endpoint=False):
            cx, cy, cz = x0 + (x1 - x0) * s, y0 + (y1 - y0) * s, za + (zb - za) * s
            r = r0 + (r1 - r0) * s
            g = np.arange(-r, r + 1e-6, 0.5)
            X, Y, Z = np.meshgrid(g, g, g, indexing='ij')
            k_in = X ** 2 + Y ** 2 + Z ** 2 <= r * r
            lab = label if labels is None else labels[k]
            n_ = k_in.sum()
            out.append(np.stack([cx + X[k_in], cy + Y[k_in], z0 + cz + Z[k_in], np.full(n_, lab), np.full(n_, part)], 1))
    return np.concatenate(out)


def blob(c, r, label, part):
    gx = np.arange(-r[0], r[0] + 1e-6, 0.5); gy = np.arange(-r[1], r[1] + 1e-6, 0.5); gz = np.arange(-r[2], r[2] + 1e-6, 0.5)
    X, Y, Z = np.meshgrid(gx, gy, gz, indexing='ij')
    k = (X / r[0]) ** 2 + (Y / r[1]) ** 2 + (Z / r[2]) ** 2 <= 1
    n = k.sum()
    return np.stack([c[0] + X[k], c[1] + Y[k], c[2] + Z[k], np.full(n, label), np.full(n, part)], 1)


# legs in the idle stance: (joints top->bottom as (x, y)), z (near side +), radii
LEGS = {
    'nf': ([(38.5, 61), (38.5, 68), (38.5, 81), (39.4, 86.8)], 5.6, [4.2, 3.3, 2.7, 2.2]),
    'ff': ([(33.5, 60), (33, 67), (32, 80), (31.9, 85.8)], -5.6, [4.2, 3.3, 2.7, 2.2]),
    'nh': ([(70, 60), (64.5, 69.5), (71, 79), (73.5, 87)], 6.2, [5.6, 3.6, 2.4, 2.1]),
    'fh': ([(66, 59), (60.5, 68.5), (66, 78), (68.5, 86)], -6.2, [5.6, 3.6, 2.4, 2.1]),
}
PAW = {'nf': (39.5, 90.3), 'ff': (32.8, 90.3), 'nh': (73.0, 90.3), 'fh': (68.0, 90.3)}


def legs_points(lift=None):
    lift = lift or {}
    out = []
    for i, (leg, (joints, z, radii)) in enumerate(LEGS.items()):
        dy = lift.get(leg, 0.0)
        path = [(x, y + (dy if k >= 2 else dy * 0.5 * k), 0.0) for k, (x, y) in enumerate(joints)]
        labs = [L_COAT, L_TAN, L_TAN]
        out.append(tube(path, radii, None, 1 + i, z, labels=labs))
        px, py = PAW[leg]
        out.append(blob((px - 1.2, py + dy, z), (3.4, 2.0, 2.4), L_TAN, 1 + i))
    return np.concatenate(out)


def tail_points(lift=1.0, wag=0.0):
    """tail up and curving over: lift 0 = hanging, 1 = carried high; wag swings it sideways (z)"""
    base = np.array([73.0, 52.5])
    pts, n = [], 9
    a0 = math.radians(-25 + 60 * lift)          # first direction above the horizontal, pointing back
    bend = math.radians(55 * lift - 20)
    for k in range(n):
        s = k / (n - 1)
        a = a0 + bend * s
        if k == 0:
            p = base.copy()
        else:
            p = pts[-1][:2] + 2.4 * np.array([math.cos(a), -math.sin(a)])
        z = wag * 9.0 * s ** 1.3
        pts.append(np.array([p[0], p[1], z]))
    radii = [2.6, 2.6, 2.5, 2.4, 2.3, 2.2, 2.0, 1.8, 1.4]
    labs = [L_COAT] * 6 + [L_TDK] * 2
    return tube([tuple(p) for p in pts], radii, None, 6, 0.0, labels=labs)


def project(pts, yaw, curl=0.0, dy=0.0):
    x, y, z = pts[:, 0], pts[:, 1], pts[:, 2]
    a = np.radians(yaw + curl * np.clip((CX - x) / 26.0, -1.2, 1.2))
    u = CX + (x - CX) * np.cos(a) + z * np.sin(a)
    d = -(x - CX) * np.sin(a) + z * np.cos(a)
    return u, y + dy, d


def render_body(yaw, curl=0.0, dy=0.0, tail=(1.0, 0.0), lift=None, neck=(0.0, 0.0)):
    pts = np.concatenate([body_points(neck), legs_points(lift), tail_points(*tail)])
    u, v, d = project(pts, yaw, curl, dy)
    px, py = np.floor(np.round(u, 4)).astype(int), np.floor(np.round(v, 4)).astype(int)   # rounded first: same pixels on every machine
    ok = (px >= 0) & (px < W) & (py >= 0) & (py < H)
    px, py, d, lab, part = px[ok], py[ok], d[ok], pts[ok, 3].astype(int), pts[ok, 4].astype(int)
    order = np.lexsort((np.arange(len(d)), np.round(d, 4)))    # far first, near overwrite; ties in a fixed order
    zb = np.full((H, W), -1e9); LB = np.zeros((H, W), int); PT = np.full((H, W), -1)
    zb[py[order], px[order]] = d[order]
    LB[py[order], px[order]] = lab[order]
    PT[py[order], px[order]] = part[order]
    return zb, LB, PT


def to_layer(zb, LB, PT, far_dark=-3.0):
    m = LB > 0
    L = Layer(sep=True)
    ys, xs = np.nonzero(m)
    for y, x in zip(ys, xs):
        name = LAB[LB[y, x]]
        if name == 'tail_dk':
            name = 'saddle_dk'
        if zb[y, x] < far_dark and name in DARK:
            name = DARK[name]
        L.rgba[y, x] = tex_px(name, x, y, 3)
    L.mask = m.copy()
    # inner contours: where a nearer part overlaps a farther one, the farther pixel becomes outline
    edge = np.zeros_like(m)
    for dy_, dx_ in ((0, 1), (0, -1), (1, 0), (-1, 0)):
        nz = np.roll(np.roll(zb, dy_, 0), dx_, 1)
        npart = np.roll(np.roll(PT, dy_, 0), dx_, 1)
        jump = m & (nz - zb > 2.6) & ((npart != PT) | (nz - zb > 5))
        edge |= jump
    return L, edge


def frame(yaw, curl=0.0, dy=0.0, tail=(1.0, 0.0), lift=None, head=None, neck=(0.0, 0.0)):
    zb, LB, PT = render_body(yaw, curl, dy, tail, lift, neck)
    L, edge = to_layer(zb, LB, PT)
    layers = [L]
    if head is not None:
        hl, behind = head
        layers = [hl, L] if behind else [L, hl]
    img = compose(layers)
    img[edge & (img[..., 3] > 0)] = (*np.array([22, 24, 30]), 255)
    return img


if __name__ == '__main__':
    import tempfile
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
    from sheet import sheet
    fr = [A.idle_frame()] + [frame(y) for y in range(0, 360, 30)]
    sheet(fr, os.path.join(tempfile.gettempdir(), 'turn_body.png'), S=3, cols=7, labels=['idle'] + [str(y) for y in range(0, 360, 30)])


def spin_frame(yaw, curl=0.0, head_lead=0.0, dy=0.0, tail=(1.0, 0.0), lift=None, eyes='open', mouth='closed', ndy=0.0):
    import heads3d as HD
    a_head = yaw + curl * min(1.2, (CX - 30) / 26.0)
    hl, behind, kind = HD.head_layer(a_head + head_lead, yaw, curl, dy, eyes, mouth, ndy)
    return frame(yaw, curl, dy, tail, lift, head=(hl, behind)), kind

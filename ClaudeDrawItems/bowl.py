"""Ronda's food bowl at sprite scale, in the style of the menu's Feed icon (icon_feed.png).

The icon bowl is 60x41 art pixels, as big as Ronda himself, so this redraws it at dog scale (24 px wide, about
the length of his head) with the icon's palette and features: dark outline, cream body, white highlight on the
left, tan shade on the right third, a light rim, a brown paw print, and a heaped kibble mound with light chips,
a darker right side and a dark outline on top.

Two layers so his muzzle can go into the bowl: BACK (inside of the bowl, the food, the back half of the rim)
is drawn behind his head, FRONT (front wall and front half of the rim) in front of it.

Food comes in N+1 states (full ... empty). Each state removes one crumb (a 2x2 or smaller piece of kibble).
"""
import math
import numpy as np

W, H = 24, 17                                  # bowl image; the bottom row (outline) sits on the floor
CX = 11.5
RIM_C, RIM_A, RIM_B = 6.6, 11.5, 2.6           # outer rim ellipse (centre y, half width, half height)
IN_A, IN_B, IN_DY = 9.6, 1.75, 0.15            # inner opening (inside the lip)
HEAP = 4.3                                     # kibble heap above the back of the opening (px)
BOTTOM_Y, BOTTOM_HALF = 16, 6.5                # bottom outline row and its half width

PAL = {
    'out':  (0x1c, 0x13, 0x0f), 'body': (0xf3, 0xe6, 0xcc), 'shade': (0xd9, 0xc2, 0x9c), 'rim': (0xff, 0xf8, 0xe8),
    'hi':   (0xff, 0xff, 0xff), 'paw':  (0x8a, 0x5a, 0x34),
    'kib':  (0xa9, 0x69, 0x2f), 'kib_dk': (0x87, 0x50, 0x1f), 'kib_lt': (0xd3, 0x9a, 0x55), 'gap': (0x6b, 0x4a, 0x2a),
    'in_wall': (0xd9, 0xc2, 0x9c), 'in_shadow': (0xc2, 0xa6, 0x7c), 'in_floor': (0xe8, 0xd8, 0xb8),
}


def _ell(x, y, cy, a, b):
    return ((x - CX) / a) ** 2 + ((y - cy) / b) ** 2


def outer(x, y):
    return _ell(x, y, RIM_C, RIM_A + 0.5, RIM_B + 0.5) <= 1.0


def opening(x, y):
    return _ell(x, y, RIM_C + IN_DY, IN_A, IN_B + 0.35) <= 1.0


def wall(x, y):
    """the bowl body below the rim's centre line: tapers to the bottom with rounded corners"""
    if y < RIM_C or y > BOTTOM_Y:
        return False
    t = (y - RIM_C) / (BOTTOM_Y - RIM_C)
    half = RIM_A + 0.5 - (RIM_A + 0.5 - BOTTOM_HALF) * t ** 1.6
    return abs(x - CX) <= half


def heap_top(x):
    """top of the full kibble heap at column x (a soft dome over the opening)"""
    u = (x - CX) / IN_A
    if abs(u) >= 1:
        return 99
    back = RIM_C + IN_DY - (IN_B + 0.35) * math.sqrt(1 - u * u)
    return back - HEAP * (1 - u * u) ** 0.75


def full_food(x, y):
    """pixels that hold food when the bowl is full: the whole opening plus the heap above it"""
    return opening(x, y) or (heap_top(x) <= y + 0.5 and y <= RIM_C + IN_DY and abs(x - CX) < IN_A - 0.3)


# ------------------------------------------------------------------ the empty bowl
def _shell():
    """per-pixel role of the empty bowl: None, or (layer, colour)"""
    role = {}
    for y in range(H):
        for x in range(W):
            if opening(x, y):
                # inside: the back wall (upper part of the opening) and the floor (lower middle)
                fy = (y - (RIM_C + IN_DY)) / (IN_B + 0.35)
                fx = (x - CX) / IN_A
                if fy < -0.35 or abs(fx) > 0.72:
                    c = 'in_shadow' if fy < -0.6 or abs(fx) > 0.85 else 'in_wall'
                else:
                    c = 'in_floor'
                role[(x, y)] = ('back', c)
            elif outer(x, y):
                role[(x, y)] = ('back' if y < RIM_C else 'front', 'rim')
            elif wall(x, y):
                role[(x, y)] = ('front', 'body')
    # outline: any empty pixel touching the bowl (4-neighbours), except inside the opening
    shape = set(role)
    for y in range(H):
        for x in range(W):
            if (x, y) in shape:
                continue
            nb = [(x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)]
            if any(n in shape for n in nb):
                role[(x, y)] = ('back' if y < RIM_C else 'front', 'out')
    return role


def _decorate_front(role):
    """shade, highlight, rim lip and paw print on the front wall"""
    for (x, y), (layer, c) in list(role.items()):
        if layer != 'front' or c != 'body':
            continue
        right = x >= CX + 0.42 * (RIM_A + 0.5) - (y - RIM_C) * 0.18
        if right:
            role[(x, y)] = (layer, 'shade')
    for (x, y) in [(3, 9), (3, 10), (4, 10), (4, 11)]:               # white highlight, left
        if role.get((x, y), ('', ''))[1] == 'body':
            role[(x, y)] = ('front', 'hi')
    # paw print: three toes and a pad, centred on the wall
    paw = ['.x.xx.x.',
           '..xxxx..',
           '..xxxx..',
           '...xx...']
    for (x, y) in [(8 + dx, 11 + dy) for dy, r in enumerate(paw) for dx, ch in enumerate(r) if ch == 'x']:
        role[(x, y)] = ('front', 'paw')
    return role


SHELL = _decorate_front(_shell())


def _img():
    return np.zeros((H, W, 4), np.uint8)


def _put(img, x, y, name):
    img[y, x, :3] = PAL[name]
    img[y, x, 3] = 255


def front_img():
    img = _img()
    for (x, y), (layer, c) in SHELL.items():
        if layer == 'front':
            _put(img, x, y, c)
    return img


# ------------------------------------------------------------------ food and its crumbs
FOOD = sorted((x, y) for y in range(H) for x in range(W) if full_food(x, y))
LIGHT = {(6, 2), (7, 2), (13, 1), (14, 1), (10, 4), (11, 4), (17, 3), (16, 5), (4, 5), (5, 5), (12, 7), (8, 7)}


def back_img(food):
    """inside of the bowl + the food pixels in `food` + back half of the rim, icon-style shading"""
    img = _img()
    for (x, y), (layer, c) in SHELL.items():
        if layer == 'back':
            _put(img, x, y, c)
    food = set(food)
    if not food:
        return img
    xs = [x for x, _ in food]
    right = max(xs)
    for (x, y) in food:
        sky = [n for n in [(x, y - 1), (x - 1, y), (x + 1, y)]
               if not SHELL.get(n) and not opening(*n) and n not in food]
        if sky and y < RIM_C:                                          # the heap's edge against the sky
            c = 'out'
        elif x >= right - 2 and x > CX + 3:
            c = 'kib_dk'                                               # right side of the mound in shade
        elif (x, y) in LIGHT:
            c = 'kib_lt'
        else:
            c = 'kib'
        _put(img, x, y, c)
    # where the food meets the inside of the bowl: a dark gap line (the icon's shadow under the mound)
    for (x, y) in food:
        for n in [(x - 1, y), (x + 1, y), (x, y + 1)]:
            if n not in food and opening(*n) and SHELL.get(n, ('', ''))[1] in ('in_wall', 'in_shadow', 'in_floor'):
                if img[n[1], n[0], 3] and tuple(img[n[1], n[0], :3]) != PAL['gap']:
                    _put(img, n[0], n[1], 'gap')
    return img


def full_img():
    """the whole bowl, full (for previews and the drop-in)"""
    return compose(back_img(FOOD), front_img())


def compose(*layers):
    out = _img()
    for L in layers:
        m = L[..., 3] > 0
        out[m] = L[m]
    return out

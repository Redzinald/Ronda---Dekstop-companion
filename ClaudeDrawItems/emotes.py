"""Emote icons (20x20) drawn with the same outline/shading renderer."""
from pix_emote import Layer, ell, render, to_img

E = 20


def _r(*layers):
    return to_img(render(layers)).crop((0, 0, E, E))


_ZS = {
    'big': ["#######", "#######", "....##.", "...##..", "..##...", ".##....", "#######", "#######"],
    'mid': ["#####", "...##", "..##.", ".##..", "##...", "#####"],
    'small': ["###", ".##", "##.", "###"],
}


def zzz():
    L = Layer()
    for key, (ox, oy) in (('big', (1, 10)), ('mid', (10, 3.5)), ('small', (16, -0.5))):
        for y, row in enumerate(_ZS[key]):
            for x, ch in enumerate(row):
                if ch == '#':
                    L.px(ox + x + 0.5, oy + y + 1, 'PAPER')
    return _r(L)


def alert():
    L = Layer()
    L.poly([(8, 2), (12.2, 2), (11.2, 11), (9, 11)], 'RED')
    L.poly(ell(10.1, 15, 1.7, 1.7), 'RED')
    return _r(L)


def think():
    L = Layer()
    for c in [(10.5, 7, 7.5, 4.6), (6.5, 5.5, 4, 3.4), (14.5, 5, 4, 3.4), (11.5, 9, 6, 3.4)]:
        L.poly(ell(*c), 'PAPER')
    L.poly(ell(4.6, 15.4, 1.7, 1.5), 'PAPER')
    L.poly(ell(2.3, 18.0, 1.0, 1.0), 'PAPER')
    for x in (6.5, 10.5, 14.5):
        L.poly([(x - .5, 6.5), (x + 1.5, 6.5), (x + 1.5, 8.5), (x - .5, 8.5)], 'OUT')
    return _r(L)


def heart():
    L = Layer()
    L.poly(ell(6.5, 6.5, 3.8, 3.6), 'RED'); L.poly(ell(13, 6.5, 3.8, 3.6), 'RED')
    L.poly([(2.8, 7.6), (16.8, 7.6), (9.8, 15.5)], 'RED')
    L.px(5, 5, 'HL'); L.px(6, 5, 'HL'); L.px(5, 6, 'HL')
    return _r(L)


def sweat():
    L = Layer()
    L.poly([(10, 2), (13.4, 9), (6.6, 9)], 'BLUE'); L.poly(ell(10, 11, 3.6, 3.8), 'BLUE')
    L.px(8, 10, 'HL'); L.px(8, 11, 'HL')
    return _r(L)


def timer():
    L = Layer()
    L.poly([(8.5, 1.5), (12, 1.5), (12, 3.5), (8.5, 3.5)], 'RED')
    L.poly(ell(10.2, 11, 6.8, 6.8), 'PAPER')
    L.line([(10, 11), (10, 6.5)], 'OUT'); L.line([(10, 11), (13, 12)], 'RED')
    return _r(L)


def sigh():
    L = Layer()
    L.poly(ell(9, 11, 5.5, 3.6), 'PAPER'); L.poly(ell(13, 9, 3.6, 3.0), 'PAPER'); L.poly(ell(6, 9.6, 3, 2.6), 'PAPER')
    L.poly(ell(3.5, 15.5, 1.6, 1.3), 'PAPER')
    return _r(L)


EMOTES = dict(zzz=zzz, alert=alert, think=think, heart=heart, sweat=sweat, timer=timer, sigh=sigh)

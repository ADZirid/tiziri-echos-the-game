"""Tiziri - sprite sheet 32x48 générée pixel par pixel dans la palette maîtresse.

Index de palette (hex) : 0 nuit/contour, 1 indigo profond, 2 indigo tagelmust, 3 ciel,
6 écume, 7 terre brûlée, 8 terre cuite, 9 ocre, a sable, b garance sombre,
c rouge garance, d or, e pierre, f blanc djellaba.  -1 = transparent.
"""
import math
from PIL import Image
from palette import PAL, rgb

W, H = 32, 48
COL = {i: rgb(h) for i, _, h, _ in PAL}
T = -1


class Frame:
    def __init__(self):
        self.px = [[T] * W for _ in range(H)]
        self.fx = [[T] * W for _ in range(H)]      # effets (pas de contour)

    def set(self, x, y, c):
        if 0 <= x < W and 0 <= y < H:
            self.px[y][x] = c

    def get(self, x, y):
        if 0 <= x < W and 0 <= y < H:
            return self.px[y][x]
        return T

    def hline(self, x0, x1, y, c):
        for x in range(x0, x1 + 1):
            self.set(x, y, c)

    def rect(self, x0, y0, x1, y1, c):
        for y in range(y0, y1 + 1):
            self.hline(x0, x1, y, c)

    def fxset(self, x, y, c):
        if 0 <= x < W and 0 <= y < H:
            self.fx[y][x] = c

    def outline(self):
        src = [row[:] for row in self.px]
        for y in range(H):
            for x in range(W):
                if src[y][x] != T:
                    continue
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    xx, yy = x + dx, y + dy
                    if 0 <= xx < W and 0 <= yy < H and src[yy][xx] != T:
                        self.px[y][x] = 0
                        break

    def flatten(self):
        out = [row[:] for row in self.px]
        for y in range(H):
            for x in range(W):
                if self.fx[y][x] != T:
                    out[y][x] = self.fx[y][x]
        return out


def mirror(grid):
    return [row[::-1] for row in grid]


def line_pts(x0, y0, x1, y1):
    pts = []
    dx, dy = abs(x1 - x0), -abs(y1 - y0)
    sx, sy = (1 if x0 < x1 else -1), (1 if y0 < y1 else -1)
    err = dx + dy
    while True:
        pts.append((x0, y0))
        if x0 == x1 and y0 == y1:
            break
        e2 = 2 * err
        if e2 >= dy:
            err += dy
            x0 += sx
        if e2 <= dx:
            err += dx
            y0 += sy
    return pts


# ------------------------------------------------------------------ pièces communes

def braid(f, x, y0, y1, phase=0):
    """Tresse de 2 px : tissage 0/1, pièces d'argent (f) et perles d'ambre (d)."""
    for i, y in enumerate(range(y0, y1 + 1)):
        a, b = (1, 0) if (i + phase) % 2 == 0 else (0, 1)
        f.set(x, y, a)
        f.set(x + 1, y, b)
    n = y1 - y0
    for k, c in ((3, 'f'), (6, 'd'), (9, 'f'), (12, 'd'), (15, 'f')):
        if k < n - 1:
            f.set(x + (k // 3) % 2, y0 + k, int(c, 16))
    f.set(x, y1 + 1, 0xd)          # perle finale
    f.set(x + 1, y1 + 1, 0xd)
    f.set(x, y1 + 2, 1)
    f.set(x + 1, y1 + 2, 1)


def blade(f, hx, hy, tx, ty, smear=None):
    """Flissa : longue lame d'acier (3/f), arête sombre (e), garde et poignée."""
    pts = line_pts(hx, hy, tx, ty)
    for i, (x, y) in enumerate(pts):
        if i < 3:
            f.fxset(x, y, 8 if i else 0xd)          # poignée bois, pommeau laiton
            continue
        f.fxset(x, y, 0xf)
        # second pixel d'épaisseur, côté opposé à la lumière
        ddx, ddy = tx - hx, ty - hy
        if abs(ddx) > abs(ddy):
            f.fxset(x, y + 1, 3 if i < len(pts) - 2 else T)
        else:
            f.fxset(x + 1, y, 3 if i < len(pts) - 2 else T)
    if len(pts) > 3:
        gx, gy = pts[3]
        f.fxset(gx, gy, 0xd)                         # garde en laiton
    f.fxset(tx, ty, 0xf)
    if smear:
        cx, cy, r, a0, a1 = smear
        for rr, c in ((r, 0xf), (r - 1, 6), (r - 2, 3)):
            for x, y in arc(cx, cy, rr, a0, a1, n=90):
                if f.fx[y][x] == T if (0 <= x < W and 0 <= y < H) else False:
                    f.fxset(x, y, c)


def arc(cx, cy, r, a0, a1, n=14):
    pts = []
    for i in range(n + 1):
        a = math.radians(a0 + (a1 - a0) * i / n)
        p = (round(cx + r * math.cos(a)), round(cy + r * math.sin(a)))
        if p not in pts:
            pts.append(p)
    return pts


# ------------------------------------------------------------------ vue de face

def front(p):
    f = Frame()
    dy = p.get('dy', 0)
    eyes = p.get('eyes', 'open')
    armL, armR = p.get('armL', 0), p.get('armR', 0)

    # poignée de la flissa au-dessus de l'épaule gauche (visible derrière la tête)
    if p.get('sheathed', True):
        for x, y, c in ((25, 13, 0xd), (24, 14, 8), (24, 15, 8), (23, 16, 7)):
            f.set(x, y + dy, c)

    # babouches (cuir fauve, bout pointu)
    for fx0, lift in ((11, p.get('footL', 0)), (17, p.get('footR', 0))):
        y = 43 - lift
        f.hline(fx0 + 1, fx0 + 3, y, 9)
        f.hline(fx0, fx0 + 3, y + 1, 9)
        f.set(fx0, y + 1, 0xa)
        f.set(fx0 + 3, y + 1, 8)
        if lift == 0:
            f.hline(fx0 + 1, fx0 + 2, y + 2, 8)

    # tunique de lin
    top = 24 + dy
    for y in range(top, 43):
        t = y - top
        x0, x1 = (11, 20) if t == 0 else ((10, 21) if y < 38 else (9, 22))
        if p.get('hemSway'):
            if y >= 38:
                x0 += p['hemSway']
                x1 += p['hemSway']
        f.hline(x0, x1, y, 0xf)
        f.set(x1, y, 0xa)
        if y >= 34:
            f.set(x1 - 1, y, 0xa)
    for y in range(36, 39):              # plis
        f.set(13, y, 0xa)
        f.set(18, y, 0xa)
    hs = p.get('hemSway', 0)
    f.hline(9 + hs, 22 + hs, 39, 0xc)    # bande brodée du bas
    for x in range(9 + hs, 23 + hs):
        f.set(x, 40, 0x9 if x % 2 else 0xc)
    f.hline(9 + hs, 22 + hs, 41, 0xc)
    # plastron brodé : chaîne de losanges garance / orange
    f.hline(14, 17, top, 0xc)
    for k in range(2):
        y = top + 1 + k * 3
        f.set(15, y, 0xc); f.set(16, y, 0xc)
        f.hline(14, 17, y + 1, 0xc); f.set(15, y + 1, 9); f.set(16, y + 1, 9)
        f.set(15, y + 2, 0xc); f.set(16, y + 2, 0xc)
    # ceinture de cuir tressé + pendeloques d'argent
    for x in range(10, 22):
        f.set(x, top + 8, 8 if x % 2 else 7)
        f.set(x, top + 9, 7 if x % 2 else 8)
    for x in (11, 14, 17, 20):
        f.set(x, top + 10, 3)
        f.set(x, top + 11, 0xf)

    # bras (manches blanches, poignets brodés, mains)
    for ax, sh, ady in ((8, (0xf, 0xa), armL), (22, (0xf, 0xa), armR)):
        y0 = 25 + dy
        y1 = 31 + dy + ady
        for y in range(y0, y1 + 1):
            f.set(ax, y, sh[0]); f.set(ax + 1, y, sh[1])
        f.set(ax, y1, 0xc); f.set(ax + 1, y1, 0xc)
        f.set(ax, y1 + 1, 9); f.set(ax + 1, y1 + 1, 9)
        f.set(ax, y1 + 2, 9); f.set(ax + 1, y1 + 2, 8)
    if p.get('armsUp'):                  # bras levés (douleur)
        for ax in (8, 22):
            for y in range(25 + dy, 34 + dy):
                f.set(ax, y, T); f.set(ax + 1, y, T)
        for i in range(5):
            f.set(9 - i // 2, 26 + dy - i, 0xf); f.set(10 - i // 2, 26 + dy - i, 0xa)
            f.set(22 + i // 2, 26 + dy - i, 0xf); f.set(23 + i // 2, 26 + dy - i, 0xa)
        f.set(7, 21 + dy, 9); f.set(8, 21 + dy, 9)
        f.set(24, 21 + dy, 9); f.set(25, 21 + dy, 9)

    # tagelmust autour du cou + pan sur l'épaule
    for y in (21 + dy, 22 + dy):
        f.set(10, y, 2); f.set(11, y, 2); f.set(20, y, 1); f.set(21, y, 1)
    f.hline(11, 20, 23 + dy, 2); f.hline(16, 20, 23 + dy, 1)
    f.set(11, 23 + dy, 3); f.set(12, 23 + dy, 3)
    f.hline(12, 19, 24 + dy, 2); f.hline(16, 19, 24 + dy, 1)
    tdx = p.get('tail', 0)
    for y in range(24 + dy, 31 + dy):
        f.set(10 + tdx, y, 3); f.set(11 + tdx, y, 2); f.set(12 + tdx, y, 1)
    for x in (10, 12):
        f.set(x + tdx, 31 + dy, 2)

    # tête : turban indigo
    rows = {8: (12, 19), 9: (11, 20)}
    for y in range(8, 15):
        x0, x1 = rows.get(y, (10, 21))
        f.hline(x0, x1, y + dy, 2)
        f.set(x1, y + dy, 1)
    for x, y in ((12, 9), (13, 9), (14, 9), (11, 10), (12, 10), (11, 11)):
        f.set(x, y + dy, 3)
    f.hline(15, 20, 10 + dy, 1)          # plis d'enroulement
    f.hline(12, 21, 12 + dy, 1)
    f.hline(11, 13, 13 + dy, 3)
    f.hline(10, 21, 14 + dy, 2)
    f.hline(17, 21, 14 + dy, 1)
    # visage découvert
    face = {15: (11, 20), 16: (11, 20), 17: (11, 20), 18: (11, 20), 19: (11, 20),
            20: (12, 19), 21: (12, 19), 22: (13, 18)}
    for y, (x0, x1) in face.items():
        f.hline(x0, x1, y + dy, 9)
        f.set(x0, y + dy, 0xa)
        f.set(x1, y + dy, 8)
    for y in range(15, 21):              # pans du turban encadrant le visage
        f.set(10, y + dy, 2); f.set(21, y + dy, 1)
    # traits
    if eyes == 'open':
        f.hline(12, 13, 17 + dy, 0); f.hline(18, 19, 17 + dy, 0)
        f.set(13, 18 + dy, 0); f.set(18, 18 + dy, 0)
        f.set(12, 18 + dy, 0xf); f.set(19, 18 + dy, 0xf)
    else:                                # yeux fermés
        f.hline(12, 13, 18 + dy, 0); f.hline(18, 19, 18 + dy, 0)
    f.set(16, 19 + dy, 8)                # nez
    f.hline(15, 16, 20 + dy, 0xb)        # bouche
    f.set(15, 15 + dy, 2); f.set(16, 15 + dy, 2)      # tatouage du front
    f.set(15, 22 + dy, 2); f.set(16, 22 + dy, 2)      # tatouage du menton

    # tresses devant les épaules
    bph = p.get('braid', 0)
    braid(f, 8, 14 + dy, 22 + dy + bph, phase=bph)
    braid(f, 22, 14 + dy, 22 + dy - bph, phase=1 - bph)
    return f


# ------------------------------------------------------------------ vue de dos

def back(p):
    f = Frame()
    dy = p.get('dy', 0)
    armL, armR = p.get('armL', 0), p.get('armR', 0)

    for fx0, lift in ((11, p.get('footL', 0)), (17, p.get('footR', 0))):
        y = 44 - lift
        f.hline(fx0, fx0 + 3, y, 8)
        f.set(fx0, y, 9)
        f.hline(fx0 + 1, fx0 + 2, y - 1, 9)

    top = 24 + dy
    hs = p.get('hemSway', 0)
    for y in range(top, 43):
        t = y - top
        x0, x1 = (11, 20) if t == 0 else ((10, 21) if y < 38 else (9 + hs, 22 + hs))
        f.hline(x0, x1, y, 0xf)
        f.set(x1, y, 0xa)
        if y >= 34:
            f.set(x1 - 1, y, 0xa)
    for y in range(35, 39):
        f.set(15, y, 0xa)
    f.hline(9 + hs, 22 + hs, 39, 0xc)
    for x in range(9 + hs, 23 + hs):
        f.set(x, 40, 0x9 if x % 2 else 0xc)
    f.hline(9 + hs, 22 + hs, 41, 0xc)
    # empiècement brodé dans le dos (losanges)
    y = top + 2
    f.hline(10, 21, y, 0xc)
    for x in range(10, 22):
        if x % 3 == 1:
            f.set(x, y + 1, 9)
    f.hline(10, 21, y + 2, 0xc)
    for x in range(10, 22):
        f.set(x, top + 8, 8 if x % 2 else 7)
        f.set(x, top + 9, 7 if x % 2 else 8)

    for ax, ady in ((8, armL), (22, armR)):
        y0, y1 = 25 + dy, 31 + dy + ady
        for y in range(y0, y1 + 1):
            f.set(ax, y, 0xf); f.set(ax + 1, y, 0xa)
        f.set(ax, y1, 0xc); f.set(ax + 1, y1, 0xc)
        f.set(ax, y1 + 1, 9); f.set(ax + 1, y1 + 1, 8)
        f.set(ax, y1 + 2, 8); f.set(ax + 1, y1 + 2, 8)

    # fourreau en diagonale (hanche droite -> épaule gauche)
    pts = line_pts(21, 35 + dy, 11, 21 + dy)
    for x, y in pts:
        f.set(x, y, 8); f.set(x + 1, y, 7)
    f.set(21, 36 + dy, 0xd); f.set(22, 36 + dy, 0xd)
    if p.get('sheathed', True):
        for x, y, c in ((10, 20, 0xd), (9, 19, 8), (8, 18, 8), (7, 17, 0xd)):
            f.set(x, y + dy, c)

    # turban vu de dos
    rows = {8: (12, 19), 9: (11, 20)}
    for y in range(8, 23):
        x0, x1 = rows.get(y, (10, 21))
        if y >= 20:
            x0, x1 = 11, 20
        f.hline(x0, x1, y + dy, 2)
        f.set(x1, y + dy, 1)
    for x, y in ((12, 9), (13, 9), (14, 9), (11, 10), (12, 10), (11, 11)):
        f.set(x, y + dy, 3)
    for k, y in enumerate(range(11, 22, 3)):          # plis en spirale
        f.hline(11 + k, 18 + k % 2, y + dy, 1)
        f.set(11 + k, y - 1 + dy, 3)
    f.hline(11, 20, 23 + dy, 2); f.hline(16, 20, 23 + dy, 1)
    f.hline(12, 19, 24 + dy, 2)
    # pan du tagelmust qui retombe
    tdx = p.get('tail', 0)
    for y in range(24 + dy, 30 + dy):
        f.set(20 + tdx, y, 2); f.set(21 + tdx, y, 1)

    # tresses dans le dos
    bph = p.get('braid', 0)
    braid(f, 12, 20 + dy, 35 + dy + bph, phase=bph)
    braid(f, 18, 20 + dy, 35 + dy - bph, phase=1 - bph)
    return f


# ------------------------------------------------------------------ profil (vers la droite)

def side(p):
    f = Frame()
    dy = p.get('dy', 0)
    adx = p.get('armX', 0)

    # fourreau dans le dos
    pts = line_pts(12, 21 + dy, 9, 33 + dy)
    for x, y in pts:
        f.set(x, y, 8); f.set(x + 1, y, 7)
    f.set(9, 34 + dy, 0xd); f.set(10, 34 + dy, 0xd)
    if p.get('sheathed', True):
        for x, y, c in ((13, 20, 0xd), (13, 19, 8), (14, 18, 8), (14, 17, 0xd)):
            f.set(x, y + dy, c)

    # tresse dans le dos
    bph = p.get('braid', 0)
    braid(f, 10 - bph, 16 + dy, 31 + dy, phase=bph)

    # pied arrière (plus sombre)
    far, near = p.get('far', 0), p.get('near', 0)
    lf, ln = p.get('liftFar', 0), p.get('liftNear', 0)
    def foot(x0, lift, base, shade):
        y = 43 - lift
        f.hline(x0, x0 + 3, y, base)
        f.hline(x0, x0 + 4, y + 1, base)
        f.set(x0 + 5, y + 1, shade)
        f.set(x0, y + 1, shade)
    foot(14 + far, lf, 8, 7)

    # tunique de profil
    top = 24 + dy
    lo = min(14 + far, 14 + near) - 1
    hi = max(14 + far, 14 + near) + 5
    for y in range(top, 43):
        if y < 36:
            x0, x1 = 12, 19
        else:
            x0, x1 = min(11, lo), max(20, hi)
        f.hline(x0, x1, y, 0xf)
        f.set(x1, y, 0xa)
    f.hline(min(11, lo), max(20, hi), 39, 0xc)
    for x in range(min(11, lo), max(20, hi) + 1):
        f.set(x, 40, 0x9 if x % 2 else 0xc)
    f.hline(min(11, lo), max(20, hi), 41, 0xc)
    for k in range(2):                   # bande brodée le long de l'ouverture
        y = top + 1 + k * 3
        f.set(18, y, 0xc); f.hline(17, 18, y + 1, 0xc); f.set(17, y + 1, 9); f.set(18, y + 2, 0xc)
    for x in range(12, 20):
        f.set(x, top + 8, 8 if x % 2 else 7)
        f.set(x, top + 9, 7 if x % 2 else 8)
    f.set(18, top + 10, 3); f.set(18, top + 11, 0xf)

    foot(14 + near, ln, 9, 8)

    # bras
    if not p.get('noArm'):
        y0, y1 = 25 + dy, 32 + dy
        for y in range(y0, y1 + 1):
            o = adx if y > y0 + 3 else (adx // 2)
            f.set(13 + o, y, 0xa)
            f.set(14 + o, y, 0xf); f.set(15 + o, y, 0xf); f.set(16 + o, y, 0xa)
        f.hline(14 + adx, 16 + adx, y1, 0xc)
        f.set(15 + adx, y1 + 1, 9); f.set(16 + adx, y1 + 1, 9)
        f.set(15 + adx, y1 + 2, 9); f.set(16 + adx, y1 + 2, 8)

    # col
    f.hline(13, 19, 23 + dy, 2); f.hline(17, 19, 23 + dy, 1)
    f.hline(13, 18, 24 + dy, 2)
    f.set(13, 23 + dy, 3)
    tdx = p.get('tail', 0)
    for y in range(23 + dy, 29 + dy):    # pan flottant derrière la nuque
        f.set(12 - tdx, y, 2)

    # tête de profil
    rows = {8: (13, 18), 9: (12, 19)}
    for y in range(8, 15):
        x0, x1 = rows.get(y, (11, 20))
        f.hline(x0, x1, y + dy, 2)
        f.set(x1, y + dy, 1)
    for x, y in ((13, 9), (14, 9), (12, 10), (13, 10), (12, 11)):
        f.set(x, y + dy, 3)
    f.hline(15, 20, 10 + dy, 1)
    f.hline(12, 20, 12 + dy, 1)
    f.hline(12, 14, 13 + dy, 3)
    face = {15: (15, 20), 16: (15, 20), 17: (15, 20), 18: (15, 21), 19: (15, 20),
            20: (15, 20), 21: (15, 19), 22: (16, 18)}
    for y, (x0, x1) in face.items():
        f.hline(x0, x1, y + dy, 9)
        f.set(x0, y + dy, 8)
    f.set(20, 19 + dy, 8)
    for y in range(15, 23):              # arrière du crâne enveloppé
        f.hline(11, 14, y + dy, 2)
        f.set(14, y + dy, 1)
    f.set(12, 16 + dy, 3); f.set(12, 17 + dy, 3)
    if p.get('eyes', 'open') == 'open':
        f.hline(18, 19, 17 + dy, 0); f.set(19, 18 + dy, 0); f.set(18, 18 + dy, 0xf)
    else:
        f.hline(18, 19, 18 + dy, 0)
    f.set(20, 20 + dy, 0xb)
    f.set(19, 15 + dy, 2)                # tatouage du front
    f.set(18, 22 + dy, 2); f.set(19, 21 + dy, 2)      # tatouage du menton
    return f


def render(grid, scale=1, bg=None):
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0) if bg is None else bg)
    for y in range(H):
        for x in range(W):
            c = grid[y][x]
            if c != T:
                im.putpixel((x, y), COL[c] + (255,))
    if scale > 1:
        im = im.resize((W * scale, H * scale), Image.NEAREST)
    return im


if __name__ == "__main__":
    tests = []
    for fn in (front, back, side):
        f = fn({})
        f.outline()
        tests.append(f.flatten())
    sheet = Image.new("RGBA", (W * 3 * 8 + 40, H * 8 + 20), COL[0xa] + (255,))
    for i, g in enumerate(tests):
        sheet.alpha_composite(render(g, 8), (10 + i * (W * 8 + 10), 10))
    sheet.save("test_views.png")

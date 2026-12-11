#!/usr/bin/env python3
"""
Génère la vidéo placeholder de Tiziri : Échos du Tamazgha
----------------------------------------------------------------
Rendu pixel art HD-2D procédural (Pillow) encodé en MP4 (ffmpeg).
Scènes : 1) Ksar au coucher du soleil  2) Mer de sable  3) Combat de boss

Usage : python gen-video.py
Sortie : assets/videos/trailer.mp4  (+ copie gameplay.mp4)
"""
import math
import os
import random
import subprocess

import numpy as np
from PIL import Image, ImageDraw

# ---------------------------------------------------------------- CONFIG
W, H = 320, 180          # résolution interne "pixel art"
SCALE = 4                # agrandissement NEAREST -> 1280x720
FPS = 24
DURATION = 10.0          # secondes
N_FRAMES = int(FPS * DURATION)
OUT_W, OUT_H = W * SCALE, H * SCALE

HERE = os.path.dirname(os.path.abspath(__file__))
OUT_DIR = os.path.join(HERE, "assets", "videos")
os.makedirs(OUT_DIR, exist_ok=True)

# Palette du jeu
OCRE = (200, 155, 107)
INDIGO = (46, 74, 123)
OR = (212, 175, 55)
NOIR = (26, 26, 26)
BLANC = (245, 245, 220)
ROUGE = (200, 70, 76)

random.seed(42)

# ---------------------------------------------------------------- HELPERS
def vgrad(top, bottom, size=(W, H)):
    """Dégradé vertical."""
    w, h = size
    t = np.linspace(0.0, 1.0, h)[:, None]
    a = np.array(top, dtype=float)
    b = np.array(bottom, dtype=float)
    arr = a + (b - a) * t
    arr = np.repeat(arr[:, None, :], w, axis=1).astype(np.uint8)
    return Image.fromarray(arr, "RGB")


def radial_glow(img, cx, cy, radius, color, strength=1.0):
    """Lueur radiale ajoutée en mode 'add'."""
    yy, xx = np.mgrid[0:H, 0:W]
    d = np.sqrt((xx - cx) ** 2 + (yy - cy) ** 2)
    f = np.clip(1.0 - d / radius, 0, 1) ** 2 * strength
    base = np.asarray(img, dtype=float)
    glow = np.array(color, dtype=float)[None, None, :] * f[:, :, None]
    out = np.clip(base + glow, 0, 255).astype(np.uint8)
    return Image.fromarray(out, "RGB")


# ---------------------------------------------------- SPRITE DE TIZIRI
# Tiziri, jeune gardienne amazighe :
#   • longue tresse qui oscille derrière la nuque
#   • cape terracotta qui ondule à chaque pas
#   • tunique ocre brodée de losanges + ceinture indigo
#   • amulette dorée pulsante sur la poitrine
#   • bottes de cuir et khopesh pour le combat
PAL = {
    'o': (23, 20, 14),      # contour / cuir sombre
    'h': (36, 26, 20),      # cheveux
    'H': (58, 42, 30),      # reflet cheveux
    's': (227, 177, 131),   # peau
    'S': (192, 139, 94),    # peau (ombre)
    't': (200, 155, 107),   # tunique ocre
    'T': (154, 112, 72),    # tunique (ombre)
    'n': (46, 74, 123),     # ceinture indigo
    'g': (212, 175, 55),    # or
    'w': (201, 196, 176),   # acier
    'b': (90, 61, 36),      # cuir / bottes
    'c': (168, 90, 60),     # cape
    'C': (124, 63, 42),     # cape (plis)
}

# Corps — 16 x 14 (tête, torse, broderie, ourlet)
BODY = [
    '.....hhhhhh.....',
    '....hhhhhhhh....',
    '....hhsssssh....',
    '....hhsosssh....',
    '....hhsssssh....',
    '.....hsssh......',
    '...ntttttttn....',
    '...nttggtttn....',   # amulette
    '...ntttggtttn...',
    '...ntttttttn....',
    '...nnnnnnnnnn...',
    '...tttttttttt...',
    '...tgtgtgtgtt...',   # broderie losanges
    '....tttttttt....',
]
BODY = [r.ljust(16, '.')[:16] for r in BODY]

# Jambes — cycle de marche sur 4 temps (2 poses)
LEGS_A = [
    '.....bb..bb.....',
    '.....bb..bb.....',
    '.....bb..bb.....',
    '....bbb..bbb....',
    '....ooo..ooo....',
]
LEGS_B = [
    '....bb...bb.....',
    '...bb.....bb....',
    '..bb.......bb...',
    '.bbb.......bbb..',
    '.ooo.......ooo..',
]

# Khopesh (courbe caractéristique)
KHOPESH = [
    '..ww',
    '.ww.',
    'ww..',
    'w...',
    'w...',
    'g...',
    'g...',
    'b...',
]

TIZIRI_W, TIZIRI_H = 16, 19


def _blit(d, rows, x, y, flip=False, palette=PAL, s=1):
    """Dessine une grille de pixels ; `flip` retourne horizontalement."""
    w = len(rows[0])
    for ry, row in enumerate(rows):
        for rx, ch in enumerate(row):
            if ch == '.':
                continue
            c = (w - 1 - rx) if flip else rx
            cx, cy = x + c * s, y + ry * s
            d.rectangle([cx, cy, cx + s - 1, cy + s - 1], fill=palette[ch])


def _mix(c1, c2, k):
    return tuple(int(c1[i] + (c2[i] - c1[i]) * k) for i in range(3))


def draw_tiziri(d, x, y, t, mode='walk', facing=1, ground=(0, 0, 0), s=2):
    """
    Dessine Tiziri. (x, y) = coin haut-gauche de la grille 16x19.
    mode  : 'walk' | 'idle' | 'combat'
    facing: 1 = regarde à droite, -1 = à gauche
    s     : taille d'un pixel du sprite (2 = lisibilité HD)
    """
    flip = facing < 0
    back = 1 if flip else -1          # côté de la nuque / de la cape
    front = -back                     # côté du regard

    phase = int(t * 6) % 4 if mode == 'walk' else 0
    legs = LEGS_B if (mode == 'walk' and phase in (1, 3)) else (
        LEGS_B if mode == 'combat' else LEGS_A)
    bob = 1 if (mode == 'walk' and phase in (1, 3)) else 0
    y0 = y - bob * s
    sway = math.sin(t * 4.5)
    PW, PH = TIZIRI_W * s, TIZIRI_H * s

    def px(col, row):
        """Coin haut-gauche (en pixels) d'une case de la grille."""
        return x + col * s, y0 + row * s

    def block(col, row, color):
        cx, cy = px(col, row)
        d.rectangle([cx, cy, cx + s - 1, cy + s - 1], fill=color)

    # --- ombre au sol ---
    d.ellipse([x + s, y0 + PH - s, x + PW - s, y0 + PH + s],
              fill=_mix(ground, (0, 0, 0), .5))

    # --- cape (derrière, elle ondule) ---
    for i in range(10):
        row = 7 + i
        reach = 2 + i // 2
        tip = int(sway * (i / 5.0))
        if back < 0:
            cols = range(max(0, 3 - reach + tip), 5)
        else:
            cols = range(TIZIRI_W - 5, min(TIZIRI_W, TIZIRI_W - 4 + reach + tip + 1))
        col_color = PAL['C'] if (i % 3 == 0) else PAL['c']
        for c in cols:
            block(c, row, col_color)

    # --- tresse derrière la nuque ---
    for i in range(6):
        off = int(math.sin(t * 3.6 + i * 0.7) * 1.4)
        c = (3 - i // 3 + off) if back < 0 else (TIZIRI_W - 4 + i // 3 + off)
        block(c, 1 + i, PAL['h'] if i % 2 else PAL['H'])
        block(c + 1, 1 + i, PAL['h'])

    # --- bras arrière ---
    swing = 0
    if mode == 'walk':
        swing = 1 if phase == 1 else (-1 if phase == 3 else 0)
    arm_back_cols = [1, 2] if back < 0 else [13, 14]
    arm_front_cols = [12, 13] if back < 0 else [2, 3]
    for row in range(7, 11):
        for c in arm_back_cols:
            block(c, row, PAL['T'])
    for c in arm_back_cols:
        block(c, 11, PAL['S'])

    # --- corps + jambes ---
    _blit(d, BODY, x, y0, flip=False, s=s)
    _blit(d, legs, x, y0 + 14 * s, flip=False, s=s)

    # --- bras avant (oscille) ---
    for row in range(7, 11):
        for c in arm_front_cols:
            block(c + swing, row, PAL['t'])
    for c in arm_front_cols:
        block(c + swing, 11, PAL['s'])

    # --- amulette dorée (pulse) ---
    pulse = 0.5 + 0.5 * math.sin(t * 3.0)
    halo = _mix((212, 175, 55), (255, 244, 200), pulse)
    cx, cy = px(6, 8)
    d.rectangle([cx - s // 2, cy - s // 2, cx + s + s // 2 - 1, cy + s + s // 2 - 1],
                fill=_mix(ground, halo, .35 + .45 * pulse))
    d.rectangle([cx, cy, cx + s - 1, cy + s - 1], fill=halo)

    # --- khopesh en garde ---
    if mode == 'combat':
        hand_col = 12 if back < 0 else 0
        hx, hy = px(hand_col, 4)
        _blit(d, KHOPESH, hx, hy, flip=(back > 0), s=s)
        if int(t * 8) % 3 == 0:
            tip_col = 15 if back < 0 else 0
            tx, ty = px(tip_col, 4)
            d.rectangle([tx, ty, tx + s - 1, ty + s - 1], fill=(255, 255, 240))


# ---------------------------------------------------------------- POUSSIÈRE
DUST = [
    dict(x=random.uniform(0, W), y=random.uniform(0, H),
         s=random.choice([1, 1, 1, 2]),
         vx=random.uniform(-3.0, -0.8), vy=random.uniform(-1.6, -0.3),
         a=random.uniform(0.25, 0.9))
    for _ in range(70)
]


def draw_dust(d, t, color=OR, alpha_scale=1.0):
    for p in DUST:
        x = (p["x"] + p["vx"] * t * 6) % (W + 10) - 5
        y = (p["y"] + p["vy"] * t * 6) % (H + 10) - 5
        a = p["a"] * alpha_scale
        c = tuple(int(26 + (color[i] - 26) * a) for i in range(3))
        d.rectangle([int(x), int(y), int(x) + p["s"] - 1, int(y) + p["s"] - 1], fill=c)


# ---------------------------------------------------------------- SCÈNE 1
def scene_ksar(t):
    """Ksar de terre au coucher du soleil — caméra qui panne vers la droite."""
    img = vgrad((60, 70, 110), (216, 150, 90))
    d = ImageDraw.Draw(img)

    pan = int(t * 9)  # parallaxe

    # Soleil
    sx, sy, sr = 70 - pan // 3, 78, 17
    d.ellipse([sx - sr, sy - sr, sx + sr, sy + sr], fill=(250, 214, 130))

    # Collines lointaines
    d.polygon([(-40 - pan // 2, 108), (60 - pan // 2, 74), (160 - pan // 2, 108)], fill=(78, 62, 74))
    d.polygon([(120 - pan // 2, 108), (230 - pan // 2, 66), (360 - pan // 2, 108)], fill=(70, 56, 68))

    # Architecture du Ksar (rectangles en pisé + créneaux)
    buildings = [
        (10, 66, 46, 108), (52, 78, 84, 108), (90, 58, 132, 108),
        (140, 74, 176, 108), (186, 62, 232, 108), (244, 80, 280, 108),
        (286, 70, 330, 108),
    ]
    for bx0, by0, bx1, by1 in buildings:
        x0, x1 = bx0 - pan, bx1 - pan
        if x1 < -10 or x0 > W + 10:
            continue
        d.rectangle([x0, by0, x1, by1], fill=(58, 42, 32))
        # créneaux
        for cx in range(int(x0), int(x1) - 3, 7):
            d.rectangle([cx, by0 - 3, cx + 3, by0], fill=(58, 42, 32))
        # fenêtres éclairées
        for wx in range(int(x0) + 5, int(x1) - 4, 11):
            d.rectangle([wx, by0 + 9, wx + 3, by0 + 13], fill=(255, 196, 96))

    # Sol
    d.rectangle([0, 108, W, H], fill=(54, 38, 28))
    for i in range(0, W, 16):
        d.rectangle([i - pan % 16, 108, i - pan % 16 + 8, 109], fill=(72, 52, 38))

    # Tiziri qui marche, cape au vent
    hx = 46 + int(t * 13)
    draw_tiziri(d, hx, 108 - TIZIRI_H * 2, t, mode='walk', facing=1,
                ground=(54, 38, 28), s=2)

    # Premier plan : bande sombre pour la profondeur
    fg = []
    for x in range(0, W + 1, 4):
        fg.append((x, 154 + int(math.sin((x + pan) / 26.0) * 4)))
    fg += [(W, H), (0, H)]
    d.polygon(fg, fill=(36, 26, 19))
    for rx in range(0, W, 37):
        rw = 9 + (rx % 5)
        d.rectangle([(rx - pan) % (W + 20) - 10, 150, (rx - pan) % (W + 20) - 10 + rw, 156],
                    fill=(36, 26, 19))

    draw_dust(d, t, OR, 0.9)
    return img


# ---------------------------------------------------------------- SCÈNE 2
def scene_desert(t):
    """Mer de sable — Tiziri traverse les dunes."""
    img = vgrad((196, 140, 92), (240, 208, 150))
    d = ImageDraw.Draw(img)

    pan = int(t * 12)

    # Grand soleil
    sx, sy, sr = 236, 52, 22
    d.ellipse([sx - sr, sy - sr, sx + sr, sy + sr], fill=(255, 236, 176))

    # Dunes en couches
    dunes = [
        (112, (176, 128, 78), 9.0, 26),
        (128, (158, 112, 66), 7.0, 20),
        (146, (136, 94, 54), 5.5, 16),
    ]
    for base, color, freq, amp in dunes:
        pts = []
        for x in range(0, W + 1, 4):
            y = base + math.sin((x + pan * (0.4 + base / 300)) / freq) * (amp / 6)
            pts.append((x, y))
        pts += [(W, H), (0, H)]
        d.polygon(pts, fill=color)

    # Herbes sèches
    for i in range(0, W, 23):
        gx = (i - pan) % (W + 20) - 10
        gy = 140 + int(math.sin((i + pan) / 20.0) * 4)
        for k in (-2, 0, 2):
            d.line([gx, gy, gx + k, gy - 5], fill=(96, 74, 40))

    # Tiziri traverse les dunes
    hx = 30 + int(t * 19)
    draw_tiziri(d, hx, 140 - TIZIRI_H * 2, t, mode='walk', facing=1,
                ground=(136, 94, 54), s=2)

    # Premier plan : crête de dune au premier plan
    fg = []
    for x in range(0, W + 1, 4):
        fg.append((x, 162 + int(math.sin((x + pan * 1.6) / 34.0) * 7)))
    fg += [(W, H), (0, H)]
    d.polygon(fg, fill=(96, 64, 36))

    draw_dust(d, t * 1.4, OR, 1.0)
    return img


# ---------------------------------------------------------------- SCÈNE 3
def scene_boss(t):
    """Affrontement d'un boss légendaire — lueur rouge, tensions."""
    img = vgrad((46, 16, 22), (14, 8, 10))
    img = radial_glow(img, 218, 74, 120, (150, 40, 40), 1.15)
    d = ImageDraw.Draw(img)

    # Sol de la grotte
    d.rectangle([0, 138, W, H], fill=(24, 14, 16))
    for i in range(0, W, 11):
        d.rectangle([i, 138, i + 5, 139], fill=(52, 28, 30))

    # Stèles gravées à l'arrière-plan
    for sx in (18, 300):
        d.rectangle([sx, 84, sx + 16, 138], fill=(38, 24, 26))
        d.rectangle([sx + 2, 86, sx + 14, 136], outline=(90, 62, 44))
        d.line([sx + 4, 96, sx + 12, 96], fill=OR)
        d.line([sx + 4, 104, sx + 12, 104], fill=OR)

    # Boss : silhouette cornue
    pulse = 1.0 + 0.06 * math.sin(t * 6)
    bx, by = 216, 62
    bw, bh = int(58 * pulse), int(76 * pulse)
    d.ellipse([bx - bw // 2, by, bx + bw // 2, by + bh], fill=(16, 8, 10))
    # cornes
    d.polygon([(bx - 24, by + 8), (bx - 34, by - 20), (bx - 10, by + 4)], fill=(16, 8, 10))
    d.polygon([(bx + 24, by + 8), (bx + 34, by - 20), (bx + 10, by + 4)], fill=(16, 8, 10))
    # bras
    d.polygon([(bx - 26, by + 30), (bx - 52, by + 66), (bx - 34, by + 70)], fill=(16, 8, 10))
    d.polygon([(bx + 26, by + 30), (bx + 52, by + 66), (bx + 34, by + 70)], fill=(16, 8, 10))
    # yeux incandescents
    blink = 0 if int(t * 2.2) % 7 == 6 else 1
    if blink:
        for ex in (bx - 12, bx + 4):
            d.rectangle([ex, by + 26, ex + 8, by + 32], fill=(255, 92, 60))
            d.rectangle([ex + 2, by + 28, ex + 6, by + 30], fill=(255, 210, 140))

    # Tiziri en garde, khopesh levé face au boss
    draw_tiziri(d, 70, 138 - TIZIRI_H * 2, t, mode='combat', facing=1,
                ground=(24, 14, 16), s=2)

    # Premier plan : sol de grotte sombre
    fg = []
    for x in range(0, W + 1, 4):
        fg.append((x, 164 + int(math.sin((x + 40) / 30.0) * 3)))
    fg += [(W, H), (0, H)]
    d.polygon(fg, fill=(13, 8, 9))

    # Étincelles rouges qui montent
    for _ in range(26):
        ex = random.randint(0, W - 1)
        ey = int((random.uniform(0, 1) * H - t * 34) % H)
        d.rectangle([ex, ey, ex, ey], fill=(255, 120, 70))

    draw_dust(d, t * 1.8, ROUGE, 0.8)
    return img


# ---------------------------------------------------------------- MONTAGE
SCENES = [
    (scene_ksar,   0.0, 3.7),
    (scene_desert, 3.7, 7.1),
    (scene_boss,   7.1, 10.0),
]
FADE = 0.55  # fondu croisé (s)


def render_frame(t):
    """Compose l'image à l'instant t (secondes) avec fondus croisés."""
    idx = 0
    for i, (_, s, e) in enumerate(SCENES):
        if t >= s:
            idx = i

    fn, s, e = SCENES[idx]
    img = fn(max(t - s, 0.0))

    # Fondus croisés à la fin de chaque scène
    if idx < len(SCENES) - 1 and t > e - FADE:
        nxt_fn, ns, _ = SCENES[idx + 1]
        k = (t - (e - FADE)) / FADE
        img = Image.blend(img, nxt_fn(max(t - ns, 0.0)), min(max(k, 0.0), 1.0))

    # Vignette légère
    return img


VIGNETTE = None


def build_vignette():
    global VIGNETTE
    yy, xx = np.mgrid[0:H, 0:W]
    d = np.sqrt(((xx - W / 2) / (W / 2)) ** 2 + ((yy - H / 2) / (H / 2)) ** 2)
    f = (1.0 - np.clip(d - 0.55, 0, 1) * 0.75)[:, :, None]
    VIGNETTE = f


def encode():
    import imageio_ffmpeg
    ffmpeg = imageio_ffmpeg.get_ffmpeg_exe()
    out = os.path.join(OUT_DIR, "trailer.mp4")

    cmd = [
        ffmpeg, "-y",
        "-f", "rawvideo", "-vcodec", "rawvideo",
        "-s", f"{OUT_W}x{OUT_H}",
        "-pix_fmt", "rgb24",
        "-r", str(FPS),
        "-i", "-",
        "-c:v", "libx264", "-preset", "medium", "-crf", "20",
        "-pix_fmt", "yuv420p",
        "-movflags", "+faststart",
        out,
    ]
    proc = subprocess.Popen(cmd, stdin=subprocess.PIPE,
                            stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)

    for i in range(N_FRAMES):
        t = i / FPS
        frame = render_frame(t)
        arr = np.asarray(frame, dtype=float)
        if VIGNETTE is not None:
            arr = arr * VIGNETTE
        arr = arr.astype(np.uint8)

        # Agrandissement NEAREST pour un rendu pixel art net
        big = Image.fromarray(arr, "RGB").resize((OUT_W, OUT_H), Image.NEAREST)
        proc.stdin.write(big.tobytes())

        if i % 48 == 0:
            print(f"  frame {i}/{N_FRAMES}  ({t:.1f}s)")

    proc.stdin.close()
    proc.wait()
    print(f"[OK] {out} ({os.path.getsize(out) / 1e6:.1f} MB)")

    # Copie pour la section "gameplay teaser" de la page d'accueil
    gameplay = os.path.join(OUT_DIR, "gameplay.mp4")
    with open(out, "rb") as a, open(gameplay, "wb") as b:
        b.write(a.read())
    print(f"[OK] {gameplay}")
    return out


if __name__ == "__main__":
    build_vignette()
    print(f"Génération de {N_FRAMES} frames ({DURATION}s @ {FPS}fps, {OUT_W}x{OUT_H})...")
    encode()

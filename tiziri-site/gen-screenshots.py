#!/usr/bin/env python3
"""
Génère les 8 captures d'écran de la galerie (pages/gameplay.html)
-------------------------------------------------------------------
Réutilise le moteur pixel art de gen-video.py : mêmes décors, même
personnage de Tiziri, mêmes palettes que la vidéo — les captures
ressemblent donc exactement au jeu.

Usage : python gen-screenshots.py
Sortie : assets/images/screenshot-*.png  (1600x900)
"""
import importlib.util
import math
import os

import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))


def _load(name, modname):
    spec = importlib.util.spec_from_file_location(modname, os.path.join(HERE, name))
    mod = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(mod)
    return mod


gv = _load("gen-video.py", "gv")
clips = _load("gen-gameplay-clips.py", "clips")

W, H = gv.W, gv.H
OUT_DIR = os.path.join(HERE, "assets", "images")
os.makedirs(OUT_DIR, exist_ok=True)

OUT_SCALE = 5           # 320x180 -> 1600x900
OUT_W, OUT_H = W * OUT_SCALE, H * OUT_SCALE


# ============================================================ NOUVELLES SCÈNES
def scene_grottes(t):
    """Grottes peintes — silhouettes rupestres à la torche."""
    img = gv.vgrad((26, 24, 34), (12, 11, 16))
    img = gv.radial_glow(img, 62, 96, 96, (255, 150, 60), 0.85)
    img = gv.radial_glow(img, 258, 78, 80, (255, 150, 60), 0.6)
    d = ImageDraw.Draw(img)

    # Paroi rocheuse (strates irrégulières)
    for by in range(14, H, 18):
        off = 0 if (by // 18) % 2 == 0 else 22
        for bx in range(-30 + off, W, 46):
            d.rectangle([bx, by, bx + 43, by + 16], fill=(34, 30, 38))
            d.rectangle([bx, by, bx + 43, by + 1], fill=(48, 42, 52))

    # Peintures rupestres (cerfs et danseurs en ocre)
    OCRE_P = (196, 122, 70)
    for gx in (120, 176, 232):
        gy = 52
        # cerf : corps, tête, pattes, bois
        d.rectangle([gx, gy, gx + 16, gy + 7], fill=OCRE_P)
        d.rectangle([gx + 14, gy - 5, gx + 20, gy + 2], fill=OCRE_P)
        d.line([gx + 16, gy - 5, gx + 14, gy - 12], fill=OCRE_P, width=2)
        d.line([gx + 19, gy - 5, gx + 22, gy - 12], fill=OCRE_P, width=2)
        d.line([gx + 2, gy + 7, gx + 1, gy + 16], fill=OCRE_P, width=2)
        d.line([gx + 12, gy + 7, gx + 14, gy + 16], fill=OCRE_P, width=2)
        # motif en zigzag sous l'animal
        for i in range(5):
            d.line([gx + i * 5, gy + 26 + (i % 2) * 6, gx + i * 5 + 5,
                    gy + 26 + ((i + 1) % 2) * 6], fill=OCRE_P, width=2)

    # Torches
    for tx, ty in ((62, 104), (258, 86)):
        d.rectangle([tx - 2, ty, tx + 2, ty + 30], fill=(78, 54, 34))
        flick = 0.8 + 0.2 * math.sin(t * 9 + tx)
        d.ellipse([tx - 5, ty - 11, tx + 5, ty + 1], fill=(255, 178, 88))
        d.ellipse([tx - 2, ty - 8, tx + 2, ty - 3], fill=(255, 236, 180))
        img = gv.radial_glow(img, tx, ty - 6, 46 * flick, (255, 150, 60), 0.5 * flick)
        d = ImageDraw.Draw(img)

    # Sol
    d.rectangle([0, 150, W, H], fill=(20, 17, 22))
    for i in range(0, W, 19):
        d.rectangle([i, 150, i + 9, 151], fill=(32, 27, 34))

    # Tiziri contemple les peintures
    gv.draw_tiziri(d, 96, 150 - gv.TIZIRI_H * 2, t, mode='idle',
                   facing=1, ground=(20, 17, 22), s=2)

    # Silhouettes de stalagmites au premier plan
    for sx in (8, 300):
        d.polygon([(sx, H), (sx + 9, 120), (sx + 18, H)], fill=(10, 9, 12))

    gv.draw_dust(d, t, (255, 170, 90), 0.8)
    return img


def scene_oasis(t):
    """Oasis oubliée — palmiers, eau turquoise, Tiziri qui marche."""
    img = gv.vgrad((44, 118, 122), (150, 196, 150))
    d = ImageDraw.Draw(img)

    pan = int(t * 6)

    # Soleil voilé
    d.ellipse([244 - 40, 20, 244 + 40, 100], fill=(255, 240, 196))

    # Palmiers
    def palm(x, base, hgt, sway):
        d.line([x, base, x + sway, base - hgt], fill=(74, 52, 34), width=3)
        tx, ty = x + sway, base - hgt
        for a in range(6):
            ang = -2.6 + a * 0.62
            ex = int(tx + math.cos(ang) * 20)
            ey = int(ty + math.sin(ang) * 11)
            d.line([tx, ty, ex, ey], fill=(38, 96, 66), width=3)
            d.line([tx, ty, ex, ey + 3], fill=(52, 124, 82), width=1)

    palm(46 - pan % 40, 132, 52, int(math.sin(t) * 3))
    palm(150 - pan % 40, 138, 64, int(math.sin(t + 1) * 3))
    palm(268 - pan % 40, 130, 46, int(math.sin(t + 2) * 3))

    # Bassin d'eau turquoise + reflets
    d.rectangle([0, 138, W, 156], fill=(34, 132, 130))
    for i in range(0, W, 13):
        off = int(math.sin((i + t * 26) / 17.0) * 3)
        d.rectangle([i, 142 + off, i + 7, 143 + off], fill=(96, 214, 204))
    d.rectangle([0, 156, W, H], fill=(120, 92, 58))
    for i in range(0, W, 15):
        d.rectangle([i, 156, i + 8, 157], fill=(146, 114, 72))

    # Tiziri qui longe le bassin
    gv.draw_tiziri(d, 118, 156 - gv.TIZIRI_H * 2, t, mode='walk',
                   facing=1, ground=(120, 92, 58), s=2)

    # Végétation au premier plan
    fg = []
    for x in range(0, W + 1, 5):
        fg.append((x, 168 + int(math.sin((x + 20) / 21.0) * 5)))
    fg += [(W, H), (0, H)]
    d.polygon(fg, fill=(30, 74, 54))

    gv.draw_dust(d, t, (240, 230, 180), 0.7)
    return img


def scene_atlas(t):
    """Hautes montagnes de l'Atlas — sentier enneigé, air froid."""
    img = gv.vgrad((74, 96, 140), (196, 208, 224))
    d = ImageDraw.Draw(img)

    pan = int(t * 5)

    # Chaînes lointaines (neige)
    for i, (peak, base, col) in enumerate([
        (60, 112, (86, 100, 132)), (150, 104, (70, 84, 118)),
        (246, 116, (96, 110, 142)), (330, 108, (74, 88, 122))]):
        x = peak - pan // (2 + i)
        d.polygon([(x - 78, base), (x, 44 + i * 6), (x + 78, base)], fill=col)
        d.polygon([(x - 24, 66 + i * 4), (x, 44 + i * 6), (x + 24, 66 + i * 4)],
                  fill=(238, 242, 250))

    # Nuages
    for cx in (70, 200, 300):
        cy = 34 + (cx % 3) * 7
        d.ellipse([cx, cy, cx + 46, cy + 12], fill=(226, 232, 244))
        d.ellipse([cx + 14, cy - 7, cx + 40, cy + 6], fill=(236, 240, 250))

    # Sentier + cairn
    d.rectangle([0, 132, W, H], fill=(150, 158, 176))
    d.polygon([(0, 178), (0, 150), (W, 138), (W, 178)], fill=(178, 184, 198))
    for cx in (64, 214):
        d.rectangle([cx, 136, cx + 12, 140], fill=(110, 116, 132))
        d.rectangle([cx + 2, 132, cx + 10, 136], fill=(126, 132, 148))
        d.rectangle([cx + 4, 129, cx + 8, 132], fill=(142, 148, 164))

    # Tiziri gravit le sentier, cape au vent
    gv.draw_tiziri(d, 150, 152 - gv.TIZIRI_H * 2, t, mode='walk',
                   facing=1, ground=(150, 158, 176), s=2)

    # Flocons
    for i in range(34):
        fx = int((i * 37 + t * 18) % W)
        fy = int((i * 53 + t * 26) % H)
        d.rectangle([fx, fy, fx, fy], fill=(255, 255, 255))

    gv.draw_dust(d, t, (255, 255, 255), 0.9)
    return img


def scene_nuit(t):
    """Cinématique — Tiziri sur une falaise, nuit étoilée sur le ksar."""
    img = gv.vgrad((14, 18, 44), (44, 42, 76))
    img = gv.radial_glow(img, 250, 46, 90, (210, 220, 255), 0.55)
    d = ImageDraw.Draw(img)

    # Étoiles
    random_mod = gv.random
    for i in range(70):
        sx = (i * 61) % W
        sy = (i * 37) % 96
        tw = 0.5 + 0.5 * math.sin(t * 2 + i)
        if tw > 0.45:
            d.rectangle([sx, sy, sx, sy], fill=(230, 234, 255))

    # Lune
    d.ellipse([232, 24, 268, 60], fill=(246, 244, 224))
    d.ellipse([240, 30, 252, 42], fill=(226, 224, 202))

    # Ksar lointain (fenêtres allumées)
    for bx, by0, bw in ((40, 118, 34), (86, 126, 28), (126, 114, 40), (178, 124, 30)):
        d.rectangle([bx, by0, bx + bw, 140], fill=(26, 22, 34))
        for wx in range(bx + 5, bx + bw - 4, 11):
            d.rectangle([wx, by0 + 8, wx + 3, by0 + 12], fill=(255, 196, 110))

    # Falaise (premier plan)
    d.polygon([(0, 146), (120, 138), (240, 150), (W, 142), (W, H), (0, H)],
              fill=(22, 20, 34))
    d.line([(0, 146), (120, 138), (240, 150), (W, 142)], fill=(64, 66, 96), width=2)

    # Tiziri immobile, cape au vent
    gv.draw_tiziri(d, 196, 146 - gv.TIZIRI_H * 2, t, mode='idle',
                   facing=1, ground=(22, 20, 34), s=2)

    gv.draw_dust(d, t, (190, 205, 255), 0.7)
    return img


def scene_boss_hud(t):
    """Combat de boss + interface de jeu (barre de vie, nom, sorts)."""
    from PIL import ImageFont
    img = gv.scene_boss(t)
    d = ImageDraw.Draw(img)
    try:
        font = ImageFont.truetype("arial.ttf", 8)
        font_s = ImageFont.truetype("arial.ttf", 7)
    except OSError:
        font = font_s = ImageFont.load_default()

    # Barre de vie du boss (haut de l'écran)
    d.rectangle([70, 14, 250, 24], fill=(12, 8, 10))
    d.rectangle([72, 16, 248, 22], fill=(58, 20, 24))
    d.rectangle([72, 16, 72 + int(176 * 0.62), 22], fill=(200, 70, 76))
    d.rectangle([70, 14, 250, 24], outline=(212, 175, 55), width=1)
    # Nom du boss
    d.rectangle([96, 3, 232, 12], fill=(12, 8, 10))
    d.text((104, 4), "AICHA KANDICHA", font=font, fill=(245, 245, 220))

    # Barre de vie de Tiziri (bas gauche)
    d.rectangle([10, 158, 96, 168], fill=(12, 8, 10))
    d.rectangle([12, 160, 12 + int(82 * 0.78), 166], fill=(64, 224, 208))
    d.rectangle([10, 158, 96, 168], outline=(212, 175, 55), width=1)
    d.text((14, 170), "TIZIRI  LV.12", font=font_s, fill=(245, 245, 220))

    # Slots de sorts
    for i in range(4):
        sx = 236 + (i % 2) * 38
        sy = 138 + (i // 2) * 30
        d.rectangle([sx, sy, sx + 30, sy + 26], fill=(16, 12, 14))
        d.rectangle([sx, sy, sx + 30, sy + 26], outline=(212, 175, 55), width=1)
        d.rectangle([sx + 12, sy + 8, sx + 17, sy + 17],
                    fill=[(212, 175, 55), (200, 70, 76), (64, 224, 208), (200, 155, 107)][i])
        d.text((sx + 11, sy + 17), str(i + 1), font=font_s, fill=(158, 151, 135))
    return img


# ============================================================ RENDU
gv.build_vignette()

SHOTS = [
    ("hero-poster.png",           gv.scene_ksar,       0.8),
    ("screenshot-ksar.png",        gv.scene_ksar,       1.6),
    ("screenshot-grottes.png",     scene_grottes,       2.4),
    ("screenshot-oasis.png",       scene_oasis,         2.0),
    ("screenshot-atlas.png",       scene_atlas,         2.6),
    ("screenshot-desert.png",      gv.scene_desert,     3.2),
    ("screenshot-puzzle.png",      clips.scene_puzzle,  5.2),
    ("screenshot-boss.png",        scene_boss_hud,      1.4),
    ("screenshot-cinematique.png", scene_nuit,          3.0),
]


def render(name, fn, t):
    img = fn(t)
    arr = np.asarray(img, dtype=float) * gv.VIGNETTE
    big = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGB").resize(
        (OUT_W, OUT_H), Image.NEAREST)
    path = os.path.join(OUT_DIR, name)
    big.save(path, optimize=True)
    print(f"[OK] {path} ({os.path.getsize(path) / 1024:.0f} Ko)")


def render_og_cover():
    """Couverture Open Graph 1200x630 (PNG — les réseaux sociaux ignorent le SVG)."""
    from PIL import ImageFont
    w, h = 1200, 630
    # Dégradé diagonal indigo -> noir chaud
    yy, xx = np.mgrid[0:h, 0:w]
    k = np.clip((xx / w) * 0.6 + (yy / h) * 0.4, 0, 1)[:, :, None]
    a = np.array([26, 26, 26], dtype=float)
    b = np.array([46, 74, 123], dtype=float)
    arr = a + (b - a) * k
    img = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGB")
    d = ImageDraw.Draw(img, "RGBA")

    # Losanges discrets
    for gy in range(30, h, 60):
        for gx in range(30, w, 60):
            d.line([(gx, gy - 24), (gx + 24, gy), (gx, gy + 24), (gx - 24, gy), (gx, gy - 24)],
                   fill=(212, 175, 55, 36), width=2)

    # Emblème central
    cx, cy = w // 2, 250
    d.line([(cx, cy - 120), (cx + 120, cy), (cx, cy + 120), (cx - 120, cy), (cx, cy - 120)],
           fill=(212, 175, 55, 255), width=6)
    d.polygon([(cx, cy - 60), (cx + 60, cy), (cx, cy + 60), (cx - 60, cy)],
              fill=(200, 155, 107, 255))
    d.ellipse([cx - 16, cy - 16, cx + 16, cy + 16], fill=(26, 26, 26, 255))

    try:
        f_title = ImageFont.truetype("arialbd.ttf", 112)
        f_sub = ImageFont.truetype("arial.ttf", 34)
    except OSError:
        f_title = f_sub = ImageFont.load_default()

    def center(text, y, font, fill, spacing=0):
        total = sum(d.textlength(ch, font=font) + spacing for ch in text) - spacing
        x = (w - total) / 2
        for ch in text:
            d.text((x, y), ch, font=font, fill=fill)
            x += d.textlength(ch, font=font) + spacing

    center("TIZIRI", 440, f_title, (245, 245, 220), spacing=22)
    center("ECHOS DU TAMAZGHA", 576, f_sub, (212, 175, 55), spacing=10)

    path = os.path.join(OUT_DIR, "og-cover.png")
    img.save(path, optimize=True)
    print(f"[OK] {path} ({os.path.getsize(path) / 1024:.0f} Ko)")


if __name__ == "__main__":
    print(f"Génération de {len(SHOTS)} captures ({OUT_W}x{OUT_H})...")
    for name, fn, t in SHOTS:
        render(name, fn, t)
    render_og_cover()
    print("[OK] Captures générées.")

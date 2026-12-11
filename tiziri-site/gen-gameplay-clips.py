#!/usr/bin/env python3
"""
Génère les 5 extraits de gameplay de la page pages/gameplay.html
------------------------------------------------------------------
Réutilise le moteur de rendu pixel art de gen-video.py :
  • exploration-ksar.mp4   — balade dans le Ksar
  • traversee-desert.mp4   — traversée de la mer de sable
  • boss-fight.mp4         — combat de boss (phase sombre)
  • boss-aicha.mp4         — même combat, grade rouge (2e phase)
  • puzzle-tifinagh.mp4    — déchiffrement d'une stèle Tifinagh

Usage : python gen-gameplay-clips.py
"""
import importlib.util
import os
import subprocess

import numpy as np
from PIL import Image, ImageDraw

# ---------------------------------------------------------------- IMPORT MOTEUR
HERE = os.path.dirname(os.path.abspath(__file__))
spec = importlib.util.spec_from_file_location("gv", os.path.join(HERE, "gen-video.py"))
gv = importlib.util.module_from_spec(spec)
spec.loader.exec_module(gv)

W, H, FPS = gv.W, gv.H, gv.FPS
OUT_W, OUT_H, OUT_DIR = gv.OUT_W, gv.OUT_H, gv.OUT_DIR
CLIP_SECONDS = 6.0
N_FRAMES = int(FPS * CLIP_SECONDS)


# ---------------------------------------------------------------- HELPERS
def grade(img, mult=(1.0, 1.0, 1.0), lift=(0, 0, 0)):
    """Teinte l'image (multiplicateur / ajout de luminance)."""
    arr = np.asarray(img, dtype=float)
    arr = arr * np.array(mult, dtype=float) + np.array(lift, dtype=float)
    return Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGB")


# --------------------------------------------------- SCÈNE SPÉCIALE : PUZZLE
# Glyphes Tifinagh simplifiés : liste de segments dans une grille 0..6
GLYPHS = {
    "y": [(3, 0, 3, 6), (0, 1, 3, 3), (6, 1, 3, 3)],   # ⵣ
    "a": [(0, 6, 3, 0), (3, 0, 6, 6)],                  # ⴰ
    "t": [(0, 1, 6, 1), (3, 1, 3, 6)],                  # ⵜ
    "d": [(0, 0, 0, 6), (0, 0, 5, 3), (0, 6, 5, 3)],    # ⴷ
    "b": [(0, 0, 0, 6), (0, 0, 5, 0), (0, 6, 5, 6)],    # ⵱
}
SOLVE_ORDER = ["y", "a", "t", "d", "b"]


def draw_glyph(d, key, x, y, s, color, width=2):
    """Dessine un caractère Tifinagh à la taille `s` (grille 7x7 -> 7*s px)."""
    for x0, y0, x1, y1 in GLYPHS[key]:
        d.line([x + x0 * s, y + y0 * s, x + x1 * s, y + y1 * s],
               fill=color, width=width)


def scene_puzzle(t):
    """Grotte : une stèle Tifinagh s'allume glyphes après glyphes."""
    img = gv.vgrad((24, 26, 44), (10, 9, 14))
    d = ImageDraw.Draw(img)

    # Paroi de pierre (blocs)
    for by in range(20, H, 22):
        off = 0 if (by // 22) % 2 == 0 else 18
        for bx in range(-20 + off, W, 36):
            d.rectangle([bx, by, bx + 34, by + 20], fill=(30, 28, 36))
            d.rectangle([bx, by, bx + 34, by + 1], fill=(42, 39, 50))

    # Stèle centrale
    sx0, sy0, sx1, sy1 = 96, 24, 224, 156
    d.rectangle([sx0, sy0, sx1, sy1], fill=(52, 47, 56))
    d.rectangle([sx0 + 3, sy0 + 3, sx1 - 3, sy1 - 3], fill=(38, 34, 42))
    d.rectangle([sx0, sy0, sx1, sy0 + 4], fill=(66, 60, 72))
    # Losange amazigh gravé en haut de la stèle
    cx, cy = (sx0 + sx1) // 2, sy0 + 16
    d.polygon([(cx, cy - 9), (cx + 13, cy), (cx, cy + 9), (cx - 13, cy)],
              outline=(84, 76, 92), width=2)

    # Glyphes : allumés progressivement (1 tous les 0,9 s)
    for i, key in enumerate(SOLVE_ORDER):
        gy = sy0 + 30 + i * 20
        solved = t > 0.9 * (i + 1)
        col = (255, 226, 140) if solved else (96, 88, 104)
        draw_glyph(d, key, cx - 7, gy, 2, col, width=3)
        if solved:
            img = gv.radial_glow(img, cx, gy + 6, 26, (212, 175, 55), 0.55)
            d = ImageDraw.Draw(img)

    # Torches latérales (flamme qui pulse)
    flick = 0.75 + 0.25 * math_sin(t * 9)
    for tx in (34, W - 34):
        d.rectangle([tx - 2, 78, tx + 2, 104], fill=(70, 50, 34))
        d.ellipse([tx - 5, 66, tx + 5, 78], fill=(255, 176, 84))
        img = gv.radial_glow(img, tx, 72, 58 * flick, (255, 150, 60), 0.75 * flick)
        d = ImageDraw.Draw(img)

    # Tiziri devant la stèle, attentive (imobile, cape qui bouge)
    gv.draw_tiziri(d, 62, 156 - gv.TIZIRI_H * 2, t, mode='idle',
                   facing=1, ground=(30, 28, 36), s=2)

    # Sol de grotte
    d.rectangle([0, 156, W, H], fill=(22, 20, 27))
    for i in range(0, W, 21):
        d.rectangle([i, 156, i + 10, 157], fill=(34, 31, 41))

    # Poussière en suspension
    gv.draw_dust(d, t, (212, 175, 55), 0.7)
    return img


def math_sin(x):
    import math
    return math.sin(x)


# ---------------------------------------------------------------- CLIPS
# (nom de fichier, fonction de scène, décalage temporel, grade)
CLIPS = [
    ("exploration-ksar.mp4", gv.scene_ksar,   0.0, (1.0, 1.0, 1.0)),
    ("traversee-desert.mp4", gv.scene_desert, 1.5, (1.0, 1.0, 1.0)),
    ("boss-fight.mp4",       gv.scene_boss,   0.0, (0.94, 0.96, 1.06)),
    ("boss-aicha.mp4",       gv.scene_boss,   2.4, (1.12, 0.92, 0.92)),
    ("puzzle-tifinagh.mp4",  scene_puzzle,    0.0, (1.0, 1.0, 1.0)),
]


def encode_clip(name, fn, offset, mult):
    """Rend N_FRAMES images et les encode en MP4 H.264."""
    import imageio_ffmpeg
    ffmpeg = imageio_ffmpeg.get_ffmpeg_exe()
    out = os.path.join(OUT_DIR, name)

    cmd = [
        ffmpeg, "-y",
        "-f", "rawvideo", "-vcodec", "rawvideo",
        "-s", f"{OUT_W}x{OUT_H}",
        "-pix_fmt", "rgb24",
        "-r", str(FPS),
        "-i", "-",
        "-c:v", "libx264", "-preset", "medium", "-crf", "21",
        "-pix_fmt", "yuv420p",
        "-movflags", "+faststart",
        out,
    ]
    proc = subprocess.Popen(cmd, stdin=subprocess.PIPE,
                            stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)

    for i in range(N_FRAMES):
        t = i / FPS
        frame = grade(fn(t + offset), mult)
        arr = np.asarray(frame, dtype=float)
        if gv.VIGNETTE is not None:
            arr = arr * gv.VIGNETTE
        big = Image.fromarray(arr.astype(np.uint8), "RGB").resize(
            (OUT_W, OUT_H), Image.NEAREST)
        proc.stdin.write(big.tobytes())
        if i % 48 == 0:
            print(f"  {name}  frame {i}/{N_FRAMES}")

    proc.stdin.close()
    proc.wait()
    print(f"[OK] {out} ({os.path.getsize(out) / 1e6:.2f} MB)")


if __name__ == "__main__":
    gv.build_vignette()
    print(f"Génération de {len(CLIPS)} clips ({CLIP_SECONDS}s @ {FPS}fps)...")
    for name, fn, offset, mult in CLIPS:
        encode_clip(name, fn, offset, mult)
    print("[OK] Tous les extraits de gameplay sont générés.")

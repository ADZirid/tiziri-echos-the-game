"""Animations de Tiziri et montage de la sprite sheet (frames 32x48)."""
import json
import math
from PIL import Image, ImageDraw, ImageFont
from tiziri_sprite import front, back, side, blade, arc, mirror, render, W, H, T, COL, Frame


def done(f):
    f.outline()
    return f.flatten()


# ------------------------------------------------------------------ idle (4 frames)
IDLE = [dict(dy=0, braid=0, tail=0), dict(dy=0, braid=0, tail=1),
        dict(dy=1, braid=1, tail=1), dict(dy=1, braid=1, tail=0)]

def idle(view):
    out = []
    for p in IDLE:
        if view == 'side':
            q = dict(dy=p['dy'], braid=p['braid'], tail=p['tail'])
            out.append(done(side(q)))
        else:
            out.append(done((front if view == 'front' else back)(dict(p))))
    return out


# ------------------------------------------------------------------ marche (6 frames)
def walk(view):
    out = []
    for i in range(6):
        ph = i * math.pi / 3
        lift_l = round(max(0, math.sin(ph)) * 2)
        lift_r = round(max(0, -math.sin(ph)) * 2)
        bob = 1 if i in (0, 3) else 0
        swing = round(math.sin(ph))
        if view in ('front', 'back'):
            p = dict(dy=bob, footL=lift_l, footR=lift_r, armL=-swing, armR=swing,
                     braid=i % 2, tail=(i // 2) % 2, hemSway=(1 if i < 3 else -1) if i not in (0, 3) else 0)
            out.append(done((front if view == 'front' else back)(p)))
        else:
            near = [3, 1, -1, -3, -1, 1][i]
            p = dict(dy=bob, near=near, far=-near,
                     liftNear=1 if i in (4, 5) else 0, liftFar=1 if i in (1, 2) else 0,
                     armX=-near // 2, braid=i % 2, tail=(i // 2) % 2)
            out.append(done(side(p)))
    return out


# ------------------------------------------------------------------ attaques (4 frames)
def arm_to(f, sx, sy, hx, hy):
    """Bras tendu de l'épaule (sx, sy) vers la main (hx, hy) : manche blanche, main ocre."""
    from tiziri_sprite import line_pts
    pts = line_pts(sx, sy, hx, hy)
    for k, (x, y) in enumerate(pts):
        f.set(x, y, 0xf if k < len(pts) - 2 else 9)
        f.set(x + 1, y, 0xa if k < len(pts) - 2 else 9)
    if len(pts) >= 3:
        x, y = pts[-3]
        f.set(x, y, 0xc); f.set(x + 1, y, 0xc)       # poignet brodé


def attack(view):
    out = []
    if view == 'front':
        keys = [  # (main x, y), pointe (x, y), arc éventuel, dy
            ((7, 19), (3, 3), None, 0),
            ((12, 30), (28, 33), (15, 24, 13, 200, 20), 0),
            ((19, 34), (27, 45), (15, 30, 14, 330, 430), 1),
            ((22, 33), (27, 42), None, 0),
        ]
        for (hx, hy), (tx, ty), sm, dy in keys:
            f = front(dict(dy=dy, sheathed=False, armL=0, armR=0))
            # efface le bras droit de Tiziri (côté gauche de l'écran) et le redessine
            for y in range(25 + dy, 36 + dy):
                f.set(8, y, T); f.set(9, y, T)
            arm_to(f, 9, 25 + dy, hx, hy + dy)
            f.outline()
            blade(f, hx, hy + dy, tx, ty, sm)
            out.append(f.flatten())
    elif view == 'back':
        keys = [
            ((22, 33), (27, 44), None, 0),
            ((21, 21), (27, 5), (16, 20, 13, 80, -60), 0),
            ((15, 17), (5, 2), (16, 18, 14, -40, -150), -1),
            ((10, 31), (5, 41), None, 0),
        ]
        for (hx, hy), (tx, ty), sm, dy in keys:
            f = back(dict(dy=max(dy, 0), sheathed=False))
            for y in range(25, 37):
                f.set(22, y, T); f.set(23, y, T)
            arm_to(f, 21, 25, hx, hy)
            f.outline()
            blade(f, hx, hy, tx, ty, sm)
            out.append(f.flatten())
    else:  # profil droit
        keys = [
            ((11, 22), (4, 10), None, 0),
            ((17, 19), (25, 5), (16, 22, 13, 210, 300), 0),
            ((22, 29), (31, 30), (16, 24, 14, 290, 390), 1),
            ((20, 33), (28, 41), None, 0),
        ]
        for (hx, hy), (tx, ty), sm, dy in keys:
            f = side(dict(dy=dy, sheathed=False, noArm=True))
            arm_to(f, 15, 25 + dy, hx, hy + dy)
            f.outline()
            blade(f, hx, hy + dy, tx, ty, sm)
            out.append(f.flatten())
    return out


# ------------------------------------------------------------------ hurt (2 frames)
def hurt():
    f = front(dict(dy=-1, eyes='closed', armsUp=True, sheathed=True))
    a = done(f)
    flash = [[(0xf if (c != T and c != 0) else c) for c in row] for row in a]
    # léger recul : décalage d'un pixel vers le haut déjà appliqué, frame 2 = flash blanc
    return [a, flash]


# ------------------------------------------------------------------ mort (4 frames)
def squash(grid, cut_from, cut_rows, extra_down):
    """Supprime des rangées (genoux qui fléchissent) et pose le haut du corps plus bas."""
    rows = [r[:] for r in grid]
    kept = rows[:cut_from] + rows[cut_from + cut_rows:]
    kept = [[T] * W for _ in range(cut_rows)] + kept
    if extra_down:
        kept = [[T] * W for _ in range(extra_down)] + kept[:-extra_down]
    return kept


def hash01(x, y, s):
    v = (x * 73856093) ^ (y * 19349663) ^ (s * 83492791)
    return (v & 0xffff) / 0xffff


def death():
    base = done(front(dict(dy=0, eyes='closed')))
    k1 = squash(base, 33, 4, 0)                    # genoux qui fléchissent
    k2 = squash(base, 30, 9, 0)                    # agenouillée, tête basse
    for y in range(H):                             # bras qui retombent : rien à changer
        pass
    # dissolution en lumière de lune
    d1 = [[T] * W for _ in range(H)]
    for y in range(H):
        for x in range(W):
            c = k2[y][x]
            if c == T:
                continue
            r = hash01(x, y, 1)
            if r < 0.45:
                d1[y][x] = c
            elif r < 0.6:
                yy = y - 2 - int(hash01(x, y, 2) * 4)
                if 0 <= yy < H:
                    d1[yy][x] = (3, 6, 0xf)[int(hash01(x, y, 3) * 3)]
    d2 = [[T] * W for _ in range(H)]
    for y in range(H):
        for x in range(W):
            if k2[y][x] != T and hash01(x, y, 4) < 0.07:
                yy = y - 6 - int(hash01(x, y, 5) * 8)
                if 0 <= yy < H:
                    d2[yy][x] = (3, 6, 0xf)[int(hash01(x, y, 6) * 3)]
    return [k1, k2, d1, d2]


# ------------------------------------------------------------------ montage
def build():
    right_idle = idle('side')
    right_walk = walk('side')
    anims = [
        ("idle_down", idle('front'), 4),
        ("idle_up", idle('back'), 4),
        ("idle_left", [mirror(g) for g in right_idle], 4),
        ("idle_right", right_idle, 4),
        ("walk_down", walk('front'), 10),
        ("walk_up", walk('back'), 10),
        ("walk_left", [mirror(g) for g in right_walk], 10),
        ("walk_right", right_walk, 10),
        ("attack_down", attack('front'), 12),
        ("attack_up", attack('back'), 12),
        ("attack_side", attack('side'), 12),
        ("hurt", hurt(), 8),
        ("death", death(), 6),
    ]
    cols = 6
    sheet = Image.new("RGBA", (W * cols, H * len(anims)), (0, 0, 0, 0))
    meta = {"image": "tiziri_spritesheet.png", "frameWidth": W, "frameHeight": H,
            "pivot": {"x": 16, "y": 46, "note": "pixels depuis le haut-gauche de la frame, aux pieds"},
            "pixelsPerUnit": 16, "animations": []}
    for r, (name, frames, fps) in enumerate(anims):
        rects = []
        for c, g in enumerate(frames):
            sheet.alpha_composite(render(g), (c * W, r * H))
            rects.append({"x": c * W, "y": r * H, "w": W, "h": H,
                          "unityRectY": sheet.height - (r + 1) * H})
        meta["animations"].append({"name": name, "row": r, "frames": len(frames), "fps": fps,
                                   "loop": name.startswith(("idle", "walk")), "rects": rects})
    sheet.save("tiziri_spritesheet.png")
    with open("tiziri_spritesheet.json", "w", encoding="utf-8") as fjs:
        json.dump(meta, fjs, ensure_ascii=False, indent=2)

    # aperçu annoté x4 sur fond sable
    S = 4
    F = "/usr/share/fonts/truetype/dejavu/"
    lab = ImageFont.truetype(F + "DejaVuSans-Bold.ttf", 16)
    ttl = ImageFont.truetype(F + "DejaVuSans-Bold.ttf", 22)
    lw, top = 190, 60
    prev = Image.new("RGBA", (lw + cols * (W * S + 8) + 16, top + len(anims) * (H * S + 8) + 16),
                     COL[0xa] + (255,))
    d = ImageDraw.Draw(prev)
    d.text((16, 18), "Tiziri - sprite sheet 32x48 (aperçu x4)", font=ttl, fill=COL[0])
    for r, (name, frames, fps) in enumerate(anims):
        y = top + r * (H * S + 8)
        d.text((16, y + H * S // 2 - 20), name, font=lab, fill=COL[0])
        d.text((16, y + H * S // 2 + 2), f"{len(frames)} frames, {fps} i/s", font=lab, fill=COL[7])
        for c, g in enumerate(frames):
            x = lw + c * (W * S + 8)
            d.rectangle([x - 1, y - 1, x + W * S, y + H * S], outline=COL[9])
            prev.alpha_composite(render(g, S), (x, y))
    prev.save("tiziri_spritesheet_apercu.png")

    # GIF animé de contrôle : une ligne par direction, x4
    seqs = [a for a in anims]
    gifW = 7 * (W * S + 6)
    frames_gif = []
    for t in range(12):
        im = Image.new("RGB", (gifW, 2 * (H * S + 6)), COL[0xa])
        sel = [("idle_down", 0), ("walk_down", 1), ("walk_up", 2), ("walk_left", 3), ("walk_right", 4),
               ("attack_side", 5), ("death", 6), ("idle_right", 0), ("walk_right", 1), ("attack_down", 2),
               ("attack_up", 3), ("hurt", 4), ("idle_up", 5), ("idle_left", 6)]
        for k, (nm, slot) in enumerate(sel):
            fr = [a for a in anims if a[0] == nm][0][1]
            g = fr[t % len(fr)]
            row = 0 if k < 7 else 1
            im.paste(render(g, S, bg=COL[0xa] + (255,)).convert("RGB"),
                     (slot * (W * S + 6), row * (H * S + 6)))
        frames_gif.append(im)
    frames_gif[0].save("tiziri_apercu.gif", save_all=True, append_images=frames_gif[1:],
                       duration=110, loop=0, disposal=2)
    return anims


if __name__ == "__main__":
    a = build()
    used = set()
    for _, frames, _ in a:
        for g in frames:
            for row in g:
                used.update(c for c in row if c != T)
    print("frames :", sum(len(f) for _, f, _ in a), "| couleurs utilisées :", len(used), sorted(used))

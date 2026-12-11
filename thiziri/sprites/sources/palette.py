"""Palette Tiziri : vérifications + exports (PNG, GPL, HEX)."""
from PIL import Image, ImageDraw, ImageFont

PAL = [
    # (index, nom, hex, rampe)
    (0,  "Nuit d'Atlas",        "1A1423", "Indigo"),
    (1,  "Indigo profond",      "2E2A4F", "Indigo"),
    (2,  "Indigo tagelmust",    "3B4A8C", "Indigo"),
    (3,  "Ciel de Tiziri",      "6F8FCF", "Indigo"),
    (4,  "Turquoise profond",   "1F6F6B", "Turquoise"),
    (5,  "Turquoise oasis",     "2FA79A", "Turquoise"),
    (6,  "Écume d'oasis",       "93E3CF", "Turquoise"),
    (7,  "Terre brûlée",        "4A2620", "Terre"),
    (8,  "Terre cuite",         "8A4B2E", "Terre"),
    (9,  "Ocre du pisé",        "C27A45", "Terre"),
    (10, "Sable d'ocre",        "E3AE6E", "Terre"),
    (11, "Garance sombre",      "6E1A2A", "Garance"),
    (12, "Rouge garance",       "B8333A", "Garance"),
    (13, "Or amazigh",          "DDA63A", "Or"),
    (14, "Pierre de l'Atlas",   "7D6B5D", "Neutre"),
    (15, "Blanc djellaba",      "F2E9D8", "Neutre"),
]

def rgb(h):
    return tuple(int(h[i:i+2], 16) for i in (0, 2, 4))

def lum(h):
    def c(v):
        v /= 255
        return v / 12.92 if v <= 0.03928 else ((v + 0.055) / 1.055) ** 2.4
    r, g, b = (c(v) for v in rgb(h))
    return 0.2126 * r + 0.7152 * g + 0.0722 * b

def ratio(a, b):
    la, lb = sorted([lum(a), lum(b)], reverse=True)
    return (la + 0.05) / (lb + 0.05)

if __name__ == "__main__":
    import colorsys
    for i, n, h, r in PAL:
        hh, ll, ss = colorsys.rgb_to_hls(*(v / 255 for v in rgb(h)))
        print(f"{i:2d} #{h} {n:20s} {r:9s} L*={lum(h):.3f} hue={hh*360:5.0f} sat={ss:.2f}")
    print()
    pairs = [("F2E9D8", "1A1423", "texte dialogue"), ("DDA63A", "1A1423", "or sur nuit"),
             ("F2E9D8", "3B4A8C", "blanc sur indigo"), ("1A1423", "C27A45", "nuit sur ocre"),
             ("B8333A", "C27A45", "garance sur ocre"), ("2FA79A", "C27A45", "turquoise sur ocre"),
             ("1A1423", "2E2A4F", "contour sur ombre indigo")]
    for a, b, t in pairs:
        print(f"{t:28s} #{a}/#{b} = {ratio(a, b):.2f}:1")
    # distance mini entre deux couleurs (eviter les doublons visuels)
    import itertools, math
    d = min((math.dist(rgb(a[2]), rgb(b[2])), a[1], b[1]) for a, b in itertools.combinations(PAL, 2))
    print("\nDistance RVB minimale :", round(d[0], 1), d[1], "/", d[2])

    # --- Exports ---
    with open("tiziri_palette.gpl", "w", encoding="utf-8") as f:
        f.write("GIMP Palette\nName: Tiziri - Echos du Tamazgha\nColumns: 4\n#\n")
        for i, n, h, r in PAL:
            R, G, B = rgb(h)
            f.write(f"{R:3d} {G:3d} {B:3d}\t{i:02d} {n}\n")
    with open("tiziri_palette.hex", "w") as f:
        f.write("\n".join(h.lower() for _, _, h, _ in PAL) + "\n")
    # palette brute 16x1 (pour LUT / Aseprite)
    strip = Image.new("RGB", (16, 1))
    for i, _, h, _ in PAL:
        strip.putpixel((i, 0), rgb(h))
    strip.save("tiziri_palette_16x1.png")

    # --- Planche visuelle ---
    F = "/usr/share/fonts/truetype/dejavu/"
    big = ImageFont.truetype(F + "DejaVuSans-Bold.ttf", 22)
    mid = ImageFont.truetype(F + "DejaVuSans-Bold.ttf", 15)
    small = ImageFont.truetype(F + "DejaVuSansMono.ttf", 14)
    lab = ImageFont.truetype(F + "DejaVuSans.ttf", 13)
    ramps = [("Indigo (ombres, nuit, tagelmust)", [0, 1, 2, 3]),
             ("Turquoise (eau, oasis, végétation)", [4, 5, 6]),
             ("Terre (pisé, sable, roche chaude)", [7, 8, 9, 10, 15]),
             ("Garance + Or (tapis, bijoux, accents)", [11, 12, 13]),
             ("Neutre (pierre, neige ombrée)", [14])]
    sw, sh, gap, left = 150, 96, 12, 24
    W = left * 2 + 5 * sw + 4 * gap
    H = 70 + len(ramps) * (sh + 70) + 10
    img = Image.new("RGB", (W, H), rgb("F2E9D8"))
    d = ImageDraw.Draw(img)
    d.text((left, 20), "Tiziri : Échos du Tamazgha - palette maîtresse (16 couleurs)", font=big, fill=rgb("1A1423"))
    y = 70
    for title, idx in ramps:
        d.text((left, y), title, font=mid, fill=rgb("1A1423"))
        y += 26
        for k, i in enumerate(idx):
            _, n, h, _ = PAL[i]
            x = left + k * (sw + gap)
            d.rectangle([x, y, x + sw, y + sh], fill=rgb(h), outline=rgb("1A1423"), width=2)
            tc = rgb("F2E9D8") if lum(h) < 0.25 else rgb("1A1423")
            d.text((x + 8, y + 8), f"{i:02d}", font=mid, fill=tc)
            d.text((x + 8, y + sh - 24), f"#{h}", font=small, fill=tc)
            d.text((x, y + sh + 6), n, font=lab, fill=rgb("1A1423"))
            if k < len(idx) - 1:
                pass
        y += sh + 44
    img.save("tiziri_palette.png")
    print("exports ok", img.size)

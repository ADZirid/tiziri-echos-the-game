# Dossier des vidéos

## Fichiers présents

| Fichier | Origine | Utilisé par |
|---|---|---|
| `gameplay-slideshow.mp4` | **Slideshow de 6 vraies captures du jeu** (36 s, 1280×720, ~2,8 Mo) — généré par ffmpeg | `index.html` → section Gameplay |
| `trailer.mp4`, `gameplay.mp4`, `boss-fight.mp4`, `exploration-ksar.mp4`, `boss-aicha.mp4`, `puzzle-tifinagh.mp4`, `traversee-desert.mp4` | **Illustrations animées générées par script (Pillow + ffmpeg), PAS du vrai gameplay** — 6 à 10 s chacune | pages internes uniquement |

> ⚠️ **Honnêteté** : seules les captures de `assets/screenshots/` et le
> slideshow sont issues du jeu réel. Les anciens clips ne doivent pas être
> présentés comme du gameplay authentique : remplacez-les par de vraies
> vidéos avant toute communication.

## Remplacement par une vraie vidéo (1-2 min)

1. Monter la vidéo (intro 10 s, village 20 s, combat 20 s, puzzle Tifinagh
   20 s, boss 30 s, fin 20 s → 1 min 40).
2. Encoder (FFmpeg, H.264 + yuv420p, sans son ou AAC léger) :

```bash
ffmpeg -i source.mov -c:v libx264 -crf 26 -preset slow -pix_fmt yuv420p \
       -an -movflags +faststart -vf scale=1280:-2 gameplay-reel.mp4
```

3. Déposer le fichier ici, puis changer le `<source>` de la figure
   `.video-frame` dans `index.html` **et** la légende FR/EN
   (`data-i18n="gp.videoCaption"` dans `index.html` + `js/i18n.js`).

## Conseils d'encodage

- Résolution cible : 1280×720 (ou 1920×1080 pour la bande-annonce).
- Poids cible : < 5 Mo pour une vidéo d'une minute (CRF 26-28).
- `+faststart` obligatoire pour la lecture en streaming.
- Toujours un `poster` (image WebP/JPG) pour le premier affichage.

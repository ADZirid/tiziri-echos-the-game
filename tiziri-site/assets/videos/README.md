# Dossier des vidéos

## Vidéo de gameplay utilisée par le site

| Fichier | Origine | Utilisé par |
|---|---|---|
| `gameplay-recording.mp4` | Captation continue de la build Windows, 18 s, 1280×720, 30 fps, sans son. Tiziri se déplace et affronte des ennemis. | `index.html` et `pages/gameplay.html` |
| `../images/gameplay-poster.webp` | Image extraite de la captation à 7 s | Affiche des lecteurs vidéo |

Les autres clips (`trailer.mp4`, `gameplay.mp4`, `boss-fight.mp4`,
`exploration-ksar.mp4`, `boss-aicha.mp4`, `puzzle-tifinagh.mp4` et
`traversee-desert.mp4`) sont des animations illustratives générées par script,
pas des captures de gameplay. Ils ne sont plus proposés comme vidéos de jeu
sur les pages du site.

## Remplacer la captation

Utiliser une nouvelle capture continue du jeu, encoder en H.264 avec `yuv420p`
et `+faststart`, puis mettre à jour les éléments `<source>` et les affiches
(`poster`) dans `index.html` et `pages/gameplay.html`. La légende française et
anglaise se trouve dans `js/i18n.js` (`gp.videoCaption`).

```bash
ffmpeg -i source.mp4 -an -c:v libx264 -crf 26 -preset slow \
       -pix_fmt yuv420p -movflags +faststart gameplay-recording.mp4
```

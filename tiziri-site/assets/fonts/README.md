# Dossier des polices

Les polices sont actuellement chargées depuis Google Fonts (CDN) dans le
`<head>` de chaque page :

- **Montserrat** → titres (`--f-titre`)
- **Open Sans** → corps de texte (`--f-corps`)
- **Press Start 2P** → éléments rétro / Tifinagh (`--f-pixel`)

## Héberger les polices en local (recommandé pour la production)

1. Téléchargez les `.woff2` depuis [google.com/fonts](https://fonts.google.com).
2. Placez-les dans ce dossier.
3. Remplacez le lien CDN par :

```css
@font-face {
  font-family: 'Montserrat';
  font-style: normal;
  font-weight: 700;
  font-display: swap;
  src: url('../assets/fonts/Montserrat-Bold.woff2') format('woff2');
}
```

## Police Tifinagh

Pour un rendu natif des caractères ⵜⴰⵎⴰⵣⵉⵖⵜ, ajoutez une police dédiée :

- **Noto Sans Tifinagh** (Google Fonts, gratuite) :
  `https://fonts.googleapis.com/css2?family=Noto+Sans+Tifinagh`

```css
:root { --f-tifinagh: 'Noto Sans Tifinagh', sans-serif; }
```

# Tiziri : Échos du Tamazgha — site vitrine

Site statique du jeu **Tiziri : Échos du Tamazgha**, une aventure 2D en vue de
dessus et en pixel art inspirée de la culture amazighe. La page d’accueil
présente le gameplay, l’univers, l’avancement du jeu et une préversion Windows,
téléchargeable directement depuis le bouton principal. La page de téléchargement
explique aussi comment lancer la build après extraction. Le site ne propose
aucun formulaire de contact, de newsletter ou de demande de données. Le contenu
principal de l’accueil est proposé en français et en anglais ; les pages
internes sont en français.

La page d’accueil est réalisée en HTML, CSS et JavaScript sans étape de build.
Elle utilise du JavaScript natif ; Google Fonts fournit les polices. Les pages
internes sont des HTML distincts avec leurs mises en page dédiées et partagent
les styles de `css/main.css`. Certaines chargent aussi GSAP et Three.js depuis
des CDN.

Les images de la galerie sont des captures du jeu (`assets/screenshots/`). Les
visuels `assets/images/mood-*.webp` sont des recadrages de captures de la
préversion Windows et montrent Tiziri, la protagoniste jouable. La vidéo
`assets/videos/gameplay-recording.mp4` est une captation continue de la build
Windows (18 s, 1280×720, 30 fps, sans son), pas un diaporama.

## Structure

```text
tiziri-site/
├── index.html              # Page d’accueil et sections de présentation
├── pages/                  # Gameplay, téléchargement, à-propos et pages légales
├── css/                    # Styles de la page et des pages internes
├── js/                     # Traductions, navigation, galerie et interactions
├── assets/
│   ├── downloads/          # Archive de la préversion Windows
│   ├── screenshots/        # Captures optimisées pour le site
│   ├── captures/           # Captures source
│   ├── images/             # Illustrations et éléments graphiques du site
│   └── videos/             # Captation de gameplay et anciens clips illustratifs
├── robots.txt / sitemap.xml
└── check-links.js          # Vérification des liens locaux des pages HTML
```

Les pages internes utilisent aussi `css/animations.css` et
`css/responsive.css` ; la plupart chargent `js/main.js`, `js/animations.js` et
`js/background-3d.js`. Le fichier `js/video-player.js` est présent, mais n’est
référencé par aucune page HTML. Les scripts `gen-*.js` et `gen-*.py` servent
au traitement ou à la génération de médias ; ils ne sont pas requis pour
servir le site.

## Lancer et vérifier en local

Depuis la racine du dépôt :

```bash
cd tiziri-site
python -m http.server 8000
```

Ouvrir ensuite <http://localhost:8000>. Aucune installation de dépendances ni
commande de build n’est nécessaire. `index.html` peut aussi être ouvert
directement, mais un serveur local est préférable pour tester les médias.

Pour vérifier les liens locaux des pages HTML :

```bash
node check-links.js
```

## Publication gratuite sur GitHub Pages

Le dépôt public utilise une action GitHub Pages définie dans
`.github/workflows/deploy-pages.yml`. À chaque mise à jour de `master`, elle
publie le contenu de `tiziri-site/` sans compilation. GitHub Pages est configuré
pour utiliser **GitHub Actions**. Après une exécution réussie, le site de projet est accessible à
`https://adzirid.github.io/tiziri-echos-the-game/`.

La préversion Windows se trouve dans `assets/downloads/` et son bouton de
téléchargement sert directement l’archive depuis le site publié. Le dépôt
contient également le projet Unity dans `thiziri/TiziriUnity/`.

## Langues, thème et accessibilité

La page d’accueil contient les textes français dans `index.html` et les
traductions dans `js/i18n.js`. Son sélecteur propose FR et EN ; la langue est
d’abord lue dans `localStorage["tiziri-lang"]`, puis détectée avec
`navigator.language` (français par défaut). Les clés référencées par le HTML
doivent exister dans les dictionnaires concernés ; ne pas supposer qu’un
contrôle automatique des traductions est fourni. Les pages internes n’affichent
pas de sélecteur de langue.

Attributs de traduction employés : `data-i18n`, `data-i18n-html`,
`data-i18n-alt`, `data-i18n-ph` et `data-i18n-aria`. Les noms propres amazighs
restent inchangés entre les langues.

La palette de base dans `css/page.css` utilise l’ocre `#D4A574`, l’indigo
`#2E4A7B`, la garance `#C8464C` et l’or `#D4AF37`. La page d’accueil active le
thème sombre (`data-theme="dark"`), qui remplace notamment le fond par
`#101216`, le texte par `#F5F2E8`, l’indigo par `#8EABD6` et la garance par
`#E8797E`. `css/main.css` reprend cette palette sombre pour les pages internes.
Inter est utilisé pour les titres et le corps du texte. Le CTA de téléchargement
reprend le fond sombre, les particules dorées, le bouton or et la bande tifinagh
des pages Gameplay.

La page d’accueil inclut un lien d’évitement, des états de focus visibles, des
attributs ARIA et une lightbox navigable au clavier (Échap, flèches gauche et
droite). Le parallax et les animations d’apparition tiennent compte de
`prefers-reduced-motion`. Les captures de la galerie sont chargées à la demande
et utilisent le format WebP. Ces fonctionnalités ne remplacent pas un audit
d’accessibilité ou de performance.

## Modifier le contenu

| Modification | Fichiers concernés |
|---|---|
| Texte français de la page d’accueil | `index.html` |
| Traduction et libellés accessibles | `js/i18n.js` |
| Palette, typographie et styles de la page d’accueil | `css/page.css` |
| Pages de contenu et pages légales | `pages/` |
| Domaine, référencement et robots | `index.html`, `robots.txt`, `sitemap.xml` |
| Galerie de captures | `index.html`, `assets/screenshots/`, `js/i18n.js` |
| Vidéo de gameplay et sa légende | `index.html`, `assets/videos/`, `js/i18n.js` |
| Statut et feuille de route affichés | `index.html`, `js/i18n.js` |

### Ajouter une capture

1. Conserver la capture source dans `assets/captures/`. Les sources existantes
   n’ont pas toutes les mêmes dimensions.
2. Recadrer sans déformer et exporter une version WebP de 800 × 450 dans
   `assets/screenshots/` (objectif de taille : moins de 500 Ko).
   Avec Pillow, l’image peut être recadrée et convertie ainsi :

   ```python
   from PIL import Image, ImageOps

   source = Image.open("assets/captures/ma-capture.png").convert("RGB")
   galerie = ImageOps.fit(source, (800, 450), method=Image.Resampling.LANCZOS)
   galerie.save("assets/screenshots/ma-capture.webp", "WEBP", quality=80, method=6)
   ```

3. Ajouter une `<figure class="gallery__item">` dans la galerie de
   `index.html`, avec un déclencheur `.gallery__trigger` et son `data-full`.
   L’image doit avoir un `alt` français et `data-i18n-alt`; la légende doit
   référencer une clé `data-i18n`.
4. Ajouter ou vérifier les clés correspondantes dans `js/i18n.js` en français
   et en anglais, pour la légende et le texte alternatif. Le vérificateur de
   liens ne contrôle pas les clés de traduction.
5. Lancer `node check-links.js`, puis vérifier la galerie dans un navigateur.

### Remplacer la vidéo de gameplay

Les pages d’accueil et Gameplay utilisent `assets/videos/gameplay-recording.mp4`,
une captation directe et continue de la préversion Windows. La vidéo doit rester
une véritable capture du jeu, et non un montage d’images fixes ou une animation
illustrative. Pour la remplacer, déposer une nouvelle capture dans
`assets/videos/`, mettre à jour les éléments `<source>` et leurs affiches
(`poster`) dans `index.html` et `pages/gameplay.html`, puis modifier la clé
`gp.videoCaption` dans `js/i18n.js` en français et en anglais.

## État et vérifications avant publication

- Le jeu est en développement. La préversion Windows n’est pas une version
  finale ; le parcours complet et la compatibilité sur toutes les machines ne
  sont pas validés.
- L’archive proposée est `assets/downloads/Tiziri-Windows-20261211.zip`.
  SHA-256 : `7EA51429A136703BEF32CBFAF9613010D937921785C4B3CD973AF75FCC6C9585`.
- Les pages « À propos » et « Gameplay » ont été limitées aux informations de
  projet vérifiables ici ; les noms, chiffres, partenaires et fonctionnalités
  non confirmés ne doivent pas être réintroduits sans validation.
- L’URL publique GitHub Pages est `https://adzirid.github.io/tiziri-echos-the-game/`.
  `robots.txt` et `sitemap.xml` utilisent cette URL ; aucun domaine personnalisé
  n’est configuré.
- Aucune coordonnée directe ni aucun formulaire de contact n’est configuré ;
  la section Contact conserve seulement le lien vers le dépôt GitHub public du
  jeu. Le site ne propose pas de formulaire opérationnel de newsletter ou de
  demande relative aux données.
- Les mentions légales, l’avis de confidentialité et la page sur les demandes
  relatives aux données sont des documents provisoires. L’éditeur, ses
  coordonnées, l’hébergeur, les traitements réels et les modalités de contact
  restent à confirmer avant production. Les services tiers chargés par les pages
  doivent aussi être évalués.
- Le premier déploiement doit réussir avant que le site soit publiquement
  accessible. Aucun domaine personnalisé n’est requis.

Les coordonnées de contact et formulaires restent absents tant qu’ils ne sont
pas fournis et opérationnels. Les documents légaux sont provisoires et ne doivent
pas être présentés comme définitifs. Vérifier les traitements réels, l’hébergeur
et les services tiers avant de les finaliser. Vérifier ensuite les traductions,
les liens locaux et le rendu sur plusieurs tailles d’écran (les styles prévoient
notamment des seuils autour de 400, 767, 1023 et 1440 px). Tester aussi la
navigation clavier et le réglage de réduction des animations ; ne pas annoncer
un score Lighthouse ou un niveau de contraste sans audit réel.

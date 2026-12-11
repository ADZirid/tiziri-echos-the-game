# Tiziri : Échos du Tamazgha — Site vitrine

Site vitrine **one-page**, bilingue **FR / EN**, pour le jeu vidéo
*Tiziri : Échos du Tamazgha* (jeu d'aventure pixel art HD-2D, culture amazighe).

> Stack : **HTML5 sémantique + CSS3 + JavaScript vanilla**, sans dépendance
> externe (hors Google Fonts). Statique : aucun outil de build.

**Principe du site : honnêteté totale.** Le jeu est en développement actif.
Une build de test Windows 64 bits est proposée dans `assets/downloads/` ; elle
n'est pas la version finale et le parcours complet n'est pas encore validé.
Les images de la galerie sont de **vraies captures du jeu** ; les seules
illustrations sont signalées comme telles.

---

## 1. Lancer en local

```bash
# Depuis ce dossier (tiziri-site/)
npx serve .          # puis http://localhost:3000
# ou
python -m http.server 8000
```

Aucune build : `index.html` fonctionne aussi en double-clic (la vidéo et le
lazy loading sont meilleurs via un serveur).

---

## 2. Structure du projet

```
tiziri-site/
├── index.html               # ONE-PAGE : header, hero, gameplay, univers,
│                            #   développement, téléchargement, contact, footer
├── robots.txt / sitemap.xml # SEO
├── check-links.js           # Vérificateur de liens locaux (node check-links.js)
├── css/
│   └── page.css             # Design system de la one-page (palette du brief,
│                            #   breakpoints 320/768/1024/1440, lightbox…)
├── js/
│   ├── i18n.js              # Traductions FR/EN (objet `translations`) + switch
│   └── page.js              # Menu, parallax, reveal, lightbox, formulaires
├── pages/                   # Pages internes (légales + à-propos + gameplay)
│   ├── mentions-legales.html
│   ├── confidentialite.html
│   ├── rgpd.html
│   ├── about.html
│   ├── gameplay.html
│   └── telechargement.html  # Build Windows de test + empreinte SHA-256
├── assets/
│   ├── downloads/
│   │   └── Tiziri-Windows-20261211.zip  # Build de test (Windows 64 bits)
│   ├── screenshots/         # ★ VRAIES captures du jeu, WebP 800×450 (galerie)
│   │   ├── titre.webp  village.webp  oasis.webp
│   │   ├── desert.webp  estran.webp  cratere.webp
│   ├── captures/            # Captures brutes PNG 1600×900 (source des WebP)
│   ├── images/              # Favicon, og-cover, illustrations d'ambiance
│   └── videos/
│       └── gameplay-slideshow.mp4   # Slideshow 36 s à partir des captures
└── README.md                # Ce fichier
```

Les fichiers `css/main.css`, `css/animations.css`, `css/responsive.css`,
`js/main.js`, `js/animations.js`, `js/video-player.js`, `js/background-3d.js`
et les scripts `gen-*.py/js` sont conservés pour les **pages internes** et la
régénération des anciens placeholders. La one-page n'utilise que
`css/page.css` + `js/i18n.js` + `js/page.js`.

---

## 3. Personnalisation

### Couleurs et typographie — `css/page.css` (variables `:root`)

```css
--c-ocre:    #D4A574;   /* Ocre     */
--c-indigo:  #2E4A7B;   /* Indigo   */
--c-garance: #C8464C;   /* Garance  */
--c-or:      #D4AF37;   /* Or       */
--c-fond:    #F5F5DC;   /* Fond     */
--c-texte:   #1A1A1A;   /* Texte    */
--f-titre:   "Playfair Display";   /* titres  */
--f-corps:   "Inter";              /* corps   */
```

### Textes

- **FR** : directement dans `index.html` (attributs `data-i18n` = clé).
- **EN** : uniquement dans `js/i18n.js`, section `en`.
- Ne jamais éditer un texte côté HTML sans vérifier la clé correspondante
  dans les deux langues (voir `## 5. Traductions`).

### Statut / honnêteté

- Statut du projet : `data-i18n="status.badge"` (hero) et
  `data-i18n="dev.statusText"` (section Développement).
- Le lien de téléchargement pointe vers
  `assets/downloads/Tiziri-Windows-20261211.zip`, inclus dans ce dossier statique.
- Cette archive est une préversion, pas une version finale. Vérifier son SHA-256
  (`7EA51429A136703BEF32CBFAF9613010D937921785C4B3CD973AF75FCC6C9585`)
  après toute copie ou régénération.
- Une présence dans les fichiers du dépôt ne signifie pas que le site est en
  ligne : la publication et la destination d'hébergement restent à configurer.

---

## 4. Guide d'intégration des captures et de la vidéo

### Nouvelles captures d'écran

1. Capturer le jeu en **1600×900** (zone client, DPI awareness).
2. Placer le PNG dans `assets/captures/`.
3. Convertir en **WebP 800×450 ≤ 500 Ko** (Pillow) :

```python
from PIL import Image
im = Image.open("assets/captures/ma-capture.png").convert("RGB")
im = im.resize((800, 450), Image.LANCZOS)
im.save("assets/screenshots/mon-nom.webp", "WEBP", quality=80, method=6)
```

4. Ajouter une `<figure class="gallery__item">` dans `index.html`
   (section Gameplay) avec :
   - `src` + `data-full` = chemin du WebP,
   - `alt` **et** `data-i18n-alt` (FR dans le HTML, EN dans i18n.js),
   - `<figcaption data-i18n="cap.xxx">` + clé FR **et** EN.
5. Vérifier : `node check-links.js` et la cohérence des clés (voir §5).

### Vidéo

- La one-page affiche `assets/videos/gameplay-slideshow.mp4`
  (slideshow **honhête** : 6 captures réelles, 36 s, 1280×720, ~2,8 Mo).
- **Remplacer par une vraie vidéo** (bande-annonce 1-2 min) :
  déposer le fichier dans `assets/videos/` puis changer le `<source>` et la
  légende `data-i18n="gp.videoCaption"` (FR + EN).
- Tant que la vidéo n'est pas prête, ne rien promettre de plus que le
  slideshow : pas de faux « trailer ».

---

## 5. Traductions (FR / EN)

Tout est dans **`js/i18n.js`** :

- `translations.fr` et `translations.en` : 113 clés chacun, en miroir.
- Sélecteur **FR | EN** dans le header **et** le pied de page.
- Langue détectée via `navigator.language`, mémorisée dans
  `localStorage["tiziri-lang"]`.
- Les noms propres amazighs (Tiziri, Targa n'Tziri, Ahaggar, Tifinagh,
  Tamazgha…) **restent identiques** en anglais.
- Balisage : `data-i18n` (texte), `data-i18n-html` (avec `<strong>`),
  `data-i18n-alt`, `data-i18n-ph` (placeholder), `data-i18n-aria`.

**Contrôle rapide** (cohérence HTML ↔ FR ↔ EN) : le script de contrôle
utilise régulièrement `data-i18n*` de `index.html` et compare aux deux
dictionnaires ; toute clé manquante ou orpheline doit être corrigée avant
mise en ligne.

---

## 6. Accessibilité & performance (conformes au brief)

- Lien d'évitement, `:focus-visible`, ARIA (`aria-expanded`, `aria-pressed`,
  `aria-live`, `role="dialog"`), lightbox clavier (Échap / ← / →).
- Contraste AA : texte `#1A1A1A` sur `#F5F5DC`, blanc sur indigo/garance.
- `prefers-reduced-motion` : parallax, reveal et pulsations désactivés.
- Perf : 0 librairie JS externe (ancien GSAP/Three retiré), scripts `defer`,
  images `loading="lazy"` + WebP, polices via `preconnect`.
- Cible Lighthouse : > 90 (audit à refaire après déploiement réel).

---

## 7. Checklist avant mise en ligne

- [ ] Remplacer `tiziri-game.example.com` par le domaine réel
      (`index.html` : canonical, og:url, Schema.org ; `robots.txt`,
      `sitemap.xml`).
- [ ] Remplacer `contact@tiziri-game.example.com` par l'adresse réelle
      (`index.html` section Contact + `js/page.js` (mailto) + `js/i18n.js`
      (messages)).
- [ ] Connecter la newsletter à un backend réel (aujourd'hui le formulaire
      **dit honnêtement** qu'il n'est pas branché).
- [ ] Brancher le formulaire de contact sur un service d'envoi réel
      (aujourd'hui : ouverture du logiciel de messagerie via `mailto:`).
- [ ] Compléter les pages légales (SIRET/éditeur, hébergeur, DPO réels).
- [ ] Ajouter les vrais liens réseaux sociaux (section Contact, aujourd'hui
      annoncés « en cours de création »).
- [ ] Harmoniser les pages internes avec la nouvelle charte
      (`css/page.css`) — elles utilisent encore l'ancien `main.css`.
- [ ] Mettre à jour les pages `about.html` / `gameplay.html` (contenus
      d'exemple : équipe, timeline) pour refléter la réalité du projet.
- [ ] Remplacer le slideshow par la bande-annonce quand elle existe.
- [ ] Minifier `css/page.css`, `js/i18n.js`, `js/page.js` pour la production
      (`npx csso-cli css/page.css -o css/page.min.css`, `npx terser js/*.js -c -m`).
- [ ] Tests : 320 / 768 / 1024 / 1440 px, clavier seul, NVDA/VoiceOver,
      Lighthouse > 90, `node check-links.js` = 0 lien cassé.
- [ ] Vérifier `sitemap.xml` (lastmod) avant chaque déploiement.

---

## 8. Mise à jour du contenu (tâches courantes)

| Quoi | Où |
|---|---|
| Texte FR d'une section | `index.html` (attribut `data-i18n`) |
| Texte EN correspondant | `js/i18n.js` → `en` |
| Ajouter une capture | §4 de ce fichier |
| Changer la vidéo | `<source>` de la figure `.video-frame` + légende FR/EN |
| Statut du projet / roadmap | `index.html` section Développement (`dev.ph*`, `dev.st*`) |
| Couleurs / typo | `css/page.css` → `:root` |
| Pages légales | `pages/mentions-legales.html`, `confidentialite.html`, `rgpd.html` |
| Liens du site (SEO) | `sitemap.xml`, `robots.txt`, canonical/og:url |

Après chaque modification : `node check-links.js` + contrôle des clés
d' traduction + test visuel en local.

---

## 9. Déploiement

Statique pur — compatible **GitHub Pages / Netlify / Vercel** :

```bash
# Netlify (glisser-déposer le dossier sur app.netlify.com/drop, ou) :
netlify deploy --prod --dir .

# GitHub Pages : pousser le dossier puis activer Pages (branche main)
```

---

© 2026 Tiziri : Échos du Tamazgha. Tous droits réservés.

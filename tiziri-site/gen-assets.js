/* Générateur de placeholders SVG pour le site Tiziri
   Usage : node gen-assets.js   (dans le dossier tiziri-site) */
const fs = require('fs');
const path = require('path');

const OUT = path.join(__dirname, 'assets', 'images');
fs.mkdirSync(OUT, { recursive: true });

/* Motif géométrique berbère (losanges + triangles) réutilisable */
function amazighPattern(opacity = 0.14, color = '#D4AF37') {
  return `
  <defs>
    <pattern id="amazigh" width="60" height="60" patternUnits="userSpaceOnUse">
      <g fill="none" stroke="${color}" stroke-opacity="${opacity}" stroke-width="1.5">
        <path d="M30 6 L54 30 L30 54 L6 30 Z"/>
        <path d="M30 18 L42 30 L30 42 L18 30 Z"/>
        <path d="M0 0 L10 10 M60 0 L50 10 M0 60 L10 50 M60 60 L50 50"/>
      </g>
    </pattern>
  </defs>`;
}

/* ---------------------------------------------------------- SPRITE DE TIZIRI
   Même personnage que dans le jeu (gen-video.py) :
   longue tresse, cape terracotta, tunique ocre brodée de losanges,
   ceinture indigo, amulette dorée, bottes de cuir.
   Grille 16 x 19, dessinée case par case en SVG.                     */
const TIZIRI_PAL = {
  o: '#17140E', // contour / cuir sombre
  h: '#241A14', // cheveux
  H: '#3A2A1E', // reflet cheveux
  s: '#E3B183', // peau
  S: '#C08B5E', // peau (ombre)
  t: '#C89B6B', // tunique ocre
  T: '#9A7048', // tunique (ombre)
  n: '#2E4A7B', // ceinture indigo
  g: '#D4AF37', // or
  w: '#C9C4B0', // acier (khopesh)
  b: '#5A3D24', // cuir / bottes
  c: '#A85A3C', // cape
  C: '#7C3F2A'  // cape (plis)
};

const TIZIRI_BODY = [
  '.....hhhhhh.....',
  '....hhhhhhhh....',
  '....hhsssssh....',
  '....hhsosssh....',
  '....hhsssssh....',
  '.....hsssh......',
  '...ntttttttn...',
  '...nttggtttn...',
  '...ntttggtttn...',
  '...ntttttttn...',
  '...nnnnnnnnnn...',
  '...tttttttttt...',
  '...tgtgtgtgtt...',
  '....tttttttt....'
];

const TIZIRI_LEGS = [
  '.....bb..bb.....',
  '.....bb..bb.....',
  '.....bb..bb.....',
  '....bbb..bbb....',
  '....ooo..ooo....'
];

const TIZIRI_W = 16;
const TIZIRI_H = 19;

/* Dessine Tiziri à la taille `scale` (1 case = 1 unité SVG).
   opts.shadow  : ajoute l'ombre portée au sol
   opts.flip    : retourne horizontalement (regarde à gauche)
   opts.khopesh : lève son khopesh (pose "combat")                      */
function tiziriSprite(x, y, scale, opts = {}) {
  const { shadow = true, flip = false, khopesh = false } = opts;
  const px = (c, r, fill, w = 1, h = 1) =>
    `<rect x="${c}" y="${r}" width="${w}" height="${h}" fill="${fill}"/>`;

  let body = '';

  // Ombre portée
  if (shadow) {
    body += `<ellipse cx="8" cy="19.4" rx="7" ry="1.5" fill="#000" fill-opacity="0.45"/>`;
  }

  // Cape (derrière, elle ondule) — colonnes 0..2
  for (let i = 0; i < 10; i++) {
    const row = 7 + i;
    const reach = 1 + Math.floor(i / 3);
    for (let c = Math.max(0, 3 - reach); c <= 2; c++) {
      body += px(c, row, i % 3 === 0 ? TIZIRI_PAL.C : TIZIRI_PAL.c);
    }
  }

  // Tresse derrière la nuque — colonnes 2..3
  for (let i = 0; i < 6; i++) {
    body += px(2, 1 + i, i % 2 ? TIZIRI_PAL.h : TIZIRI_PAL.H);
    body += px(3, 1 + i, TIZIRI_PAL.h);
  }

  // Corps + jambes
  const rows = TIZIRI_BODY.concat(TIZIRI_LEGS);
  rows.forEach((row, r) => {
    row.split('').forEach((ch, c) => {
      if (TIZIRI_PAL[ch]) body += px(c, r, TIZIRI_PAL[ch]);
    });
  });

  // Amulette dorée (léger halo)
  body += `<rect x="5" y="7" width="4" height="4" fill="${TIZIRI_PAL.g}" fill-opacity="0.35"/>`;
  body += px(6, 8, TIZIRI_PAL.g);

  // Khopesh en garde (pose combat)
  if (khopesh) {
    const blade = [
      [14, 3], [13, 4], [12, 5], [12, 6], [12, 7], [12, 8], [12, 9]
    ];
    blade.forEach(([c, r], i) => {
      body += px(c, r, i < 5 ? TIZIRI_PAL.w : (i === 5 ? TIZIRI_PAL.g : TIZIRI_PAL.b));
    });
    body += px(15, 3, '#FFFFFF'); // éclat de la lame
  }

  const tx = flip ? x + TIZIRI_W * scale : x;
  const sx = flip ? -scale : scale;
  return `<g transform="translate(${tx},${y}) scale(${sx},${scale})">${body}</g>`;
}

/* Scène générique */
function scene({ w = 960, h = 540, c1, c2, accent, label, sub, ground = 0.72, sprite = true, khopesh = false }) {
  const groundY = Math.round(h * ground);
  return `<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${h}" viewBox="0 0 ${w} ${h}" role="img" aria-label="${label}">
  <defs>
    <linearGradient id="sky" x1="0" y1="0" x2="0" y2="1">
      <stop offset="0%" stop-color="${c1}"/>
      <stop offset="100%" stop-color="${c2}"/>
    </linearGradient>
    <radialGradient id="glow" cx="50%" cy="45%" r="55%">
      <stop offset="0%" stop-color="${accent}" stop-opacity="0.45"/>
      <stop offset="100%" stop-color="${accent}" stop-opacity="0"/>
    </radialGradient>
    ${amazighPattern()}
  </defs>

  <rect width="${w}" height="${h}" fill="url(#sky)"/>
  <rect width="${w}" height="${h}" fill="url(#amazigh)"/>
  <rect width="${w}" height="${h}" fill="url(#glow)"/>

  <!-- Lignes de sol (strates) -->
  <g fill="#000" fill-opacity="0.25">
    <rect y="${groundY}" width="${w}" height="${h - groundY}"/>
  </g>
  <g stroke="${accent}" stroke-opacity="0.55" stroke-width="3">
    <line x1="0" y1="${groundY}" x2="${w}" y2="${groundY}"/>
  </g>

  <!-- Collines / architecture -->
  <g fill="#000" fill-opacity="0.35">
    <path d="M0 ${groundY} L${w * 0.18} ${groundY - 90} L${w * 0.34} ${groundY} Z"/>
    <path d="M${w * 0.6} ${groundY} L${w * 0.8} ${groundY - 120} L${w} ${groundY - 20} L${w} ${groundY} Z"/>
  </g>

  ${sprite ? tiziriSprite(Math.round(w * 0.45) - 48, groundY - 114, 6, { khopesh }) : ''}

  <!-- Bandeau titre -->
  <g>
    <rect x="0" y="${h - 64}" width="${w}" height="64" fill="#000" fill-opacity="0.55"/>
    <text x="24" y="${h - 36}" font-family="monospace" font-size="22" fill="#F5F5DC" letter-spacing="4">${label}</text>
    <text x="${w - 24}" y="${h - 36}" text-anchor="end" font-family="monospace" font-size="14" fill="${accent}" letter-spacing="3">${sub}</text>
  </g>
</svg>`;
}

/* ---------- Fichiers ---------- */
const files = {
  'favicon.svg': `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 48 48" width="48" height="48">
  <rect width="48" height="48" rx="10" fill="#1A1A1A"/>
  <path d="M24 4 L44 24 L24 44 L4 24 Z" fill="none" stroke="#D4AF37" stroke-width="2.5"/>
  <path d="M24 13 L35 24 L24 35 L13 24 Z" fill="#C89B6B"/>
  <circle cx="24" cy="24" r="4" fill="#1A1A1A"/>
</svg>`,

  'og-cover.svg': `<svg xmlns="http://www.w3.org/2000/svg" width="1200" height="630" viewBox="0 0 1200 630">
  ${amazighPattern(0.12)}
  <defs><linearGradient id="g" x1="0" y1="0" x2="1" y2="1">
    <stop offset="0%" stop-color="#1A1A1A"/><stop offset="60%" stop-color="#2E4A7B"/><stop offset="100%" stop-color="#1A1A1A"/>
  </linearGradient></defs>
  <rect width="1200" height="630" fill="url(#g)"/>
  <rect width="1200" height="630" fill="url(#amazigh)"/>
  <g transform="translate(600,250)">
    <path d="M0 -120 L120 0 L0 120 L-120 0 Z" fill="none" stroke="#D4AF37" stroke-width="6"/>
    <path d="M0 -60 L60 0 L0 60 L-60 0 Z" fill="#C89B6B"/>
    <circle r="16" fill="#1A1A1A"/>
  </g>
  <text x="600" y="460" text-anchor="middle" font-family="Montserrat,sans-serif" font-weight="900" font-size="110" fill="#F5F5DC" letter-spacing="24" style="text-shadow:0 0 30px #D4AF37">TIZIRI</text>
  <text x="600" y="520" text-anchor="middle" font-family="Montserrat,sans-serif" font-size="34" fill="#D4AF37" letter-spacing="14">ÉCHOS DU TAMAZGHA</text>
</svg>`,

  'hero-poster.svg': scene({
    w: 1600, h: 900, c1: '#2E4A7B', c2: '#1A1A1A', accent: '#D4AF37',
    label: 'TIZIRI — HERO POSTER', sub: 'PLACEHOLDER', ground: 0.78
  }),

  'screenshot-ksar.svg': scene({ c1: '#8A5A3B', c2: '#2A1E16', accent: '#D4AF37', label: 'CHAPITRE I — KSAR', sub: 'SCREENSHOT' }),
  'screenshot-grottes.svg': scene({ c1: '#2A3350', c2: '#0E1119', accent: '#C89B6B', label: 'CHAPITRE II — GROTTES', sub: 'SCREENSHOT' }),
  'screenshot-oasis.svg': scene({ c1: '#1F5E5A', c2: '#0E2321', accent: '#40E0D0', label: 'CHAPITRE III — OASIS', sub: 'SCREENSHOT' }),
  'screenshot-atlas.svg': scene({ c1: '#4A5B7B', c2: '#171C26', accent: '#F5F5DC', label: 'CHAPITRE IV — ATLAS', sub: 'SCREENSHOT' }),
  'screenshot-desert.svg': scene({ c1: '#C89B6B', c2: '#5A3D24', accent: '#D4AF37', label: 'CHAPITRE V — DÉSERT', sub: 'SCREENSHOT' }),
  'screenshot-puzzle.svg': scene({ c1: '#3A2E5A', c2: '#141021', accent: '#D4AF37', label: 'PUZZLE TIFINAGH', sub: 'SCREENSHOT', sprite: false }),
  'screenshot-boss.svg': scene({ c1: '#5A1F24', c2: '#1A0E10', accent: '#C8464C', label: 'BOSS — AÏCHA KANDICHA', sub: 'SCREENSHOT', khopesh: true }),
  'screenshot-cinematique.svg': scene({ c1: '#2E4A7B', c2: '#101828', accent: '#D4AF37', label: 'CINÉMATIQUE', sub: 'ARTWORK', sprite: false })
};

Object.entries(files).forEach(([name, content]) => {
  fs.writeFileSync(path.join(OUT, name), content.trim(), 'utf8');
  console.log('✓ assets/images/' + name);
});

console.log('\nTerminé — ' + Object.keys(files).length + ' fichiers SVG créés.');

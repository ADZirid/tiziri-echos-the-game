/* ============================================================
   TIZIRI — Traductions FR / EN
   ------------------------------------------------------------
   Objet `translations` : toutes les chaînes visibles de la page
   d'accueil, dans les deux langues. Clé = attribut data-i18n du
   HTML (ou data-i18n-alt / data-i18n-ph / data-i18n-aria).
   - Langue mémorisée dans localStorage ("tiziri-lang")
   - Détection automatique via navigator.language (fr par défaut)
   - Les noms propres amazighs (Tiziri, Targa n'Tziri, Ahaggar,
     Tifinagh…) sont conservés tels quels en anglais.
   ============================================================ */

const translations = {
  fr: {
    /* ---------- Accessibilité ---------- */
    'a11y.skip': 'Aller au contenu principal',
    'a11y.menu': 'Ouvrir le menu',
    'a11y.lang': 'Choix de la langue',
    'a11y.scroll': 'Défiler vers le bas',
    'a11y.lightbox': 'Agrandissement de l\'image',
    'a11y.close': 'Fermer',
    'a11y.prev': 'Image précédente',
    'a11y.next': 'Image suivante',

    /* ---------- Navigation ---------- */
    'nav.home': 'Accueil',
    'nav.gameplay': 'Gameplay',
    'nav.world': 'Univers',
    'nav.dev': 'Développement',
    'nav.contact': 'Contact',

    /* ---------- Hero ---------- */
    'hero.subtitle': 'Échos du Tamazgha',
    'hero.tagline': 'Jeu d’aventure 2D en vue de dessus et en pixel art, inspiré de la culture amazighe',
    'status.badge': 'En développement actif',
    'hero.ctaDownload': 'Télécharger la préversion Windows',
    'hero.ctaVideo': 'Voir le gameplay',
    'hero.downloadNote': 'Windows 64 bits · Préversion de test · ZIP, 44,2 Mio',

    /* ---------- Gameplay ---------- */
    'gp.eyebrow': 'Gameplay',
    'gp.title': 'Le jeu en mouvement',
    'gp.desc': 'Le projet mêle exploration, combats, dialogues, quêtes, énigmes et affrontements de boss dans un univers inspiré de la culture amazighe. Les systèmes évoluent pendant le développement ; les images ci-dessous sont des captures du jeu.',
    'gp.videoFallback': 'Votre navigateur ne prend pas en charge la vidéo HTML5.',
    'gp.videoCaption': 'Enregistrement continu de la build Windows : Tiziri en déplacement et en combat (18 s, sans son).',
    'gp.galleryTitle': 'Captures d\'écran',

    /* ---------- Galerie de captures ---------- */
    'cap.titre': 'Écran titre',
    'cap.titreAlt': 'Écran titre du jeu Tiziri : logo et menu principal',
    'cap.village': 'Le Ksar, village de départ',
    'cap.villageAlt': 'Tiziri dans le village du Ksar, près de la fontaine, avec deux villageois',
    'cap.oasis': 'Targa n\'Tziri, la région d\'oasis',
    'cap.oasisAlt': 'Région Targa n\'Tziri : palmier, stèle gravée et chameau dans l\'oasis',
    'cap.desert': 'Traversée du désert de Tiniri',
    'cap.desertAlt': 'Traversée du désert : Tiziri face à un gardien en longue robe bleue',
    'cap.estran': 'L\'estran : la marée monte',
    'cap.estranAlt': 'Estran côtier : la marée monte pendant que Tiziri traverse l\'eau',
    'cap.cratere': 'Le cratère de l\'Ahaggar',
    'cap.cratereAlt': 'Région Ahaggar : Tiziri éclaire sa lampe au fond du cratère',

    /* ---------- Univers ---------- */
    'un.eyebrow': 'Univers',
    'un.title': 'Le monde de Tiziri',
    'un.lore1': 'Dans le Tamazgha ancien, les esprits protecteurs veillent sur les fontaines, les récoltes et le passage des caravanes. Depuis peu, une ombre venue de la mer corrompt les stèles : les eaux montent là où elles ne devraient plus monter, le vent charge de sel, et les Jnoun murmurent dans les ksars endormis.',
    'un.lore2': 'Tiziri, jeune gardienne du village, part retrouver les divinités oubliées — Anzar, maître de la pluie ; Gurzil au taureau d\'or ; Tanit, gardienne des cieux ; et Ifri des cavernes — pour réveiller les Rhennou, gardiens de lumière. Chaque région traversée, du Ksar de terre au Targa n\'Tziri, des dunes de Tiniri aux grottes peintes et à l\'estran, raconte un pan de la mythologie amazighe : proverbes, noms de lieux en tamazight et stèles gravées en Tifinagh.',
    'un.lore3': 'Sur la route, la gardienne affronte les gardiens corrompus — Aïcha Kandicha, la Sirène, Antée, puis Tanit elle-même et Ahilal, seigneur de la lune noire. Le silence menace de devenir définitif : à Tiziri de réveiller la lumière avant que la mer ne recouvre les souvenirs du monde.',
    'un.card1Title': 'Biomes',
    'un.card1Text': 'L’univers du jeu parcourt des environnements variés, des ksars et oasis aux paysages désertiques et côtiers.',
    'un.card2Title': 'Personnages',
    'un.card2Text': 'Tiziri et les personnages rencontrés dans l’univers du jeu, entre habitants du village et figures mythologiques.',
    'un.card3Title': 'Mythologie',
    'un.card3Text': 'Le récit s’inspire des mythes du Maghreb ancien et met en scène des figures comme Anzar, Gurzil, Tanit et Ifri.',
    'un.artTitle': 'Ambiances du jeu avec Tiziri',
    'un.artNote': 'Ces visuels recadrés proviennent de captures de la préversion Windows et montrent Tiziri, la protagoniste jouable.',
    'un.art1Cap': 'Tiziri dans les grottes',
    'un.art1Alt': 'Tiziri dans une grotte, capture recadrée du jeu',
    'un.art2Cap': 'Tiziri dans le désert de Tiniri',
    'un.art2Alt': 'Tiziri dans le désert de Tiniri, capture recadrée du jeu',
    'un.art3Cap': 'Tiziri à Targa n\'Tziri',
    'un.art3Alt': 'Tiziri près d\'une stèle à Targa n\'Tziri, capture recadrée du jeu',

    /* ---------- Développement ---------- */
    'dev.eyebrow': 'Développement',
    'dev.title': 'En cours de fabrication',
    'dev.statusLabel': 'Statut du projet',
    'dev.statusText': 'Tiziri est en développement actif. Aucune date de sortie n\'est annoncée. Une build de test Windows 64 bits est disponible ; ce n\'est pas la version finale.',
    'dev.techTitle': 'Projet',
    'dev.tech1': 'Moteur : Unity 6 (édition 6000.6.4f1)',
    'dev.tech2': 'Genre : jeu d’aventure 2D en vue de dessus et en pixel art',
    'dev.tech3': 'Systèmes du projet : exploration, combats, dialogues, quêtes et énigmes',
    'dev.styleTitle': 'Direction artistique',
    'dev.styleText': '<strong>Style :</strong> jeu d’aventure en 2D, en vue de dessus et en pixel art.',
    'dev.inspiText': '<strong>Inspiration :</strong> culture amazighe et récits du Maghreb.',
    'dev.roadTitle': 'Avancement public',
    'dev.roadNote': 'Aucune feuille de route datée n’est publiée. La préversion Windows est la seule build proposée ici ; son contenu et sa compatibilité restent à valider.',

    /* ---------- Téléchargement ---------- */
    'dl.eyebrow': 'Téléchargement',
    'dl.title': 'Version Windows de test',
    'dl.text': 'Téléchargez la build de test Windows 64 bits. C\'est une préversion de développement, pas la version finale ; le parcours complet et la compatibilité sur toutes les machines restent à valider.',
    'dl.download': 'Télécharger la build Windows de test (ZIP, 44,2 Mio)',
    'dl.version': 'Build 20261211 · Windows 64 bits · Unity 6000.6.4f1',
    'dl.checksumLabel': 'SHA-256 de l\'archive',

    /* ---------- Contact ---------- */
    'ct.eyebrow': 'Contact',
    'ct.title': 'Contact',
    'ct.lead': 'Aucune adresse de contact n’est disponible pour le moment. Aucun message n’est envoyé ou conservé par ce site.',
    'ct.unavailableTitle': 'Contact indisponible',
    'ct.unavailableText': 'Les coordonnées de contact restent à fournir avant toute mise en ligne.',
    'ct.directTitle': 'Coordonnées',
    'ct.directText': 'Aucune adresse de contact n’est configurée.',
    'ct.socialTitle': 'Réseaux sociaux',
    'ct.socialText': 'Aucun lien officiel vers les réseaux sociaux n’est configuré pour le moment.',

    /* ---------- Pied de page ---------- */
    'ft.desc': 'Jeu d’aventure 2D en pixel art, inspiré de la culture amazighe. En développement.',
    'ft.legal': 'Mentions légales',
    'ft.privacy': 'Confidentialité',
    'ft.rights': 'Tiziri : Échos du Tamazgha',
    'ft.engine': 'Développé avec Unity.',
  },

  en: {
    /* ---------- Accessibility ---------- */
    'a11y.skip': 'Skip to main content',
    'a11y.menu': 'Open menu',
    'a11y.lang': 'Language choice',
    'a11y.scroll': 'Scroll down',
    'a11y.lightbox': 'Image zoom',
    'a11y.close': 'Close',
    'a11y.prev': 'Previous image',
    'a11y.next': 'Next image',

    /* ---------- Navigation ---------- */
    'nav.home': 'Home',
    'nav.gameplay': 'Gameplay',
    'nav.world': 'World',
    'nav.dev': 'Development',
    'nav.contact': 'Contact',

    /* ---------- Hero ---------- */
    'hero.subtitle': 'Echoes of the Tamazgha',
    'hero.tagline': 'A 2D top-down pixel-art adventure inspired by Amazigh culture',
    'status.badge': 'In active development',
    'hero.ctaDownload': 'Download the Windows preview',
    'hero.ctaVideo': 'See the gameplay',
    'hero.downloadNote': '64-bit Windows · Test preview · ZIP, 44.2 MiB',

    /* ---------- Gameplay ---------- */
    'gp.eyebrow': 'Gameplay',
    'gp.title': 'The game in motion',
    'gp.desc': 'The project brings together exploration, combat, dialogue, quests, puzzles and boss encounters in a world inspired by Amazigh culture. These systems are evolving during development; the images below are captures from the game.',
    'gp.videoFallback': 'Your browser does not support HTML5 video.',
    'gp.videoCaption': 'Continuous recording from the Windows build: Tiziri moving and fighting (18 s, no audio).',
    'gp.galleryTitle': 'Screenshots',

    /* ---------- Screenshot gallery ---------- */
    'cap.titre': 'Title screen',
    'cap.titreAlt': 'Tiziri title screen: logo and main menu',
    'cap.village': 'The Ksar, starting village',
    'cap.villageAlt': 'Tiziri in the Ksar village, near the fountain, with two villagers',
    'cap.oasis': 'Targa n\'Tziri, the oasis region',
    'cap.oasisAlt': 'Targa n\'Tziri region: palm tree, carved stela and camel in the oasis',
    'cap.desert': 'Crossing the Tiniri desert',
    'cap.desertAlt': 'Desert crossing: Tiziri facing a guardian in a long blue robe',
    'cap.estran': 'The shore: the tide rises',
    'cap.estranAlt': 'Coastal shore: the tide rises while Tiziri wades through the water',
    'cap.cratere': 'The Ahaggar crater',
    'cap.cratereAlt': 'Ahaggar region: Tiziri lights her lamp at the bottom of the crater',

    /* ---------- World ---------- */
    'un.eyebrow': 'World',
    'un.title': 'The world of Tiziri',
    'un.lore1': 'In the ancient Tamazgha, guardian spirits watch over the fountains, the harvests and the caravans\' paths. Lately, a shadow rising from the sea has corrupted the standing stones: waters climb where they should no longer rise, the wind turns salty, and the Jnoun whisper through the sleeping ksars.',
    'un.lore2': 'Tiziri, a young guardian from the village, sets out to find the forgotten deities — Anzar, master of rain; Gurzil of the golden bull; Tanit, keeper of the skies; and Ifri of the caves — to awaken the Rhennou, guardians of light. Each region crossed, from the earthen Ksar to Targa n\'Tziri, from the dunes of Tiniri to the painted caves and the shore, tells a piece of Amazigh mythology: proverbs, place names in Tamazight and stones carved in Tifinagh.',
    'un.lore3': 'On the road, the guardian faces the corrupted wardens — Aïcha Kandicha, the Siren, Antaeus, then Tanit herself and Ahilal, lord of the black moon. The silence risks becoming final: it falls to Tiziri to wake the light before the sea covers the world\'s memories.',
    'un.card1Title': 'Biomes',
    'un.card1Text': 'The game world moves through varied settings, from ksars and oases to desert and coastal landscapes.',
    'un.card2Title': 'Characters',
    'un.card2Text': 'Tiziri and the characters encountered in the game world, from village residents to mythological figures.',
    'un.card3Title': 'Mythology',
    'un.card3Text': 'The story draws on myths of the Maghreb and features figures such as Anzar, Gurzil, Tanit and Ifri.',
    'un.artTitle': 'In-game atmospheres featuring Tiziri',
    'un.artNote': 'These cropped visuals come from the Windows test build and show Tiziri, the playable protagonist.',
    'un.art1Cap': 'Tiziri in the caves',
    'un.art1Alt': 'Tiziri in a cave, cropped from a gameplay capture',
    'un.art2Cap': 'Tiziri in the Tiniri desert',
    'un.art2Alt': 'Tiziri in the Tiniri desert, cropped from a gameplay capture',
    'un.art3Cap': 'Tiziri at Targa n\'Tziri',
    'un.art3Alt': 'Tiziri beside a stone marker at Targa n\'Tziri, cropped from a gameplay capture',

    /* ---------- Development ---------- */
    'dev.eyebrow': 'Development',
    'dev.title': 'Under construction',
    'dev.statusLabel': 'Project status',
    'dev.statusText': 'Tiziri is in active development. No release date has been announced. A 64-bit Windows test build is available; it is not the final release.',
    'dev.techTitle': 'Project',
    'dev.tech1': 'Engine: Unity 6 (edition 6000.6.4f1)',
    'dev.tech2': 'Genre: 2D top-down adventure game in pixel art',
    'dev.tech3': 'Project systems: exploration, combat, dialogue, quests and puzzles',
    'dev.styleTitle': 'Art direction',
    'dev.styleText': '<strong>Style:</strong> 2D top-down adventure game in pixel art.',
    'dev.inspiText': '<strong>Inspiration:</strong> Amazigh culture and stories of the Maghreb.',
    'dev.roadTitle': 'Public progress',
    'dev.roadNote': 'No dated roadmap is published. The Windows preview is the only build offered here; its content and compatibility still need validation.',

    /* ---------- Download ---------- */
    'dl.eyebrow': 'Download',
    'dl.title': 'Windows test build',
    'dl.text': 'Download the 64-bit Windows test build. This is a development preview, not the final release; the full playthrough and compatibility across machines have not yet been validated.',
    'dl.download': 'Download the Windows test build (ZIP, 44.2 MiB)',
    'dl.version': 'Build 20261211 · 64-bit Windows · Unity 6000.6.4f1',
    'dl.checksumLabel': 'Archive SHA-256',

    /* ---------- Contact ---------- */
    'ct.eyebrow': 'Contact',
    'ct.title': 'Contact',
    'ct.lead': 'No contact address is available yet. This site does not send or store messages.',
    'ct.unavailableTitle': 'Contact unavailable',
    'ct.unavailableText': 'Contact details must be provided before publication.',
    'ct.directTitle': 'Contact details',
    'ct.directText': 'No contact address is configured.',
    'ct.socialTitle': 'Social media',
    'ct.socialText': 'No official social media links are configured at this time.',

    /* ---------- Footer ---------- */
    'ft.desc': 'A 2D top-down pixel-art adventure game inspired by Amazigh culture. In development.',
    'ft.legal': 'Legal notice',
    'ft.privacy': 'Privacy',
    'ft.rights': 'Tiziri: Echoes of the Tamazgha',
    'ft.engine': 'Built with Unity.',
  }
};

/* ------------------------------------------------------------
   Application d'une langue à toute la page
   ------------------------------------------------------------ */
function applyLanguage(lang) {
  const dict = translations[lang] || translations.fr;
  document.documentElement.lang = lang;

  // Textes simples (textContent)
  document.querySelectorAll('[data-i18n]').forEach((el) => {
    const key = el.getAttribute('data-i18n');
    if (dict[key] !== undefined) el.textContent = dict[key];
  });
  // Textes contenant du HTML autorisé (balises fortes uniquement)
  document.querySelectorAll('[data-i18n-html]').forEach((el) => {
    const key = el.getAttribute('data-i18n-html');
    if (dict[key] !== undefined) el.innerHTML = dict[key];
  });
  // Attributs
  document.querySelectorAll('[data-i18n-alt]').forEach((el) => {
    const key = el.getAttribute('data-i18n-alt');
    if (dict[key] !== undefined) el.setAttribute('alt', dict[key]);
  });
  document.querySelectorAll('[data-i18n-ph]').forEach((el) => {
    const key = el.getAttribute('data-i18n-ph');
    if (dict[key] !== undefined) el.setAttribute('placeholder', dict[key]);
  });
  document.querySelectorAll('[data-i18n-aria]').forEach((el) => {
    const key = el.getAttribute('data-i18n-aria');
    if (dict[key] !== undefined) el.setAttribute('aria-label', dict[key]);
  });

  // État du sélecteur de langue de la page d’accueil
  document.querySelectorAll('[data-lang]').forEach((btn) => {
    const active = btn.getAttribute('data-lang') === lang;
    btn.classList.toggle('is-active', active);
    btn.setAttribute('aria-pressed', String(active));
  });

  // Mémorisation
  try { localStorage.setItem('tiziri-lang', lang); } catch (e) { /* stockage indisponible */ }

  // Signale le changement de langue aux scripts de la page
  document.dispatchEvent(new CustomEvent('tiziri:lang', { detail: { lang } }));
}

/* ------------------------------------------------------------
   Initialisation : localStorage > navigator.language > FR
   ------------------------------------------------------------ */
function initI18n() {
  let lang = null;
  try { lang = localStorage.getItem('tiziri-lang'); } catch (e) { /* ignoré */ }
  if (!lang) {
    const nav = (navigator.language || 'fr').toLowerCase();
    lang = nav.startsWith('en') ? 'en' : 'fr';
  }
  applyLanguage(lang);

  // Clics sur les boutons FR / EN (header et pied de page)
  document.querySelectorAll('[data-lang]').forEach((btn) => {
    btn.addEventListener('click', () => applyLanguage(btn.getAttribute('data-lang')));
  });
}

document.addEventListener('DOMContentLoaded', initI18n);

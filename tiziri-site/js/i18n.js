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
    'hero.tagline': 'Un jeu d\'aventure pixel art HD-2D inspiré de la culture amazighe',
    'status.badge': 'En développement actif',
    'hero.ctaVideo': 'Regarder le Gameplay',
    'hero.ctaMore': 'En savoir plus',

    /* ---------- Gameplay ---------- */
    'gp.eyebrow': 'Gameplay',
    'gp.title': 'Le jeu en mouvement',
    'gp.desc': 'Explorez le Tamazgha ancien en temps réel : exploration libre de région en région, combat au corps à corps et sortilèges, énigmes gravées en Tifinagh et combats de boss spectaculaires. Chaque salle cache des objets, des dialogues et des secrets à déchiffrer. Voici le jeu tel qu\'il est aujourd\'hui, captures réelles à l\'appui.',
    'gp.videoFallback': 'Votre navigateur ne prend pas en charge la vidéo HTML5.',
    'gp.videoCaption': 'Slideshow de 6 captures réelles du jeu (36 s). La bande-annonce complète est en préparation.',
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
    'un.card1Text': 'Le Ksar de terre, l\'oasis du Targa n\'Tziri, les dunes de Tiniri, les grottes peintes, l\'estran et le cratère de l\'Ahaggar : chaque région a sa lumière, ses secrets et sa bande originale.',
    'un.card2Title': 'Personnages',
    'un.card2Text': 'Tiziri, gardienne du village, et les 25 PNJ du jeu : marchands, anciens et gardiens de stèles, tous écrits en tamazight avec leurs proverbes et leurs légendes.',
    'un.card3Title': 'Mythologie',
    'un.card3Text': 'Anzar, Gurzil, Tanit, Ifri et les Jnoun, jusqu\'aux huit boss du jeu — dont Aïcha Kandicha et Ahilal, seigneur de la lune noire — puisent dans les mythes du Maghreb ancien.',
    'un.artTitle': 'Illustrations d\'ambiance',
    'un.artNote': 'Ces images sont des illustrations d\'ambiance créées pour le site, pas des captures du jeu.',
    'un.art1Cap': 'Le Ksar au coucher du soleil',
    'un.art1Alt': 'Illustration : un Ksar de terre au coucher du soleil',
    'un.art2Cap': 'L\'oasis oubliée',
    'un.art2Alt': 'Illustration : une oasis oubliée entre les palmiers',
    'un.art3Cap': 'Un gardien corrompu',
    'un.art3Alt': 'Illustration : un boss mythologique dans la pénombre',

    /* ---------- Développement ---------- */
    'dev.eyebrow': 'Développement',
    'dev.title': 'En cours de fabrication',
    'dev.statusLabel': 'Statut du projet',
    'dev.statusText': 'Tiziri est en développement actif. Aucune date de sortie n\'est annoncée. Une build de test Windows 64 bits est disponible ; ce n\'est pas la version finale.',
    'dev.techTitle': 'Technologies',
    'dev.tech1': 'Moteur : Unity 6 (édition 6000.6.4f1)',
    'dev.tech2': 'Rendu : Universal Render Pipeline (URP) + Renderer 2D',
    'dev.tech3': 'Langage : C#',
    'dev.tech4': 'Rendu interne 320 × 180 pixels agrandi en plein écran',
    'dev.tech5': 'Animation d\'os 2D à partir de fichiers .psb',
    'dev.tech6': 'VFX Graph réservé aux combats de boss (prévu)',
    'dev.tech7': 'Contenu actuel : 72 salles, 71 dialogues, 25 PNJ, 54 objets, 22 ennemis, 16 cinématiques',
    'dev.styleTitle': 'Direction artistique',
    'dev.styleText': '<strong>Style :</strong> HD-2D pixel art — un monde 3D profond, des sprites dessinés à la main, inspiré de Sea of Stars.',
    'dev.inspiText': '<strong>Inspiration :</strong> la culture amazighe — mythologie du Maghreb ancien, écriture Tifinagh, architecture des ksars, musique gnawa et paroles en tamazight.',
    'dev.musicText': '<strong>Musique :</strong> bande originale composée par Atelier Imejyan.',
    'dev.roadTitle': 'Feuille de route indicative',
    'dev.stDone': 'Réalisé',
    'dev.stWip': 'En cours',
    'dev.stTodo': 'À venir',
    'dev.ph1': 'Prototype technique et menu de base',
    'dev.ph2': 'Interface : HUD, mini-carte, paramètres, pause',
    'dev.ph3': 'Monde : 8 régions et 72 salles',
    'dev.ph4': 'Systèmes de combat et gardiens principaux',
    'dev.ph5': 'Build Windows de test et vérifications de lancement',
    'dev.ph6': 'Tests du parcours complet et compatibilité',
    'dev.ph7': 'Relecture culturelle du Tifinagh et polish final',
    'dev.roadNote': 'Feuille de route indicative, susceptible d\'évoluer.',

    /* ---------- Téléchargement ---------- */
    'dl.eyebrow': 'Téléchargement',
    'dl.title': 'Version Windows de test',
    'dl.text': 'Téléchargez la build de test Windows 64 bits. C\'est une préversion de développement, pas la version finale ; le parcours complet et la compatibilité sur toutes les machines restent à valider.',
    'dl.download': 'Télécharger la build Windows de test (ZIP, 44,2 Mio)',
    'dl.version': 'Build 20261211 · Windows 64 bits · Unity 6000.6.4f1',
    'dl.checksumLabel': 'SHA-256 de l\'archive',

    /* ---------- Contact ---------- */
    'ct.eyebrow': 'Contact',
    'ct.title': 'Écrivez-nous',
    'ct.lead': 'Une question, une idée, une envie de tester le jeu ? Le formulaire ouvre votre logiciel de messagerie avec le message déjà préparé.',
    'ct.nameLabel': 'Nom',
    'ct.namePh': 'Votre nom',
    'ct.emailLabel': 'Adresse e-mail',
    'ct.emailPh': 'votre@email.com',
    'ct.msgLabel': 'Message',
    'ct.msgPh': 'Votre message…',
    'ct.submit': 'Envoyer le message',
    'ct.directTitle': 'Contact direct',
    'ct.socialTitle': 'Réseaux sociaux',
    'ct.socialText': 'Nos chaînes officielles sont en cours de création : les liens seront ajoutés ici dès leur ouverture.',

    /* ---------- Pied de page ---------- */
    'ft.desc': 'Jeu d\'aventure pixel art HD-2D inspiré de la culture amazighe. En développement actif.',
    'ft.legal': 'Mentions légales',
    'ft.privacy': 'Confidentialité',
    'ft.rights': '© 2026 Tiziri : Échos du Tamazgha. Tous droits réservés.',
    'ft.engine': 'Développé avec Unity · Musique par Atelier Imejyan',

    /* ---------- Messages JS ---------- */
    'msg.newsletterEmpty': 'Veuillez saisir une adresse e-mail.',
    'msg.newsletterInvalid': 'Cette adresse e-mail semble invalide.',
    'msg.newsletterHonest': 'La newsletter n\'est pas encore reliée à un serveur : votre adresse n\'a pas été enregistrée. Écrivez-nous à contact@tiziri-game.example.com pour être prévenu.',
    'msg.contactEmpty': 'Veuillez remplir tous les champs.',
    'msg.contactInvalid': 'L\'adresse e-mail saisie semble invalide.',
    'msg.contactOk': 'Votre logiciel de messagerie va s\'ouvrir avec le message préparé. Si rien ne se passe, écrivez à contact@tiziri-game.example.com.'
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
    'hero.tagline': 'A pixel-art HD-2D adventure game inspired by Amazigh culture',
    'status.badge': 'In active development',
    'hero.ctaVideo': 'Watch the Gameplay',
    'hero.ctaMore': 'Learn more',

    /* ---------- Gameplay ---------- */
    'gp.eyebrow': 'Gameplay',
    'gp.title': 'The game in motion',
    'gp.desc': 'Explore the ancient Tamazgha in real time: free exploration from region to region, melee combat and spells, puzzles carved in Tifinagh and spectacular boss fights. Every room hides items, dialogues and secrets to decipher. Here is the game as it stands today, with real screenshots to prove it.',
    'gp.videoFallback': 'Your browser does not support HTML5 video.',
    'gp.videoCaption': 'Slideshow of 6 real screenshots from the game (36 s). The full trailer is in preparation.',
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
    'un.lore1': 'In the ancient Tamazgha, guardian spirits watch over the fountains, the harvests and the caravans\' paths. Lately, an shadow rising from the sea has corrupted the standing stones: waters climb where they should no longer rise, the wind turns salty, and the Jnoun whisper through the sleeping ksars.',
    'un.lore2': 'Tiziri, a young guardian from the village, sets out to find the forgotten deities — Anzar, master of rain; Gurzil of the golden bull; Tanit, keeper of the skies; and Ifri of the caves — to awaken the Rhennou, guardians of light. Each region crossed, from the earthen Ksar to Targa n\'Tziri, from the dunes of Tiniri to the painted caves and the shore, tells a piece of Amazigh mythology: proverbs, place names in Tamazight and stones carved in Tifinagh.',
    'un.lore3': 'On the road, the guardian faces the corrupted wardens — Aïcha Kandicha, the Siren, Antaeus, then Tanit herself and Ahilal, lord of the black moon. The silence risks becoming final: it falls to Tiziri to wake the light before the sea covers the world\'s memories.',
    'un.card1Title': 'Biomes',
    'un.card1Text': 'The earthen Ksar, the Targa n\'Tziri oasis, the dunes of Tiniri, the painted caves, the shore and the Ahaggar crater: each region has its own light, its secrets and its own soundtrack.',
    'un.card2Title': 'Characters',
    'un.card2Text': 'Tiziri, guardian of the village, and the game\'s 25 NPCs: merchants, elders and stela keepers, all written in Tamazight with their proverbs and legends.',
    'un.card3Title': 'Mythology',
    'un.card3Text': 'Anzar, Gurzil, Tanit, Ifri and the Jnoun, up to the game\'s eight bosses — including Aïcha Kandicha and Ahilal, lord of the black moon — drawn from the myths of the ancient Maghreb.',
    'un.artTitle': 'Mood illustrations',
    'un.artNote': 'These images are mood illustrations created for the website, not screenshots of the game.',
    'un.art1Cap': 'The Ksar at sunset',
    'un.art1Alt': 'Illustration: an earthen Ksar at sunset',
    'un.art2Cap': 'The forgotten oasis',
    'un.art2Alt': 'Illustration: a forgotten oasis among the palm trees',
    'un.art3Cap': 'A corrupted warden',
    'un.art3Alt': 'Illustration: a mythological boss in the shadows',

    /* ---------- Development ---------- */
    'dev.eyebrow': 'Development',
    'dev.title': 'Under construction',
    'dev.statusLabel': 'Project status',
    'dev.statusText': 'Tiziri is in active development. No release date has been announced. A 64-bit Windows test build is available; it is not the final release.',
    'dev.techTitle': 'Technologies',
    'dev.tech1': 'Engine: Unity 6 (edition 6000.6.4f1)',
    'dev.tech2': 'Rendering: Universal Render Pipeline (URP) + 2D Renderer',
    'dev.tech3': 'Language: C#',
    'dev.tech4': 'Internal 320 × 180 pixel render, upscaled fullscreen',
    'dev.tech5': '2D bone animation from .psb files',
    'dev.tech6': 'VFX Graph reserved for boss fights (planned)',
    'dev.tech7': 'Current content: 72 rooms, 71 dialogues, 25 NPCs, 54 items, 22 enemies, 16 cutscenes',
    'dev.styleTitle': 'Art direction',
    'dev.styleText': '<strong>Style:</strong> HD-2D pixel art — a deep 3D world with hand-drawn sprites, inspired by Sea of Stars.',
    'dev.inspiText': '<strong>Inspiration:</strong> Amazigh culture — mythology of the ancient Maghreb, Tifinagh script, ksar architecture, gnawa music and lyrics in Tamazight.',
    'dev.musicText': '<strong>Music:</strong> original soundtrack composed by Atelier Imejyan.',
    'dev.roadTitle': 'Indicative roadmap',
    'dev.stDone': 'Done',
    'dev.stWip': 'In progress',
    'dev.stTodo': 'Next',
    'dev.ph1': 'Technical prototype and basic menu',
    'dev.ph2': 'UI: HUD, mini-map, settings, pause',
    'dev.ph3': 'World: 8 regions and 72 rooms',
    'dev.ph4': 'Combat systems and main guardians',
    'dev.ph5': 'Windows test build and launch checks',
    'dev.ph6': 'Full playthrough and compatibility testing',
    'dev.ph7': 'Tifinagh cultural review and final polish',
    'dev.roadNote': 'Indicative roadmap, subject to change.',

    /* ---------- Download ---------- */
    'dl.eyebrow': 'Download',
    'dl.title': 'Windows test build',
    'dl.text': 'Download the 64-bit Windows test build. This is a development preview, not the final release; the full playthrough and compatibility across machines have not yet been validated.',
    'dl.download': 'Download the Windows test build (ZIP, 44.2 MiB)',
    'dl.version': 'Build 20261211 · 64-bit Windows · Unity 6000.6.4f1',
    'dl.checksumLabel': 'Archive SHA-256',

    /* ---------- Contact ---------- */
    'ct.eyebrow': 'Contact',
    'ct.title': 'Write to us',
    'ct.lead': 'A question, an idea, a wish to try the game? The form opens your e-mail client with the message already prepared.',
    'ct.nameLabel': 'Name',
    'ct.namePh': 'Your name',
    'ct.emailLabel': 'E-mail address',
    'ct.emailPh': 'your@email.com',
    'ct.msgLabel': 'Message',
    'ct.msgPh': 'Your message…',
    'ct.submit': 'Send message',
    'ct.directTitle': 'Direct contact',
    'ct.socialTitle': 'Social media',
    'ct.socialText': 'Our official channels are being created: links will be added here as soon as they open.',

    /* ---------- Footer ---------- */
    'ft.desc': 'A pixel-art HD-2D adventure game inspired by Amazigh culture. In active development.',
    'ft.legal': 'Legal notice',
    'ft.privacy': 'Privacy',
    'ft.rights': '© 2026 Tiziri: Echoes of the Tamazgha. All rights reserved.',
    'ft.engine': 'Built with Unity · Music by Atelier Imejyan',

    /* ---------- JS messages ---------- */
    'msg.newsletterEmpty': 'Please enter an e-mail address.',
    'msg.newsletterInvalid': 'That e-mail address looks invalid.',
    'msg.newsletterHonest': 'The newsletter is not connected to a server yet: your address was not saved. Write to contact@tiziri-game.example.com to be notified.',
    'msg.contactEmpty': 'Please fill in all fields.',
    'msg.contactInvalid': 'The e-mail address you entered looks invalid.',
    'msg.contactOk': 'Your e-mail client will open with the message prepared. If nothing happens, write to contact@tiziri-game.example.com.'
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

  // État des boutons de langue (header + pied de page)
  document.querySelectorAll('[data-lang]').forEach((btn) => {
    const active = btn.getAttribute('data-lang') === lang;
    btn.classList.toggle('is-active', active);
    btn.setAttribute('aria-pressed', String(active));
  });

  // Mémorisation
  try { localStorage.setItem('tiziri-lang', lang); } catch (e) { /* stockage indisponible */ }

  // Événement pour les autres scripts (lightbox, formulaires…)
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

/* ============================================================
   TIZIRI — Logique de la page vitrine (one-page)
   ------------------------------------------------------------
   Aucune dépendance externe (performances) :
   - Menu hamburger
   - Parallax du screenshot du hero
   - Apparition des sections au défilement (reveal)
   - Lightbox de la galerie (clavier + boutons)
   - Aucun formulaire de collecte n'est activé tant que ses services ne sont pas configurés
   ============================================================ */

document.addEventListener('DOMContentLoaded', () => {

  /* ---------- 1. Menu hamburger ---------- */
  const burger = document.getElementById('burger');
  const siteNav = document.getElementById('siteNav');

  if (burger && siteNav) {
    burger.addEventListener('click', () => {
      const open = siteNav.classList.toggle('is-open');
      burger.setAttribute('aria-expanded', String(open));
      burger.setAttribute('aria-label',
        open ? (document.documentElement.lang === 'en' ? 'Close menu' : 'Fermer le menu')
             : (document.documentElement.lang === 'en' ? 'Open menu' : 'Ouvrir le menu'));
    });
    // Fermeture au clic sur un lien (navigation par ancre)
    siteNav.querySelectorAll('a').forEach((link) => {
      link.addEventListener('click', () => {
        siteNav.classList.remove('is-open');
        burger.setAttribute('aria-expanded', 'false');
      });
    });
  }

  /* ---------- 2. Parallax du hero ---------- */
  const heroImg = document.getElementById('heroImg');
  const reduceMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;

  if (heroImg && !reduceMotion) {
    let ticking = false;
    const updateParallax = () => {
      const y = window.scrollY;
      // Défilement limité : l'image ne bouge que pendant les ~800 premiers px
      if (y < 900) heroImg.style.transform = `translateY(${y * 0.28}px)`;
      ticking = false;
    };
    window.addEventListener('scroll', () => {
      if (!ticking) {
        requestAnimationFrame(updateParallax);
        ticking = true;
      }
    }, { passive: true });
  }

  /* ---------- 3. Apparition des sections (reveal) ---------- */
  const revealEls = document.querySelectorAll('.reveal');
  if ('IntersectionObserver' in window && !reduceMotion) {
    const io = new IntersectionObserver((entries) => {
      entries.forEach((entry) => {
        if (entry.isIntersecting) {
          entry.target.classList.add('is-visible');
          io.unobserve(entry.target);
        }
      });
    }, { threshold: 0.12 });
    revealEls.forEach((el) => io.observe(el));
  } else {
    // Sans support ou animation réduite : tout est visible directement
    revealEls.forEach((el) => el.classList.add('is-visible'));
  }

  /* ---------- 4. Lightbox de la galerie ---------- */
  const lightbox = document.getElementById('lightbox');
  const lightboxImg = document.getElementById('lightboxImg');
  const lightboxCaption = document.getElementById('lightboxCaption');
  const btnClose = document.getElementById('lightboxClose');
  const btnPrev = document.getElementById('lightboxPrev');
  const btnNext = document.getElementById('lightboxNext');

  // Tous les déclencheurs (galerie de captures uniquement)
  const triggers = Array.from(document.querySelectorAll('.gallery__trigger'));
  let currentIndex = 0;
  let lastFocused = null;

  // Traduction d'une clé de légende dans la langue courante
  function captionText(trigger) {
    const key = trigger.getAttribute('data-caption-key');
    const lang = document.documentElement.lang || 'fr';
    if (key && typeof translations !== 'undefined' && translations[lang] && translations[lang][key]) {
      return translations[lang][key];
    }
    // Repli : légende visible sous l'image
    const fig = trigger.closest('figure');
    const cap = fig && fig.querySelector('figcaption');
    return cap ? cap.textContent : '';
  }

  function show(index) {
    if (!triggers.length) return;
    currentIndex = (index + triggers.length) % triggers.length;
    const trigger = triggers[currentIndex];
    lightboxImg.src = trigger.getAttribute('data-full');
    lightboxImg.alt = (trigger.querySelector('img') || {}).alt || '';
    lightboxCaption.textContent = captionText(trigger);
  }

  function openLightbox(index) {
    lastFocused = document.activeElement;
    show(index);
    lightbox.hidden = false;
    document.body.style.overflow = 'hidden'; // bloquer le défilement
    btnClose.focus();
  }

  function closeLightbox() {
    lightbox.hidden = true;
    document.body.style.overflow = '';
    if (lastFocused) lastFocused.focus();
  }

  triggers.forEach((trigger, i) => {
    trigger.addEventListener('click', () => openLightbox(i));
  });

  if (lightbox) {
    btnClose.addEventListener('click', closeLightbox);
    btnPrev.addEventListener('click', () => show(currentIndex - 1));
    btnNext.addEventListener('click', () => show(currentIndex + 1));

    // Fermeture en cliquant sur le fond sombre
    lightbox.addEventListener('click', (e) => {
      if (e.target === lightbox) closeLightbox();
    });

    // Navigation clavier : Échap / ← / →
    document.addEventListener('keydown', (e) => {
      if (lightbox.hidden) return;
      if (e.key === 'Escape') closeLightbox();
      else if (e.key === 'ArrowLeft') show(currentIndex - 1);
      else if (e.key === 'ArrowRight') show(currentIndex + 1);
    });
  }

  /* ---------- 5. Lien actif dans la navigation au défilement ---------- */
  const sections = ['accueil', 'gameplay', 'univers', 'developpement', 'contact']
    .map((id) => document.getElementById(id))
    .filter(Boolean);
  const navLinks = document.querySelectorAll('.site-nav__link');

  if ('IntersectionObserver' in window && sections.length) {
    const spy = new IntersectionObserver((entries) => {
      entries.forEach((entry) => {
        if (entry.isIntersecting) {
          navLinks.forEach((link) => {
            link.classList.toggle('is-active',
              link.getAttribute('href') === `#${entry.target.id}`);
          });
        }
      });
    }, { rootMargin: '-40% 0px -55% 0px' });
    sections.forEach((sec) => spy.observe(sec));
  }
});

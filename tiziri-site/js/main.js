/* ============================================================
   TIZIRI — main.js
   Navigation, cookies RGPD, newsletter, micro-interactions,
   easter egg, barre de progression, retour en haut.
   ============================================================ */
(function () {
  'use strict';

  /* ----------------------------------------------------------
     1. NAVIGATION : état "scrolled" + menu hamburger
     ---------------------------------------------------------- */
  const nav = document.getElementById('nav');
  const burger = document.getElementById('burger');
  const navMenu = document.getElementById('navMenu');

  // Ombre + fond de la nav après 40px de scroll
  function onScroll() {
    if (nav) nav.classList.toggle('is-scrolled', window.scrollY > 40);
    updateProgressBar();
    updateBackToTop();
  }
  window.addEventListener('scroll', onScroll, { passive: true });

  // Menu mobile
  if (burger && navMenu) {
    burger.addEventListener('click', () => {
      const open = burger.getAttribute('aria-expanded') === 'true';
      burger.setAttribute('aria-expanded', String(!open));
      burger.setAttribute('aria-label', open ? 'Ouvrir le menu' : 'Fermer le menu');
      navMenu.classList.toggle('is-open', !open);
      document.body.style.overflow = open ? '' : 'hidden';
    });

    // Ferme le menu au clic sur un lien
    navMenu.querySelectorAll('a').forEach((link) => {
      link.addEventListener('click', () => {
        burger.setAttribute('aria-expanded', 'false');
        navMenu.classList.remove('is-open');
        document.body.style.overflow = '';
      });
    });

    // Fermeture avec la touche Échap (accessibilité)
    document.addEventListener('keydown', (e) => {
      if (e.key === 'Escape' && navMenu.classList.contains('is-open')) {
        burger.click();
        burger.focus();
      }
    });
  }

  /* ----------------------------------------------------------
     2. BARRE DE PROGRESSION DE LECTURE (haut de page)
     ---------------------------------------------------------- */
  const progressBar = document.querySelector('#progressBar span');
  function updateProgressBar() {
    if (!progressBar) return;
    const h = document.documentElement;
    const scrolled = h.scrollTop / (h.scrollHeight - h.clientHeight);
    progressBar.style.width = (scrolled * 100).toFixed(2) + '%';
  }

  /* ----------------------------------------------------------
     3. BOUTON RETOUR EN HAUT
     ---------------------------------------------------------- */
  const backToTop = document.getElementById('backToTop');
  function updateBackToTop() {
    if (!backToTop) return;
    const visible = window.scrollY > 600;
    backToTop.hidden = false;
    backToTop.classList.toggle('is-visible', visible);
  }
  if (backToTop) {
    backToTop.addEventListener('click', () => {
      window.scrollTo({ top: 0, behavior: 'smooth' });
    });
  }

  /* ----------------------------------------------------------
     4. EFFET RIPPLE SUR LES BOUTONS
     ---------------------------------------------------------- */
  document.addEventListener('click', (e) => {
    const btn = e.target.closest('.btn');
    if (!btn) return;
    const rect = btn.getBoundingClientRect();
    const size = Math.max(rect.width, rect.height);
    const ripple = document.createElement('span');
    ripple.className = 'ripple';
    ripple.style.width = ripple.style.height = size + 'px';
    ripple.style.left = (e.clientX - rect.left - size / 2) + 'px';
    ripple.style.top = (e.clientY - rect.top - size / 2) + 'px';
    btn.appendChild(ripple);
    setTimeout(() => ripple.remove(), 600);
  });

  /* ----------------------------------------------------------
     5. EFFET SPOTLIGHT SUR LES CARTES (position du curseur)
     ---------------------------------------------------------- */
  document.addEventListener('pointermove', (e) => {
    const card = e.target.closest('.feature-card');
    if (!card) return;
    const rect = card.getBoundingClientRect();
    card.style.setProperty('--mx', (e.clientX - rect.left) + 'px');
    card.style.setProperty('--my', (e.clientY - rect.top) + 'px');
  }, { passive: true });

  /* ----------------------------------------------------------
     6. SCROLL DOUX POUR LES ANCRES [data-scroll]
     ---------------------------------------------------------- */
  document.querySelectorAll('[data-scroll]').forEach((a) => {
    a.addEventListener('click', (e) => {
      const id = a.getAttribute('href');
      if (!id || !id.startsWith('#')) return;
      const target = document.querySelector(id);
      if (!target) return;
      e.preventDefault();
      target.scrollIntoView({ behavior: 'smooth', block: 'start' });
    });
  });

  /* ----------------------------------------------------------
     7. TRANSITIONS DE PAGE (fade-out 500ms avant navigation)
     ---------------------------------------------------------- */
  const transition = document.createElement('div');
  transition.className = 'page-transition';
  transition.setAttribute('aria-hidden', 'true');
  document.body.appendChild(transition);

  document.addEventListener('click', (e) => {
    const link = e.target.closest('a[href]');
    if (!link) return;
    const href = link.getAttribute('href');
    // On n'anime que les liens internes vers un autre fichier HTML
    if (!href || href.startsWith('#') || href.startsWith('http') || link.target === '_blank') return;
    if (href.endsWith('.html') || href.includes('.html#')) {
      e.preventDefault();
      transition.classList.add('is-active');
      setTimeout(() => { window.location.href = href; }, 500);
    }
  });

  // Fade-in au chargement
  window.addEventListener('load', () => {
    transition.classList.remove('is-active');
  });

  /* ----------------------------------------------------------
     8. BANDEAU COOKIES (RGPD — stockage localStorage)
     ---------------------------------------------------------- */
  const cookieBanner = document.getElementById('cookieBanner');
  const cookiePanel = document.getElementById('cookiePanel');
  const CONSENT_KEY = 'tiziri_cookie_consent';

  function showCookieBanner() {
    if (!cookieBanner) return;
    if (!localStorage.getItem(CONSENT_KEY)) {
      cookieBanner.hidden = false;
      // Petite temporisation pour permettre la transition CSS
      requestAnimationFrame(() => cookieBanner.classList.add('is-visible'));
    }
  }

  function saveConsent(value) {
    localStorage.setItem(CONSENT_KEY, JSON.stringify({
      ...value,
      date: new Date().toISOString(),
      version: 1
    }));
    if (cookieBanner) {
      cookieBanner.classList.remove('is-visible');
      setTimeout(() => { cookieBanner.hidden = true; }, 500);
    }
  }

  if (cookieBanner) {
    // Attendre 800ms pour laisser respirer le hero
    setTimeout(showCookieBanner, 800);

    cookieBanner.addEventListener('click', (e) => {
      const action = e.target.getAttribute('data-cookie');
      if (!action) return;
      if (action === 'all')   saveConsent({ essential: true, analytics: true,  marketing: true  });
      if (action === 'none')  saveConsent({ essential: true, analytics: false, marketing: false });
      if (action === 'custom') {
        if (cookiePanel) cookiePanel.hidden = !cookiePanel.hidden;
      }
      if (action === 'save') {
        saveConsent({
          essential: true,
          analytics:  !!document.getElementById('ckAnalytics')?.checked,
          marketing:  !!document.getElementById('ckMarketing')?.checked
        });
      }
    });
  }

  // Réouverture depuis le footer
  const openCookies = document.getElementById('openCookies');
  if (openCookies) {
    openCookies.addEventListener('click', (e) => {
      e.preventDefault();
      if (!cookieBanner) return;
      cookieBanner.hidden = false;
      requestAnimationFrame(() => cookieBanner.classList.add('is-visible'));
    });
  }

  /* ----------------------------------------------------------
     9. NEWSLETTER (double opt-in simulé côté client)
     ---------------------------------------------------------- */
  const newsletter = document.getElementById('newsletterForm');
  if (newsletter) {
    newsletter.addEventListener('submit', (e) => {
      e.preventDefault();
      const email = document.getElementById('newsletterEmail');
      const consent = document.getElementById('newsletterConsent');
      const msg = newsletter.querySelector('.newsletter__msg');
      const emailOk = /^[^\s@]+@[^\s@]+\.[^\s@]{2,}$/.test(email.value.trim());

      // Réinitialise les états
      email.classList.remove('input-error', 'input-success');
      msg.classList.remove('is-ok', 'is-err');

      if (!emailOk) {
        email.classList.add('input-error');
        msg.textContent = 'Veuillez saisir une adresse e-mail valide.';
        msg.classList.add('is-err');
        email.focus();
        return;
      }
      if (!consent.checked) {
        msg.textContent = 'Vous devez accepter de recevoir des nouvelles.';
        msg.classList.add('is-err');
        consent.focus();
        return;
      }

      // Ici : brancher votre endpoint d'inscription (double opt-in)
      email.classList.add('input-success');
      msg.textContent = '✓ Merci ! Un e-mail de confirmation vous a été envoyé.';
      msg.classList.add('is-ok');
      newsletter.reset();
    });
  }

  /* ----------------------------------------------------------
     10. SÉLECTEUR DE LANGUE (bonus — stocke le choix)
     ---------------------------------------------------------- */
  document.querySelectorAll('.nav__lang-btn').forEach((btn) => {
    btn.addEventListener('click', () => {
      document.querySelectorAll('.nav__lang-btn').forEach((b) => {
        b.classList.remove('is-active');
        b.setAttribute('aria-pressed', 'false');
      });
      btn.classList.add('is-active');
      btn.setAttribute('aria-pressed', 'true');
      localStorage.setItem('tiziri_lang', btn.dataset.lang);
      // Pour brancher une vraie traduction : déclencher i18n.load(btn.dataset.lang)
    });
  });

  /* ----------------------------------------------------------
     11. EASTER EGG : cliquer 5 fois sur le logo
     ---------------------------------------------------------- */
  const logo = document.getElementById('logoTiziri');
  let logoClicks = 0, logoTimer = null;

  if (logo) {
    logo.addEventListener('click', (e) => {
      // Empêche la navigation uniquement sur le 5e clic
      logoClicks++;
      clearTimeout(logoTimer);
      logoTimer = setTimeout(() => { logoClicks = 0; }, 1500);

      if (logoClicks >= 5) {
        e.preventDefault();
        logoClicks = 0;
        triggerEasterEgg();
      }
    });
  }

  function triggerEasterEgg() {
    const overlay = document.createElement('div');
    overlay.className = 'easter-egg';
    overlay.innerHTML = `
      <div>
        <p class="easter-egg__title">ⴰⵣⵓⵍ ⴰⵍⵍⵉ ⵡⴰⵏ !</p>
        <p style="color:var(--c-texte-dim);max-width:45ch;margin-inline:auto">
          Tu as trouvé le secret des stèles. « Ce qui est gravé dans la pierre
          ne meurt jamais. » — Proverbe amazigh
        </p>
        <button class="btn btn--primary" style="margin-top:1.5rem">Continuer l'aventure</button>
      </div>`;
    document.body.appendChild(overlay);
    overlay.querySelector('button').addEventListener('click', () => overlay.remove());
    // Fermeture au clavier
    overlay.addEventListener('keydown', (e) => { if (e.key === 'Escape') overlay.remove(); });
    overlay.tabIndex = -1;
    overlay.focus();
  }

  /* ----------------------------------------------------------
     12. FILTRES DE GALERIE (page gameplay)
     ---------------------------------------------------------- */
  const filterBtns = document.querySelectorAll('[data-filter]');
  if (filterBtns.length) {
    filterBtns.forEach((btn) => {
      btn.addEventListener('click', () => {
        filterBtns.forEach((b) => {
          b.classList.remove('is-active');
          b.setAttribute('aria-pressed', 'false');
        });
        btn.classList.add('is-active');
        btn.setAttribute('aria-pressed', 'true');
        const f = btn.dataset.filter;
        // Portée limitée à la grille de galerie (les cartes vidéo portent
        // aussi la classe .gallery__item mais ne doivent pas être filtrées)
        document.querySelectorAll('.gallery__grid .gallery__item').forEach((item) => {
          const show = f === 'all' || item.dataset.biome === f;
          item.style.display = show ? '' : 'none';
        });
      });
    });
  }

  /* ----------------------------------------------------------
     13. ACCORDÉON FAQ
     ---------------------------------------------------------- */
  document.querySelectorAll('.accordion__btn').forEach((btn) => {
    btn.addEventListener('click', () => {
      const item = btn.closest('.accordion__item');
      const panel = item.querySelector('.accordion__panel');
      const isOpen = item.classList.contains('is-open');

      // Ferme les autres éléments de l'accordéon
      item.parentElement.querySelectorAll('.accordion__item').forEach((other) => {
        other.classList.remove('is-open');
        other.querySelector('.accordion__panel').style.maxHeight = null;
        other.querySelector('.accordion__btn').setAttribute('aria-expanded', 'false');
      });

      if (!isOpen) {
        item.classList.add('is-open');
        panel.style.maxHeight = panel.scrollHeight + 'px';
        btn.setAttribute('aria-expanded', 'true');
      }
    });
  });

  /* ----------------------------------------------------------
     14. TABS / ONGLETS
     ---------------------------------------------------------- */
  const tabBtns = document.querySelectorAll('.tabs__btn');
  if (tabBtns.length) {
    tabBtns.forEach((btn) => {
      btn.addEventListener('click', () => {
        const group = btn.closest('.tabs');
        group.querySelectorAll('.tabs__btn').forEach((b) => b.setAttribute('aria-selected', 'false'));
        group.querySelectorAll('.tabs__panel').forEach((p) => (p.hidden = true));
        btn.setAttribute('aria-selected', 'true');
        const panel = group.querySelector('#' + btn.getAttribute('aria-controls'));
        if (panel) panel.hidden = false;
      });
    });
  }

  /* ----------------------------------------------------------
     15. LIGHTBOX GALERIE (navigation clavier + clic)
     ---------------------------------------------------------- */
  const lightbox = document.getElementById('lightbox');
  if (lightbox) {
    const lbImg = lightbox.querySelector('.lightbox__img');
    const lbCaption = lightbox.querySelector('.lightbox__caption');
    let items = [], index = 0;

    function openLb(i) {
      // Uniquement les vignettes de la grille (pas les boutons vidéo)
      items = Array.from(document.querySelectorAll('.gallery__grid .gallery__item:not([style*="display: none"])'));
      index = i;
      render();
      lightbox.classList.add('is-open');
      document.body.style.overflow = 'hidden';
      lightbox.querySelector('.lightbox__close').focus();
    }
    function render() {
      const it = items[index];
      if (!it) return;
      lbImg.src = it.querySelector('img').src;
      lbImg.alt = it.querySelector('img').alt;
      if (lbCaption) lbCaption.textContent = it.dataset.caption || it.querySelector('img').alt;
    }
    function close() {
      lightbox.classList.remove('is-open');
      document.body.style.overflow = '';
    }
    function next() { index = (index + 1) % items.length; render(); }
    function prev() { index = (index - 1 + items.length) % items.length; render(); }

    // On n'attache la lightbox qu'aux vignettes de la grille
    const gridItems = Array.from(document.querySelectorAll('.gallery__grid .gallery__item'));
    gridItems.forEach((item) => {
      item.addEventListener('click', () => openLb(gridItems.indexOf(item)));
    });
    lightbox.querySelector('.lightbox__close').addEventListener('click', close);
    lightbox.querySelector('.lightbox__next').addEventListener('click', next);
    lightbox.querySelector('.lightbox__prev').addEventListener('click', prev);
    lightbox.addEventListener('click', (e) => { if (e.target === lightbox) close(); });

    document.addEventListener('keydown', (e) => {
      if (!lightbox.classList.contains('is-open')) return;
      if (e.key === 'Escape') close();
      if (e.key === 'ArrowRight') next();
      if (e.key === 'ArrowLeft') prev();
    });
  }

  /* ----------------------------------------------------------
     16. MODAL VIDÉO (page gameplay)
     ---------------------------------------------------------- */
  const vmodal = document.getElementById('videoModal');
  if (vmodal) {
    const v = vmodal.querySelector('video');
    const closeBtn = vmodal.querySelector('.vmodal__close');

    document.querySelectorAll('[data-video-src]').forEach((btn) => {
      btn.addEventListener('click', () => {
        v.src = btn.dataset.videoSrc;
        vmodal.classList.add('is-open');
        document.body.style.overflow = 'hidden';
        v.play().catch(() => {}); // autoplay peut être bloqué
        closeBtn.focus();
      });
    });
    function closeV() {
      v.pause();
      v.removeAttribute('src');
      v.load();
      vmodal.classList.remove('is-open');
      document.body.style.overflow = '';
    }
    closeBtn.addEventListener('click', closeV);
    vmodal.addEventListener('click', (e) => { if (e.target === vmodal) closeV(); });
    document.addEventListener('keydown', (e) => { if (e.key === 'Escape' && vmodal.classList.contains('is-open')) closeV(); });
  }

  /* ----------------------------------------------------------
     17. FORMULAIRE RGPD — exercer ses droits
     ---------------------------------------------------------- */
  const rgpdForm = document.getElementById('rgpdForm');
  if (rgpdForm) {
    rgpdForm.addEventListener('submit', (e) => {
      e.preventDefault();
      const msg = rgpdForm.querySelector('.newsletter__msg');
      const required = rgpdForm.querySelectorAll('[required]');
      let valid = true;

      required.forEach((field) => {
        const ok = field.type === 'checkbox' ? field.checked : field.value.trim() !== '';
        field.classList.toggle('input-error', !ok);
        if (!ok) valid = false;
      });

      if (!valid) {
        msg.textContent = 'Veuillez remplir tous les champs obligatoires.';
        msg.className = 'newsletter__msg is-err';
        return;
      }
      msg.textContent = '✓ Votre demande a été enregistrée. Réponse sous 30 jours maximum.';
      msg.className = 'newsletter__msg is-ok';
      rgpdForm.reset();
    });
  }

  /* ----------------------------------------------------------
     18. INITIALISATION
     ---------------------------------------------------------- */
  onScroll();
})();

/* ============================================================
   TIZIRI — animations.js
   Animations GSAP (ScrollTrigger) + fallback IntersectionObserver
   ============================================================ */
(function () {
  'use strict';

  // Respect du paramètre système "réduire les animations"
  const prefersReduced = window.matchMedia('(prefers-reduced-motion: reduce)').matches;

  /* ----------------------------------------------------------
     1. SI GSAP EST DISPONIBLE → animations au scroll
     ---------------------------------------------------------- */
  function initGsap() {
    gsap.registerPlugin(ScrollTrigger);
    document.documentElement.classList.add('gsap-ready');

    // --- Apparition simple (.reveal) ---
    gsap.utils.toArray('.reveal').forEach((el) => {
      gsap.fromTo(el,
        { opacity: 0, y: 45 },
        {
          opacity: 1, y: 0, duration: .9, ease: 'power2.out',
          scrollTrigger: { trigger: el, start: 'top 85%', once: true }
        }
      );
    });

    // --- Grilles en cascade (stagger) ---
    gsap.utils.toArray('.stagger-group').forEach((group) => {
      gsap.fromTo(group.children,
        { opacity: 0, y: 50, scale: .96 },
        {
          opacity: 1, y: 0, scale: 1,
          duration: .7, ease: 'power2.out', stagger: .12,
          scrollTrigger: { trigger: group, start: 'top 82%', once: true }
        }
      );
    });

    // --- Parallax des images ---
    gsap.utils.toArray('.parallax').forEach((el) => {
      const speed = parseFloat(el.dataset.speed || '0.15');
      gsap.to(el, {
        yPercent: -speed * 100,
        ease: 'none',
        scrollTrigger: {
          trigger: el,
          start: 'top bottom',
          end: 'bottom top',
          scrub: true
        }
      });
    });

    // --- Fond vidéo du hero : léger zoom au scroll ---
    const heroVideo = document.querySelector('.hero__video');
    if (heroVideo) {
      gsap.to(heroVideo, {
        scale: 1.12, ease: 'none',
        scrollTrigger: { trigger: '.hero', start: 'top top', end: 'bottom top', scrub: true }
      });
    }

    // --- Titre du hero : léger fondu en sortant ---
    const heroContent = document.querySelector('.hero__content');
    if (heroContent) {
      gsap.to(heroContent, {
        opacity: 0, y: -60, ease: 'none',
        scrollTrigger: { trigger: '.hero', start: '40% top', end: 'bottom top', scrub: true }
      });
    }

    // --- Timeline (notes de version / à propos) ---
    gsap.utils.toArray('.timeline__item').forEach((item, i) => {
      gsap.fromTo(item,
        { opacity: 0, x: -35 },
        {
          opacity: 1, x: 0, duration: .7, ease: 'power2.out',
          scrollTrigger: { trigger: item, start: 'top 88%', once: true }
        }
      );
    });

    ScrollTrigger.refresh();
  }

  /* ----------------------------------------------------------
     2. FALLBACK : IntersectionObserver si GSAP absent
     ---------------------------------------------------------- */
  function initFallback() {
    const io = new IntersectionObserver((entries) => {
      entries.forEach((entry) => {
        if (entry.isIntersecting) {
          entry.target.classList.add('is-in');
          io.unobserve(entry.target);
        }
      });
    }, { threshold: 0.15, rootMargin: '0px 0px -60px 0px' });

    document.querySelectorAll('.reveal, .stagger-group').forEach((el) => io.observe(el));
  }

  /* ----------------------------------------------------------
     3. DÉMARRAGE
     ---------------------------------------------------------- */
  function start() {
    if (prefersReduced) {
      // On affiche tout immédiatement, sans animation
      document.querySelectorAll('.reveal, .stagger-group').forEach((el) => el.classList.add('is-in'));
      return;
    }
    if (window.gsap && window.ScrollTrigger) {
      initGsap();
    } else {
      initFallback();
    }
  }

  // Les scripts sont en defer : le DOM est prêt
  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', start);
  } else {
    start();
  }
})();

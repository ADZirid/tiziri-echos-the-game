/* ============================================================
   TIZIRI — background-3d.js
   Fond animé Three.js :
   - particules dorées (poussière du désert)
   - motifs géométriques berbères en rotation lente
   - performance : 60 FPS max, densité réduite sur mobile
   Si Three.js est absent, on bascule sur le canvas 2D du CTA.
   ============================================================ */
(function () {
  'use strict';

  const prefersReduced = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
  const isMobile = window.matchMedia('(max-width: 768px)').matches;

  /* ==========================================================
     1. FOND 3D GLOBAL (Three.js) — sur toutes les pages
     ========================================================== */
  function initBackground3D() {
    if (prefersReduced || !window.THREE) return;

    const scene = new THREE.Scene();
    const camera = new THREE.PerspectiveCamera(60, window.innerWidth / window.innerHeight, 0.1, 1000);
    camera.position.z = 60;

    const renderer = new THREE.WebGLRenderer({ antialias: !isMobile, alpha: true });
    renderer.setSize(window.innerWidth, window.innerHeight);
    renderer.setPixelRatio(Math.min(window.devicePixelRatio, isMobile ? 1.2 : 2));
    renderer.domElement.className = 'bg3d';
    renderer.domElement.setAttribute('aria-hidden', 'true');
    document.body.appendChild(renderer.domElement);

    /* ---------- a) Poussière dorée (particules) ---------- */
    const COUNT = isMobile ? 450 : 1400;
    const positions = new Float32Array(COUNT * 3);
    const speeds = new Float32Array(COUNT);

    for (let i = 0; i < COUNT; i++) {
      positions[i * 3]     = (Math.random() - 0.5) * 160;  // x
      positions[i * 3 + 1] = (Math.random() - 0.5) * 120;  // y
      positions[i * 3 + 2] = (Math.random() - 0.5) * 80;   // z
      speeds[i] = 0.005 + Math.random() * 0.02;
    }

    const geo = new THREE.BufferGeometry();
    geo.setAttribute('position', new THREE.BufferAttribute(positions, 3));

    // Texture circulaire générée par canvas (pas de fichier externe)
    const spriteCanvas = document.createElement('canvas');
    spriteCanvas.width = spriteCanvas.height = 64;
    const ctx = spriteCanvas.getContext('2d');
    const grad = ctx.createRadialGradient(32, 32, 0, 32, 32, 32);
    grad.addColorStop(0, 'rgba(255, 225, 150, 1)');
    grad.addColorStop(0.4, 'rgba(212, 175, 55, 0.6)');
    grad.addColorStop(1, 'rgba(212, 175, 55, 0)');
    ctx.fillStyle = grad;
    ctx.fillRect(0, 0, 64, 64);

    const mat = new THREE.PointsMaterial({
      size: 1.1,
      map: new THREE.CanvasTexture(spriteCanvas),
      transparent: true,
      opacity: 0.75,
      depthWrite: false,
      blending: THREE.AdditiveBlending
    });

    const dust = new THREE.Points(geo, mat);
    scene.add(dust);

    /* ---------- b) Motifs géométriques berbères (losanges) ---------- */
    const motifs = [];
    const motifCount = isMobile ? 3 : 6;

    for (let i = 0; i < motifCount; i++) {
      // Losange creux = losange plein + losange intérieur en filigrane
      const shape = new THREE.Shape();
      const s = 6 + Math.random() * 8;
      shape.moveTo(0, s);
      shape.lineTo(s * 0.6, 0);
      shape.lineTo(0, -s);
      shape.lineTo(-s * 0.6, 0);
      shape.closePath();

      const hole = new THREE.Path();
      const h = s * 0.55;
      hole.moveTo(0, h);
      hole.lineTo(h * 0.6, 0);
      hole.lineTo(0, -h);
      hole.lineTo(-h * 0.6, 0);
      hole.closePath();
      shape.holes.push(hole);

      const m = new THREE.Mesh(
        new THREE.ShapeGeometry(shape),
        new THREE.MeshBasicMaterial({
          color: 0xD4AF37,
          transparent: true,
          opacity: 0.10 + Math.random() * 0.10,
          side: THREE.DoubleSide,
          wireframe: Math.random() > 0.5
        })
      );

      m.position.set(
        (Math.random() - 0.5) * 130,
        (Math.random() - 0.5) * 90,
        -30 - Math.random() * 40
      );
      m.rotation.z = Math.random() * Math.PI;
      m.userData = {
        rotSpeed: (Math.random() - 0.5) * 0.0035,
        floatSpeed: 0.004 + Math.random() * 0.008,
        baseY: m.position.y
      };
      scene.add(m);
      motifs.push(m);
    }

    /* ---------- c) Animation (60 FPS, pause si onglet masqué) ---------- */
    let raf = null;
    let last = 0;

    function animate(now) {
      raf = requestAnimationFrame(animate);
      // Limitation à ~60 FPS
      if (now - last < 16) return;
      last = now;

      // Poussière : dérive vers le haut + légère oscillation
      const pos = geo.attributes.position.array;
      for (let i = 0; i < COUNT; i++) {
        pos[i * 3 + 1] += speeds[i];
        pos[i * 3]     += Math.sin(now * 0.0003 + i) * 0.004;
        if (pos[i * 3 + 1] > 60) pos[i * 3 + 1] = -60;
      }
      geo.attributes.position.needsUpdate = true;

      // Motifs : rotation lente + flottement
      motifs.forEach((m) => {
        m.rotation.z += m.userData.rotSpeed;
        m.position.y = m.userData.baseY + Math.sin(now * 0.001 * m.userData.floatSpeed * 100) * 4;
      });

      // Très léger mouvement de caméra au survol de la souris
      camera.position.x += (mouseX * 6 - camera.position.x) * 0.02;
      camera.position.y += (mouseY * 4 - camera.position.y) * 0.02;
      camera.lookAt(scene.position);

      renderer.render(scene, camera);
    }

    /* ---------- d) Interaction souris ---------- */
    let mouseX = 0, mouseY = 0;
    window.addEventListener('pointermove', (e) => {
      mouseX = (e.clientX / window.innerWidth - 0.5) * 2;
      mouseY = -(e.clientY / window.innerHeight - 0.5) * 2;
    }, { passive: true });

    /* ---------- e) Redimensionnement ---------- */
    let resizeTimer;
    window.addEventListener('resize', () => {
      clearTimeout(resizeTimer);
      resizeTimer = setTimeout(() => {
        camera.aspect = window.innerWidth / window.innerHeight;
        camera.updateProjectionMatrix();
        renderer.setSize(window.innerWidth, window.innerHeight);
      }, 150);
    });

    /* ---------- f) Pause hors-onglet (économie d'énergie) ---------- */
    document.addEventListener('visibilitychange', () => {
      if (document.hidden) {
        cancelAnimationFrame(raf);
      } else {
        raf = requestAnimationFrame(animate);
      }
    });

    raf = requestAnimationFrame(animate);
  }

  /* ==========================================================
     2. PARTICULES DU CTA FINAL (canvas 2D — léger)
     ========================================================== */
  function initCtaParticles() {
    const canvas = document.getElementById('ctaParticles');
    if (!canvas || prefersReduced) return;

    const ctx = canvas.getContext('2d');
    let particles = [];
    let rafCta = null;

    function resize() {
      const rect = canvas.parentElement.getBoundingClientRect();
      canvas.width = rect.width;
      canvas.height = rect.height;
      const count = isMobile ? 25 : 60;
      particles = Array.from({ length: count }, () => ({
        x: Math.random() * canvas.width,
        y: Math.random() * canvas.height,
        r: 1 + Math.random() * 2.5,
        vx: (Math.random() - 0.5) * 0.35,
        vy: -0.15 - Math.random() * 0.5,
        a: 0.25 + Math.random() * 0.6
      }));
    }

    function draw() {
      rafCta = requestAnimationFrame(draw);
      ctx.clearRect(0, 0, canvas.width, canvas.height);
      particles.forEach((p) => {
        p.x += p.vx;
        p.y += p.vy;
        if (p.y < -10) { p.y = canvas.height + 10; p.x = Math.random() * canvas.width; }
        if (p.x < -10) p.x = canvas.width + 10;
        if (p.x > canvas.width + 10) p.x = -10;

        ctx.beginPath();
        ctx.arc(p.x, p.y, p.r, 0, Math.PI * 2);
        ctx.fillStyle = `rgba(212, 175, 55, ${p.a})`;
        ctx.shadowColor = 'rgba(212,175,55,.8)';
        ctx.shadowBlur = 8;
        ctx.fill();
      });
    }

    resize();
    draw();
    window.addEventListener('resize', resize);

    // Pause quand la section n'est plus visible
    const io = new IntersectionObserver((entries) => {
      entries.forEach((entry) => {
        if (entry.isIntersecting) {
          if (!rafCta) draw();
        } else {
          cancelAnimationFrame(rafCta);
          rafCta = null;
        }
      });
    });
    io.observe(canvas.parentElement);
  }

  /* ==========================================================
     3. DÉMARRAGE
     ========================================================== */
  function start() {
    try { initBackground3D(); } catch (err) {
      console.warn('Fond 3D indisponible :', err);
    }
    try { initCtaParticles(); } catch (err) {
      console.warn('Particules CTA indisponibles :', err);
    }
  }

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', start);
  } else {
    start();
  }
})();

/* ============================================================
   TIZIRI — video-player.js
   Lecteur vidéo HTML5 avec contrôles personnalisés
   Gère proprement l'absence de fichier vidéo (placeholder).
   ============================================================ */
(function () {
  'use strict';

  const players = document.querySelectorAll('[data-player]');
  if (!players.length) return;

  players.forEach((root) => {
    const video = root.querySelector('video');
    if (!video) return;

    const bigPlay     = root.querySelector('[data-big-play]');
    const playBtn     = root.querySelector('[data-play]');
    const muteBtn     = root.querySelector('[data-mute]');
    const volume      = root.querySelector('[data-volume]');
    const fsBtn       = root.querySelector('[data-fs]');
    const timeline    = root.querySelector('[data-timeline]');
    const fill        = root.querySelector('[data-fill]');
    const timeLabel   = root.querySelector('[data-time]');

    /* ---------- Utilitaires ---------- */
    function formatTime(sec) {
      if (!isFinite(sec)) return '0:00';
      const m = Math.floor(sec / 60);
      const s = Math.floor(sec % 60).toString().padStart(2, '0');
      return `${m}:${s}`;
    }

    function updateTime() {
      const pct = video.duration ? (video.currentTime / video.duration) * 100 : 0;
      if (fill) fill.style.width = pct + '%';
      if (timeline) timeline.setAttribute('aria-valuenow', Math.round(pct));
      if (timeLabel) timeLabel.textContent = `${formatTime(video.currentTime)} / ${formatTime(video.duration)}`;
    }

    function togglePlay() {
      if (video.readyState === 0) {
        // Pas de source disponible (placeholder) → on le signale proprement
        showPlaceholderMessage();
        return;
      }
      if (video.paused) video.play().catch(() => {});
      else video.pause();
    }

    function showPlaceholderMessage() {
      if (root.querySelector('.player__notice')) return;
      const notice = document.createElement('div');
      notice.className = 'player__notice';
      notice.setAttribute('role', 'status');
      notice.style.cssText =
        'position:absolute;inset:0;display:grid;place-items:center;text-align:center;' +
        'background:rgba(26,26,26,.9);color:var(--c-texte-dim);padding:2rem;font-family:var(--f-pixel);' +
        'font-size:.6rem;line-height:2;';
      notice.innerHTML =
        'VIDÉO À VENIR<br><span style="color:var(--c-or)">Ajoutez assets/videos/gameplay.mp4</span>';
      root.appendChild(notice);
      setTimeout(() => notice.remove(), 3500);
    }

    /* ---------- Événements ---------- */
    playBtn?.addEventListener('click', togglePlay);
    bigPlay?.addEventListener('click', togglePlay);

    video.addEventListener('play',  () => root.classList.add('is-playing'));
    video.addEventListener('pause', () => root.classList.remove('is-playing'));
    video.addEventListener('timeupdate', updateTime);
    video.addEventListener('loadedmetadata', updateTime);

    // Double-clic → lecture/pause
    video.addEventListener('dblclick', togglePlay);

    // Clic simple → lecture/pause (comportement natif attendu)
    video.addEventListener('click', togglePlay);

    /* ---------- Barre de progression (clic + clavier) ---------- */
    if (timeline) {
      function seekFromEvent(e) {
        if (!video.duration) return;
        const rect = timeline.getBoundingClientRect();
        const ratio = Math.min(Math.max((e.clientX - rect.left) / rect.width, 0), 1);
        video.currentTime = ratio * video.duration;
      }
      timeline.addEventListener('click', seekFromEvent);

      timeline.addEventListener('keydown', (e) => {
        if (!video.duration) return;
        if (e.key === 'ArrowRight') { video.currentTime = Math.min(video.currentTime + 5, video.duration); e.preventDefault(); }
        if (e.key === 'ArrowLeft')  { video.currentTime = Math.max(video.currentTime - 5, 0); e.preventDefault(); }
        if (e.key === ' ' || e.key === 'Enter') { togglePlay(); e.preventDefault(); }
      });
    }

    /* ---------- Volume ---------- */
    if (volume) {
      volume.addEventListener('input', () => {
        video.volume = parseFloat(volume.value);
        video.muted = video.volume === 0;
        updateMuteIcon();
      });
    }

    function updateMuteIcon() {
      if (!muteBtn) return;
      muteBtn.setAttribute('aria-label', video.muted ? 'Activer le son' : 'Couper le son');
      muteBtn.style.opacity = video.muted ? '.55' : '1';
    }

    muteBtn?.addEventListener('click', () => {
      video.muted = !video.muted;
      if (volume && !video.muted) volume.value = video.volume;
      updateMuteIcon();
    });

    /* ---------- Plein écran ---------- */
    fsBtn?.addEventListener('click', () => {
      if (document.fullscreenElement) {
        document.exitFullscreen();
      } else if (root.requestFullscreen) {
        root.requestFullscreen();
      } else if (video.webkitEnterFullscreen) {
        video.webkitEnterFullscreen(); // iOS Safari
      }
    });

    /* ---------- Raccourcis clavier quand la vidéo est focalisée ---------- */
    video.setAttribute('tabindex', '0');
    video.addEventListener('keydown', (e) => {
      if (e.key === ' ' || e.key === 'k') { togglePlay(); e.preventDefault(); }
      if (e.key === 'm') { video.muted = !video.muted; updateMuteIcon(); }
      if (e.key === 'f') { fsBtn?.click(); }
    });

    /* ---------- Mute par défaut (politique autoplay des navigateurs) ---------- */
    video.muted = true;
    updateMuteIcon();
  });
})();

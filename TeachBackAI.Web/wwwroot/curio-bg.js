// Curio animated "neural network" background.
// Draws drifting nodes, faint links, travelling data pulses, and reacts gently to the pointer.
// Purely decorative: aria-hidden, pointer-events none, paused when the tab is hidden,
// and drawn once (no animation) when the user prefers reduced motion.
(() => {
  const canvas = document.createElement('canvas');
  canvas.id = 'curio-bg';
  canvas.setAttribute('aria-hidden', 'true');
  document.body.prepend(canvas);
  const ctx = canvas.getContext('2d');
  if (!ctx) return;

  const reduceMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
  const LINK = 150;          // max distance for a link between two nodes
  const POINTER_LINK = 180;  // max distance for a link to the pointer
  const FRAME_MS = 22;       // ~45 fps cap keeps laptops cool
  let w = 0, h = 0, nodes = [], pulses = [], raf = 0, last = 0, nextPulse = 0;
  const pointer = { x: -9999, y: -9999, on: false };

  function resize() {
    const dpr = Math.min(window.devicePixelRatio || 1, 2);
    w = window.innerWidth; h = window.innerHeight;
    canvas.width = Math.floor(w * dpr); canvas.height = Math.floor(h * dpr);
    canvas.style.width = w + 'px'; canvas.style.height = h + 'px';
    ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
    const count = Math.max(24, Math.min(70, Math.round((w * h) / 26000)));
    nodes = Array.from({ length: count }, () => ({
      x: Math.random() * w, y: Math.random() * h,
      vx: (Math.random() - 0.5) * 0.28, vy: (Math.random() - 0.5) * 0.28,
      r: Math.random() * 1.4 + 0.8,
      rgb: Math.random() < 0.2 ? '126,240,196' : '120,200,255'
    }));
    pulses = [];
    if (reduceMotion) draw(); // one static frame
  }

  function move() {
    for (const n of nodes) {
      n.x += n.vx; n.y += n.vy;
      if (n.x < -10) n.x = w + 10; else if (n.x > w + 10) n.x = -10;
      if (n.y < -10) n.y = h + 10; else if (n.y > h + 10) n.y = -10;
      if (pointer.on) { // nodes lean slightly toward the pointer
        const dx = pointer.x - n.x, dy = pointer.y - n.y, d2 = dx * dx + dy * dy;
        if (d2 < POINTER_LINK * POINTER_LINK && d2 > 1) { n.x += dx * 0.0009; n.y += dy * 0.0009; }
      }
    }
  }

  function spawnPulse(now) {
    if (now < nextPulse || pulses.length > 8) return;
    nextPulse = now + 500 + Math.random() * 900;
    const a = nodes[(Math.random() * nodes.length) | 0];
    let best = null, bestD = LINK;
    for (const b of nodes) {
      if (b === a) continue;
      const d = Math.hypot(a.x - b.x, a.y - b.y);
      if (d < bestD && Math.random() < 0.5) { best = b; bestD = d; }
    }
    if (best) pulses.push({ a, b: best, t: 0, speed: 0.012 + Math.random() * 0.012 });
  }

  function draw() {
    ctx.clearRect(0, 0, w, h);
    ctx.lineWidth = 0.8;
    for (let i = 0; i < nodes.length; i++) {
      const a = nodes[i];
      for (let j = i + 1; j < nodes.length; j++) {
        const b = nodes[j], dx = a.x - b.x, dy = a.y - b.y;
        if (Math.abs(dx) > LINK || Math.abs(dy) > LINK) continue;
        const d = Math.hypot(dx, dy);
        if (d < LINK) {
          ctx.strokeStyle = 'rgba(90,170,255,' + ((1 - d / LINK) * 0.32).toFixed(3) + ')';
          ctx.beginPath(); ctx.moveTo(a.x, a.y); ctx.lineTo(b.x, b.y); ctx.stroke();
        }
      }
      if (pointer.on) {
        const d = Math.hypot(a.x - pointer.x, a.y - pointer.y);
        if (d < POINTER_LINK) {
          ctx.strokeStyle = 'rgba(53,212,255,' + ((1 - d / POINTER_LINK) * 0.5).toFixed(3) + ')';
          ctx.beginPath(); ctx.moveTo(a.x, a.y); ctx.lineTo(pointer.x, pointer.y); ctx.stroke();
        }
      }
    }
    for (const n of nodes) {
      ctx.fillStyle = 'rgba(' + n.rgb + ',.13)';
      ctx.beginPath(); ctx.arc(n.x, n.y, n.r * 3.2, 0, 6.2832); ctx.fill();
      ctx.fillStyle = 'rgba(' + n.rgb + ',.9)';
      ctx.beginPath(); ctx.arc(n.x, n.y, n.r, 0, 6.2832); ctx.fill();
    }
    for (const p of pulses) {
      const x = p.a.x + (p.b.x - p.a.x) * p.t, y = p.a.y + (p.b.y - p.a.y) * p.t;
      ctx.fillStyle = 'rgba(126,240,196,.22)';
      ctx.beginPath(); ctx.arc(x, y, 6, 0, 6.2832); ctx.fill();
      ctx.fillStyle = 'rgba(210,255,240,.95)';
      ctx.beginPath(); ctx.arc(x, y, 2, 0, 6.2832); ctx.fill();
    }
  }

  function frame(now) {
    raf = requestAnimationFrame(frame);
    if (now - last < FRAME_MS) return;
    last = now;
    move(); spawnPulse(now);
    for (const p of pulses) p.t += p.speed;
    pulses = pulses.filter(p => p.t < 1);
    draw();
  }

  function start() { if (!raf && !reduceMotion) raf = requestAnimationFrame(frame); }
  function stop() { if (raf) { cancelAnimationFrame(raf); raf = 0; } }

  let timer = 0;
  window.addEventListener('resize', () => { clearTimeout(timer); timer = setTimeout(resize, 150); });
  window.addEventListener('pointermove', e => { pointer.x = e.clientX; pointer.y = e.clientY; pointer.on = true; }, { passive: true });
  document.addEventListener('pointerleave', () => { pointer.on = false; });
  document.addEventListener('visibilitychange', () => (document.hidden ? stop() : start()));

  resize();
  start();
})();

// Deterministic sky scenes: every frame is a pure function of t (seconds), looping every PERIOD seconds,
// so a headless browser can later step t and capture seamless frames.
const PERIOD = 6;
function rng(seed) { let s = seed >>> 0; return () => { s = (s * 1664525 + 1013904223) >>> 0; return s / 4294967296; }; }
const PALETTES = {
  'clear-day': ['#1f6fd1', '#5aa6ec', '#a7d4f6'], 'partly-day': ['#2b6fbf', '#6ea6db', '#b3d3ee'],
  'overcast-day': ['#5d6b7c', '#7f8c9b', '#a3adb8'], 'rain-day': ['#3a4757', '#56657a', '#76838f'],
  'storm-night': ['#0d111d', '#1c2338', '#2d3550'], 'clear-night': ['#060b22', '#14204a', '#2b3c74'],
  'snow-day': ['#6c84a2', '#a2b4c9', '#d3dde8'], 'fog-day': ['#7a8590', '#9ea8b1', '#c2c9cf'],
};
function sky(ctx, w, h, pal) { const g = ctx.createLinearGradient(0, 0, 0, h); g.addColorStop(0, pal[0]); g.addColorStop(.6, pal[1]); g.addColorStop(1, pal[2]); ctx.fillStyle = g; ctx.fillRect(0, 0, w, h); }
function cloud(ctx, cx, cy, s, alpha, tint) {
  const puffs = [[0, 0, 1], [-.9, .25, .7], [.9, .2, .75], [-.4, -.35, .75], [.45, -.3, .65], [1.6, .35, .5], [-1.6, .35, .5]];
  for (const [dx, dy, r] of puffs) {
    const R = r * s; const g = ctx.createRadialGradient(cx + dx * s, cy + dy * s, 0, cx + dx * s, cy + dy * s, R);
    g.addColorStop(0, `rgba(${tint},${alpha})`); g.addColorStop(.55, `rgba(${tint},${alpha * .75})`); g.addColorStop(1, `rgba(${tint},0)`);
    ctx.fillStyle = g; ctx.beginPath(); ctx.arc(cx + dx * s, cy + dy * s, R, 0, 7); ctx.fill();
  }
}
function clouds(ctx, w, h, t, n, seed, tint, alpha, scale, yBand) {
  const r = rng(seed); const span = w * 1.6;
  for (let i = 0; i < n; i++) {
    const laps = 1 + (i % 2); const x0 = r() * span, y = (yBand[0] + r() * (yBand[1] - yBand[0])) * h, s = (0.6 + r() * .6) * scale * Math.min(w, h);
    const x = ((x0 + laps * span * t / PERIOD) % span) - w * .3; cloud(ctx, x, y, s, alpha * (0.7 + r() * .3), tint);
  }
}
function rain(ctx, w, h, t, n, seed, heavy) {
  const r = rng(seed); ctx.lineCap = 'round';
  for (let i = 0; i < n; i++) {
    const x = r() * w * 1.2 - w * .1, ph = r(), laps = 3 + Math.floor(r() * 3), len = (8 + r() * 14) * (heavy ? 1.4 : 1) * Math.min(w, h) / 300, z = .4 + r() * .6;
    const y = ((ph + laps * t / PERIOD) % 1) * (h + 60) - 30;
    ctx.strokeStyle = `rgba(210,225,245,${.25 + z * .35})`; ctx.lineWidth = z * 1.4;
    ctx.beginPath(); ctx.moveTo(x, y); ctx.lineTo(x - len * .18, y + len); ctx.stroke();
  }
}
function glassDrops(ctx, w, h, t, n, seed) {
  const r = rng(seed); const b = Math.min(w, h);
  for (let i = 0; i < n; i++) {
    let x = r() * w, y = r() * h; const rad = (1.5 + r() * 4.5) * b / 300, slides = r() < .25;
    if (slides) { const ph = r(); y = ((ph + t / PERIOD) % 1) * (h + 40) - 20; }
    const g = ctx.createRadialGradient(x - rad * .3, y - rad * .4, rad * .1, x, y, rad);
    g.addColorStop(0, 'rgba(255,255,255,.55)'); g.addColorStop(.5, 'rgba(200,215,235,.18)'); g.addColorStop(1, 'rgba(20,30,45,.35)');
    ctx.fillStyle = g; ctx.beginPath(); ctx.ellipse(x, y, rad * .85, rad, 0, 0, 7); ctx.fill();
    if (slides) { ctx.strokeStyle = 'rgba(220,230,245,.12)'; ctx.lineWidth = rad * .7; ctx.beginPath(); ctx.moveTo(x, y - rad); ctx.lineTo(x, Math.max(0, y - rad * 12)); ctx.stroke(); }
  }
}
function snow(ctx, w, h, t, n, seed) {
  const r = rng(seed); const b = Math.min(w, h);
  for (let i = 0; i < n; i++) {
    const x0 = r() * w, ph = r(), z = .3 + r() * .7, sway = (6 + r() * 10) * b / 300, k = 1 + Math.floor(r() * 2);
    const y = ((ph + t / PERIOD) % 1) * (h + 20) - 10, x = x0 + Math.sin(2 * Math.PI * (k * t / PERIOD + ph)) * sway;
    ctx.fillStyle = `rgba(255,255,255,${.45 + z * .5})`; ctx.beginPath(); ctx.arc(x, y, z * 2.4 * b / 300, 0, 7); ctx.fill();
  }
}
function stars(ctx, w, h, t, n, seed) {
  const r = rng(seed);
  for (let i = 0; i < n; i++) {
    const x = r() * w, y = r() * h * .75, ph = r(), k = 1 + Math.floor(r() * 2), a = .35 + .65 * (0.5 + 0.5 * Math.sin(2 * Math.PI * (k * t / PERIOD + ph)));
    ctx.fillStyle = `rgba(255,255,240,${a * (.4 + r() * .6)})`; ctx.fillRect(x, y, 1.6, 1.6);
  }
}
function fog(ctx, w, h, t, seed) {
  const r = rng(seed);
  for (let i = 0; i < 7; i++) {
    const y = (.25 + i * .11) * h, laps = (i % 2 ? 1 : -1), x = ((r() + laps * t / PERIOD) % 1 + 1) % 1 * w;
    for (const dx of [-w, 0, w]) {
      const g = ctx.createRadialGradient(x + dx, y, 0, x + dx, y, w * .55); g.addColorStop(0, 'rgba(235,238,242,.38)'); g.addColorStop(1, 'rgba(235,238,242,0)');
      ctx.fillStyle = g; ctx.save(); ctx.translate(x + dx, y); ctx.scale(1, .22); ctx.beginPath(); ctx.arc(0, 0, w * .55, 0, 7); ctx.fill(); ctx.restore();
    }
  }
}
function flash(ctx, w, h, t) {
  const p = t % PERIOD; const a = p > 3.6 && p < 3.75 ? .55 : p > 3.85 && p < 4.1 ? .35 * (1 - (p - 3.85) / .25) : 0;
  if (a) { ctx.fillStyle = `rgba(220,225,255,${a})`; ctx.fillRect(0, 0, w, h); }
}
function scrim(ctx, w, h) {
  const g = ctx.createLinearGradient(0, 0, 0, h); g.addColorStop(0, 'rgba(0,0,0,.28)'); g.addColorStop(.45, 'rgba(0,0,0,0)'); g.addColorStop(.75, 'rgba(0,0,0,0)'); g.addColorStop(1, 'rgba(0,0,0,.3)');
  ctx.fillStyle = g; ctx.fillRect(0, 0, w, h);
}
const SCENES = {
  'clear-day': (c, w, h, t) => { sky(c, w, h, PALETTES['clear-day']); clouds(c, w, h, t, 2, 3, '255,255,255', .5, .22, [.55, .8]); },
  'partly-day': (c, w, h, t) => { sky(c, w, h, PALETTES['partly-day']); clouds(c, w, h, t, 5, 7, '255,255,255', .85, .28, [.15, .75]); },
  'overcast-day': (c, w, h, t) => { sky(c, w, h, PALETTES['overcast-day']); clouds(c, w, h, t, 9, 11, '215,220,228', .8, .34, [0, .9]); },
  'rain-day': (c, w, h, t, rt) => { sky(c, w, h, PALETTES['rain-day']); clouds(c, w, h, t, 7, 13, '150,160,172', .75, .32, [0, .5]); rain(c, w, h, rt, 140, 17, false); glassDrops(c, w, h, t, 26, 19); },
  'storm-night': (c, w, h, t, rt) => { sky(c, w, h, PALETTES['storm-night']); clouds(c, w, h, t, 7, 23, '70,78,98', .8, .34, [0, .5]); flash(c, w, h, t); rain(c, w, h, rt, 200, 29, true); glassDrops(c, w, h, t, 30, 31); },
  'clear-night': (c, w, h, t) => { sky(c, w, h, PALETTES['clear-night']); stars(c, w, h, t, 120, 37); clouds(c, w, h, t, 2, 41, '120,135,180', .25, .25, [.6, .85]); },
  'snow-day': (c, w, h, t) => { sky(c, w, h, PALETTES['snow-day']); clouds(c, w, h, t, 6, 43, '235,240,246', .7, .3, [0, .5]); snow(c, w, h, t, 120, 47); },
  'fog-day': (c, w, h, t) => { sky(c, w, h, PALETTES['fog-day']); fog(c, w, h, t, 53); },
};
// rt drives only the falling rain streaks, which keep full speed while the rest of the scene runs slower.
function drawScene(name, ctx, w, h, t, rt) { SCENES[name](ctx, w, h, t, rt === undefined ? t : rt); scrim(ctx, w, h); }

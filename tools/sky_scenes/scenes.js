// Deterministic sky scenes: every frame is a pure function of t (scene seconds), looping every PERIOD,
// so a headless browser can step t and capture seamless frames. rt drives only the falling rain and drizzle
// streaks, which keep full speed while the rest of the scene runs at the slower scene speed.
const PERIOD = 6;

function rng(seed) { let s = seed >>> 0; return () => { s = (s * 1664525 + 1013904223) >>> 0; return s / 4294967296; }; }

const PALETTES = {
  'clear-day': ['#1f6fd1', '#5aa6ec', '#a7d4f6'], 'clear-night': ['#060b22', '#14204a', '#2b3c74'],
  'partly-day': ['#2b6fbf', '#6ea6db', '#b3d3ee'], 'partly-night': ['#0a1230', '#1c2a55', '#33456f'],
  'overcast-day': ['#5d6b7c', '#7f8c9b', '#a3adb8'], 'overcast-night': ['#151a24', '#252d3b', '#3a4352'],
  'fog-day': ['#7a8590', '#9ea8b1', '#c2c9cf'], 'fog-night': ['#1c2128', '#2e353e', '#454d57'],
  'drizzle-day': ['#4a5868', '#68788b', '#8a97a4'], 'drizzle-night': ['#12171f', '#212a36', '#343e4c'],
  'rain-day': ['#3a4757', '#56657a', '#76838f'], 'rain-night': ['#0e131b', '#1b2330', '#2c3544'],
  'snow-day': ['#6c84a2', '#a2b4c9', '#d3dde8'], 'snow-night': ['#141c2e', '#26324b', '#3d4b66'],
  'storm-day': ['#2a3240', '#3e4858', '#56606f'], 'storm-night': ['#0d111d', '#1c2338', '#2d3550'],
  'plain-day': ['#3f78b8', '#77a6d4', '#a9c8e4'], 'plain-night': ['#0b1330', '#1b2850', '#2f3f6a'],
};

let noiseCanvas = null;
function noisePattern(ctx) {
  if (!noiseCanvas) {
    noiseCanvas = document.createElement('canvas'); noiseCanvas.width = noiseCanvas.height = 128;
    const n = noiseCanvas.getContext('2d'), img = n.createImageData(128, 128), r = rng(99);
    for (let i = 0; i < img.data.length; i += 4) { const v = r() * 255; img.data[i] = img.data[i + 1] = img.data[i + 2] = v; img.data[i + 3] = 255; }
    n.putImageData(img, 0, 0);
  }
  return ctx.createPattern(noiseCanvas, 'repeat');
}

// Gradient sky with a faint fixed dither, which breaks up banding in dark gradients after compression.
function sky(ctx, w, h, pal) {
  const g = ctx.createLinearGradient(0, 0, 0, h);
  g.addColorStop(0, pal[0]); g.addColorStop(.6, pal[1]); g.addColorStop(1, pal[2]);
  ctx.fillStyle = g; ctx.fillRect(0, 0, w, h);
  ctx.save(); ctx.globalAlpha = .035; ctx.globalCompositeOperation = 'overlay'; ctx.fillStyle = noisePattern(ctx); ctx.fillRect(0, 0, w, h); ctx.restore();
}

function sunGlow(ctx, w, h) {
  const b = Math.min(w, h), g = ctx.createRadialGradient(w * .82, h * .08, 0, w * .82, h * .08, b * .7);
  g.addColorStop(0, 'rgba(255,244,214,.38)'); g.addColorStop(.35, 'rgba(255,236,190,.12)'); g.addColorStop(1, 'rgba(255,236,190,0)');
  ctx.fillStyle = g; ctx.fillRect(0, 0, w, h);
}

// An irregular cumulus outline: a dome of puffs over a flatter base, shaded darker underneath.
function cloudShape(seed) {
  const r = rng(seed), puffs = [], count = 13;
  for (let k = 0; k < count; k++) {
    const u = k / (count - 1), arch = Math.sin(Math.PI * u);
    puffs.push([(u - .5) * 3.2 + (r() - .5) * .3, -arch * .55 * (.7 + r() * .6) + (r() - .5) * .12, .42 + arch * .45 * (.8 + r() * .4)]);
  }
  for (let k = 0; k < 5; k++) puffs.push([(k / 4 - .5) * 2.8, .22 + r() * .06, .38 + r() * .1]);
  return puffs;
}

function puff(ctx, x, y, R, color, alpha) {
  const g = ctx.createRadialGradient(x, y, 0, x, y, R);
  g.addColorStop(0, `rgba(${color},${alpha})`); g.addColorStop(.45, `rgba(${color},${alpha * .85})`);
  g.addColorStop(.78, `rgba(${color},${alpha * .35})`); g.addColorStop(1, `rgba(${color},0)`);
  ctx.fillStyle = g; ctx.beginPath(); ctx.arc(x, y, R, 0, 7); ctx.fill();
}

function cloud(ctx, cx, cy, s, alpha, tint, shade, seed) {
  const shape = cloudShape(seed);
  for (const [dx, dy, r] of shape) puff(ctx, cx + dx * s, cy + (dy + .12) * s, r * s, shade, alpha * .8);
  for (const [dx, dy, r] of shape) puff(ctx, cx + dx * s, cy + (dy - .04) * s, r * s * .88, tint, alpha);
}

// One parallax layer: each cloud makes exactly one lap of `spanMul` widths per PERIOD, so a wider span is a
// faster layer, and the loop stays seamless.
// Clouds are drawn on an offscreen layer, then composited with a light blur so the puffs merge into one
// soft mass instead of reading as separate circles.
const layerCanvases = {};
function cloudLayer(ctx, w, h, t, o) {
  const key = `${w}x${h}`;
  const off = layerCanvases[key] || (layerCanvases[key] = Object.assign(document.createElement('canvas'), { width: w, height: h }));
  const oc = off.getContext('2d'); oc.clearRect(0, 0, w, h);
  const r = rng(o.seed), span = w * o.spanMul;
  for (let i = 0; i < o.n; i++) {
    const x0 = r() * span, y = (o.y[0] + r() * (o.y[1] - o.y[0])) * h, s = (.6 + r() * .5) * o.scale * Math.min(w, h), seed = o.seed * 31 + i;
    const x = ((x0 + span * t / PERIOD) % span) - w * (o.spanMul - 1) / 2;
    cloud(oc, x, y, s, o.alpha * (.75 + r() * .25), o.tint, o.shade, seed);
  }
  ctx.save(); ctx.filter = `blur(${Math.max(1, Math.min(w, h) * .012)}px)`; ctx.drawImage(off, 0, 0); ctx.restore();
}

function streaks(ctx, w, h, rt, o) {
  const r = rng(o.seed), b = Math.min(w, h); ctx.lineCap = 'round';
  for (let i = 0; i < o.n; i++) {
    const x = r() * w * 1.2 - w * .1, ph = r(), laps = o.laps[0] + Math.floor(r() * (o.laps[1] - o.laps[0] + 1));
    const len = (o.len[0] + r() * (o.len[1] - o.len[0])) * b / 300, z = .4 + r() * .6;
    const y = ((ph + laps * rt / PERIOD) % 1) * (h + 60) - 30;
    ctx.strokeStyle = `rgba(210,225,245,${(o.alpha[0] + z * (o.alpha[1] - o.alpha[0]))})`; ctx.lineWidth = z * o.width * b / 300;
    ctx.beginPath(); ctx.moveTo(x, y); ctx.lineTo(x - len * .18, y + len); ctx.stroke();
  }
}

function glassDrops(ctx, w, h, t, n, seed) {
  const r = rng(seed), b = Math.min(w, h);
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
  const r = rng(seed), b = Math.min(w, h);
  for (let i = 0; i < n; i++) {
    const x0 = r() * w, ph = r(), z = .3 + r() * .7, sway = (6 + r() * 10) * b / 300, k = 1 + Math.floor(r() * 2);
    const y = ((ph + t / PERIOD) % 1) * (h + 20) - 10, x = x0 + Math.sin(2 * Math.PI * (k * t / PERIOD + ph)) * sway;
    ctx.fillStyle = `rgba(255,255,255,${.45 + z * .5})`; ctx.beginPath(); ctx.arc(x, y, z * 2.4 * b / 300, 0, 7); ctx.fill();
  }
}

function stars(ctx, w, h, t, n, seed) {
  const r = rng(seed), b = Math.min(w, h);
  for (let i = 0; i < n; i++) {
    const x = r() * w, y = r() * h * .75, ph = r(), k = 1 + Math.floor(r() * 2), size = (.8 + r() * 1.2) * b / 400;
    const a = (.35 + .65 * (.5 + .5 * Math.sin(2 * Math.PI * (k * t / PERIOD + ph)))) * (.4 + r() * .6);
    ctx.fillStyle = `rgba(255,255,240,${a})`; ctx.beginPath(); ctx.arc(x, y, size, 0, 7); ctx.fill();
  }
}

function fog(ctx, w, h, t, seed, tint) {
  const r = rng(seed);
  for (let i = 0; i < 7; i++) {
    const y = (.25 + i * .11) * h, dir = (i % 2 ? 1 : -1), x = ((r() + dir * t / PERIOD) % 1 + 1) % 1 * w;
    for (const dx of [-w, 0, w]) {
      const g = ctx.createRadialGradient(x + dx, y, 0, x + dx, y, w * .55);
      g.addColorStop(0, `rgba(${tint},.38)`); g.addColorStop(1, `rgba(${tint},0)`);
      ctx.fillStyle = g; ctx.save(); ctx.translate(x + dx, y); ctx.scale(1, .22); ctx.beginPath(); ctx.arc(0, 0, w * .55, 0, 7); ctx.fill(); ctx.restore();
    }
  }
}

function flash(ctx, w, h, t) {
  const p = t % PERIOD, a = p > 3.6 && p < 3.75 ? .55 : p > 3.85 && p < 4.1 ? .35 * (1 - (p - 3.85) / .25) : 0;
  if (a) { ctx.fillStyle = `rgba(220,225,255,${a})`; ctx.fillRect(0, 0, w, h); }
}

// Darkens the top and bottom so white temperature and forecast text stay readable on any scene.
function scrim(ctx, w, h) {
  const g = ctx.createLinearGradient(0, 0, 0, h);
  g.addColorStop(0, 'rgba(0,0,0,.38)'); g.addColorStop(.48, 'rgba(0,0,0,0)'); g.addColorStop(.72, 'rgba(0,0,0,0)'); g.addColorStop(1, 'rgba(0,0,0,.32)');
  ctx.fillStyle = g; ctx.fillRect(0, 0, w, h);
}

const WHITE = '255,255,255', SOFT = '214,226,240';
const RAIN = { n: 140, seed: 17, laps: [3, 5], len: [8, 22], alpha: [.25, .6], width: 1.4 };
const DRIZZLE = { n: 90, seed: 71, laps: [2, 3], len: [4, 9], alpha: [.18, .42], width: 1.0 };
const STORM_RAIN = { n: 150, seed: 29, laps: [4, 6], len: [12, 30], alpha: [.25, .6], width: 1.5 };

function layers(c, w, h, t, far, near) { if (far) cloudLayer(c, w, h, t, far); if (near) cloudLayer(c, w, h, t, near); }

const SCENES = {
  'clear-day': (c, w, h, t) => { sky(c, w, h, PALETTES['clear-day']); sunGlow(c, w, h);
    layers(c, w, h, t, { n: 2, seed: 3, tint: WHITE, shade: SOFT, alpha: .45, scale: .16, y: [.6, .82], spanMul: 1.6 }); },
  'clear-night': (c, w, h, t) => { sky(c, w, h, PALETTES['clear-night']); stars(c, w, h, t, 140, 37);
    layers(c, w, h, t, { n: 2, seed: 41, tint: '120,135,180', shade: '70,82,120', alpha: .22, scale: .16, y: [.62, .85], spanMul: 1.6 }); },
  'mainly-clear-day': (c, w, h, t) => { sky(c, w, h, PALETTES['clear-day']); sunGlow(c, w, h);
    layers(c, w, h, t, { n: 2, seed: 5, tint: WHITE, shade: SOFT, alpha: .5, scale: .16, y: [.55, .82], spanMul: 1.6 },
      { n: 1, seed: 6, tint: WHITE, shade: SOFT, alpha: .75, scale: .22, y: [.6, .75], spanMul: 2.4 }); },
  'mainly-clear-night': (c, w, h, t) => { sky(c, w, h, PALETTES['clear-night']); stars(c, w, h, t, 120, 43);
    layers(c, w, h, t, { n: 2, seed: 44, tint: '120,135,180', shade: '70,82,120', alpha: .3, scale: .16, y: [.45, .8], spanMul: 1.6 },
      { n: 1, seed: 45, tint: '130,145,190', shade: '70,82,120', alpha: .45, scale: .22, y: [.3, .6], spanMul: 2.4 }); },
  'partly-cloudy-day': (c, w, h, t) => { sky(c, w, h, PALETTES['partly-day']);
    layers(c, w, h, t, { n: 4, seed: 7, tint: WHITE, shade: SOFT, alpha: .55, scale: .2, y: [.45, .8], spanMul: 1.6 },
      { n: 2, seed: 8, tint: WHITE, shade: SOFT, alpha: .85, scale: .28, y: [.6, .82], spanMul: 2.6 }); },
  'partly-cloudy-night': (c, w, h, t) => { sky(c, w, h, PALETTES['partly-night']); stars(c, w, h, t, 70, 47);
    layers(c, w, h, t, { n: 4, seed: 48, tint: '105,118,160', shade: '55,65,100', alpha: .55, scale: .2, y: [.15, .7], spanMul: 1.6 },
      { n: 2, seed: 49, tint: '115,128,170', shade: '55,65,100', alpha: .7, scale: .3, y: [.35, .8], spanMul: 2.6 }); },
  'overcast-day': (c, w, h, t) => { sky(c, w, h, PALETTES['overcast-day']);
    layers(c, w, h, t, { n: 9, seed: 11, tint: '205,211,220', shade: '150,158,170', alpha: .8, scale: .3, y: [0, .9], spanMul: 1.6 },
      { n: 3, seed: 12, tint: '190,197,207', shade: '130,138,150', alpha: .85, scale: .4, y: [.2, .85], spanMul: 2.6 }); },
  'overcast-night': (c, w, h, t) => { sky(c, w, h, PALETTES['overcast-night']);
    layers(c, w, h, t, { n: 9, seed: 51, tint: '72,80,95', shade: '40,46,58', alpha: .8, scale: .3, y: [0, .9], spanMul: 1.6 },
      { n: 3, seed: 52, tint: '64,72,86', shade: '36,42,54', alpha: .85, scale: .4, y: [.2, .85], spanMul: 2.6 }); },
  'fog-day': (c, w, h, t) => { sky(c, w, h, PALETTES['fog-day']); fog(c, w, h, t, 53, '235,238,242'); },
  'fog-night': (c, w, h, t) => { sky(c, w, h, PALETTES['fog-night']); fog(c, w, h, t, 54, '120,128,138'); },
  'drizzle-day': (c, w, h, t, rt) => { sky(c, w, h, PALETTES['drizzle-day']);
    layers(c, w, h, t, { n: 7, seed: 61, tint: '175,184,196', shade: '120,130,144', alpha: .7, scale: .3, y: [0, .55], spanMul: 1.6 });
    streaks(c, w, h, rt, DRIZZLE); glassDrops(c, w, h, t, 12, 62); },
  'drizzle-night': (c, w, h, t, rt) => { sky(c, w, h, PALETTES['drizzle-night']);
    layers(c, w, h, t, { n: 7, seed: 63, tint: '68,76,90', shade: '38,44,56', alpha: .7, scale: .3, y: [0, .55], spanMul: 1.6 });
    streaks(c, w, h, rt, DRIZZLE); glassDrops(c, w, h, t, 12, 64); },
  'rain-day': (c, w, h, t, rt) => { sky(c, w, h, PALETTES['rain-day']);
    layers(c, w, h, t, { n: 7, seed: 13, tint: '150,160,172', shade: '100,110,124', alpha: .75, scale: .32, y: [0, .5], spanMul: 1.6 });
    streaks(c, w, h, rt, RAIN); glassDrops(c, w, h, t, 26, 19); },
  'rain-night': (c, w, h, t, rt) => { sky(c, w, h, PALETTES['rain-night']);
    layers(c, w, h, t, { n: 7, seed: 15, tint: '60,68,82', shade: '32,38,50', alpha: .75, scale: .32, y: [0, .5], spanMul: 1.6 });
    streaks(c, w, h, rt, RAIN); glassDrops(c, w, h, t, 26, 21); },
  'snow-day': (c, w, h, t) => { sky(c, w, h, PALETTES['snow-day']);
    layers(c, w, h, t, { n: 6, seed: 43, tint: '235,240,246', shade: '190,200,214', alpha: .7, scale: .3, y: [0, .5], spanMul: 1.6 }); snow(c, w, h, t, 120, 47); },
  'snow-night': (c, w, h, t) => { sky(c, w, h, PALETTES['snow-night']);
    layers(c, w, h, t, { n: 6, seed: 65, tint: '90,102,130', shade: '52,62,86', alpha: .7, scale: .3, y: [0, .5], spanMul: 1.6 }); snow(c, w, h, t, 120, 66); },
  'storm-day': (c, w, h, t, rt) => { sky(c, w, h, PALETTES['storm-day']);
    layers(c, w, h, t, { n: 7, seed: 67, tint: '110,118,132', shade: '60,66,80', alpha: .8, scale: .34, y: [0, .5], spanMul: 1.6 });
    flash(c, w, h, t); streaks(c, w, h, rt, STORM_RAIN); glassDrops(c, w, h, t, 28, 68); },
  'storm-night': (c, w, h, t, rt) => { sky(c, w, h, PALETTES['storm-night']);
    layers(c, w, h, t, { n: 7, seed: 23, tint: '70,78,98', shade: '36,42,58', alpha: .8, scale: .34, y: [0, .5], spanMul: 1.6 });
    flash(c, w, h, t); streaks(c, w, h, rt, STORM_RAIN); glassDrops(c, w, h, t, 28, 31); },
  'plain-day': (c, w, h) => { sky(c, w, h, PALETTES['plain-day']); },
  'plain-night': (c, w, h) => { sky(c, w, h, PALETTES['plain-night']); },
};

function drawScene(name, ctx, w, h, t, rt) { SCENES[name](ctx, w, h, t, rt === undefined ? t : rt); scrim(ctx, w, h); }

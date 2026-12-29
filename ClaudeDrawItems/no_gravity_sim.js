// The no-gravity preview's whole behaviour, as the user approved it. Not run by the app: Core/NoGravity follows it.
// FRAMES[clip].box[angle][frame] here = the last 8 numbers of a picture in no_gravity.json; hit = touchFrame, go = leaveFrame, n = frames, q = angles.
// Only for the web page: canvas, sounds loading, paper() (the background), size(), the buttons, `gravity` on and off by a button.

// All distances are sprite px (2 screen px each), times are seconds, angles are radians, clockwise on screen.
const SET = {
  scale: 2, bar: 52,
  maxThrow: 900,            // fastest he can be thrown
  airDrag: .04,             // share of his speed lost each second
  maxSpin: 9,
  inertia: 520,             // how hard he is to turn (px squared)
  keep: {paws: 1, back: .88, nose: .8, bum: .88},      // speed kept off the wall
  pushOff: 120,              // his legs always give him at least this much, if he came in faster than `softHit`
  softHit: 40,              // slower than this he only touches the wall
  lookAhead: .5,            // this long before a wall he turns his paws to it, if he saw it coming
  sawIt: .6,                // how often he sees it coming
  flyFrom: 170, floatUnder: 120,
  swimAfter: 2.5,           // slow for this long: he paddles himself upright
  gravity: 1500
};
const SCRUFF = [-12, -15], HANG = [-5, -29], FEET = 36;
const $ = i => document.getElementById(i), scr = $('screen'), cv = $('c'), cx = cv.getContext('2d'), wall = $('wall');
const calm = matchMedia('(prefers-reduced-motion:reduce)').matches;
const img = {}, TAU = 2 * Math.PI, clamp = (v, a, b) => Math.max(a, Math.min(b, v)), rnd = (a, b) => a + Math.random() * (b - a);
const wrap = a => a - TAU * Math.round(a / TAU), rot = (x, y, a) => [x * Math.cos(a) - y * Math.sin(a), x * Math.sin(a) + y * Math.cos(a)];
let W = 400, H = 300, S = 2, dpr = 1;

const d = {x: 200, y: 200, vx: 0, vy: 0, a: 0, w: 0, right: false, mode: 'idle', set: 'idle_loop', f: 0, t: 0, ph: 0, slow: 0, look: 'float', mix: 0, saw: true, clip: null, swim: null, rest: 4};
let gravity = true, hand = null, bits = [];

// ---------------------------------------------------------------- sound
let sound = true, ac = null; const buf = {};
const SND = {yip: 3, land: 2, whoosh: 2, clunk: 2};
async function wake() {
  if (ac) { ac.resume(); return; }
  ac = new (window.AudioContext || webkitAudioContext)();
  for (const n in SND) for (let i = 1; i <= SND[n]; i++) fetch(`${n}_${i}.wav`).then(r => r.arrayBuffer()).then(b => ac.decodeAudioData(b)).then(b => (buf[n] = buf[n] || []).push(b)).catch(() => {});
}
function play(n, vol = 1, rate = 1) {
  if (!sound || !ac || !buf[n]) return;
  const s = ac.createBufferSource(), g = ac.createGain(); s.buffer = buf[n][Math.random() * buf[n].length | 0]; s.playbackRate.value = rate * rnd(.95, 1.05); g.gain.value = vol; s.connect(g).connect(ac.destination); s.start();
}

// ---------------------------------------------------------------- pictures: one row per 6 degrees up to 84, the rest by quarter turns
function pick(set, f, a = d.a) {
  const m = FRAMES[set]; if (m.q === 1) return {set, f, q: 0, k: 0};
  const s = ((Math.round((d.right ? -a : a) / TAU * 60) % 60) + 60) % 60; return {set, f, q: s % 15, k: s / 15 | 0};
}
// his edges in this picture as it stands on screen: [left, top, right, bottom], and where along each he touches
function edges(p) {
  let [l, t, r, b, pl, pt, pr, pb] = FRAMES[p.set].box[p.q][p.f];
  for (let i = 0; i < p.k; i++) [l, t, r, b, pl, pt, pr, pb] = [-b, l, -t, r, -pb, pl, -pt, pr];
  if (d.right) [l, r, pl, pr, pt, pb] = [-r, -l, pr, pl, -pt, -pb];
  return {l, t, r, b, pl, pt, pr, pb};
}
const COS = [1, 0, -1, 0], SIN = [0, 1, 0, -1];
function draw(p) {
  const x = Math.round(d.x * S), y = Math.round(d.y * S), c = COS[p.k] * S, s = SIN[p.k] * S, m = d.right ? -1 : 1;
  cx.setTransform(1, 0, 0, 1, 0, 0); cx.clearRect(0, 0, cv.width, cv.height); cx.imageSmoothingEnabled = false;
  cx.fillStyle = '#fff8e6'; for (const b of bits) { const z = b.z * S; cx.fillRect(Math.round(b.x * S), Math.round(b.y * S), z, z); }
  cx.setTransform(m * c, s, -m * s, c, x, y); cx.drawImage(img[p.set], p.f * 144, p.q * 144, 144, 144, -72, -72, 144, 144);
}

// ---------------------------------------------------------------- the walls
// n: the way to the wall. Which part of him is on that side?
function part(nx, ny, a) {
  let [x, y] = rot(nx, ny, -a); if (d.right) x = -x;
  const deg = Math.atan2(y, x) * 360 / TAU;                             // his paws are at 90, nose at 180, back at -90, bottom at 0
  return Math.abs(deg - 90) <= 55 ? 'paws' : Math.abs(deg + 90) <= 52 ? 'back' : Math.abs(deg) < 90 ? 'bum' : 'nose';
}
const pawsAt = (nx, ny) => Math.atan2(ny, nx) - TAU / 4;                // his angle when his paws point at the wall
function nextWall(e) {
  const o = [];
  if (d.vx < 0) o.push([(d.x + e.l) / -d.vx, -1, 0]); if (d.vx > 0) o.push([(W - d.x - e.r) / d.vx, 1, 0]);
  if (d.vy < 0) o.push([(d.y + e.t) / -d.vy, 0, -1]); if (d.vy > 0) o.push([(H - d.y - e.b) / d.vy, 0, 1]);
  return o.sort((p, q) => p[0] - q[0])[0];
}
function against(nx, ny, e, most) {                                    // up to the wall, but no faster than he came: his tail or paws fold, he doesn't jump
  const go = (at, to) => at + clamp(to - at, -most, most);
  if (nx < 0) d.x = go(d.x, -e.l); if (nx > 0) d.x = go(d.x, W - e.r); if (ny < 0) d.y = go(d.y, -e.t); if (ny > 0) d.y = go(d.y, H - e.b);
}
function inside(e) { d.x = clamp(d.x, -e.l, W - e.r); d.y = clamp(d.y, -e.t, H - e.b); }
function puff(nx, ny, e, v) {
  const x = nx ? (nx < 0 ? 0 : W) : d.x + (ny < 0 ? e.pt : e.pb), y = ny ? (ny < 0 ? 0 : H) : d.y + (nx < 0 ? e.pl : e.pr);
  for (let i = 0; i < clamp(v / 45, 2, 9); i++) { const t = rnd(-1, 1); bits.push({x: x - nx * 3 + ny * t * 10, y: y - ny * 3 + nx * t * 10, vx: -nx * rnd(5, 30) + ny * t * 50, vy: -ny * rnd(5, 30) + nx * t * 50, z: Math.random() < .4 ? 2 : 1, left: rnd(.35, .8)}); }
}
// he touches: work out how he leaves
function hit(c) {
  const {nx, ny, kind} = c, e = edges(pick(kind, FRAMES[kind].hit)), vn = d.vx * nx + d.vy * ny; c.done = true; c.speed = vn; inside(e);
  if (kind === 'paws') {
    const tx = d.vx - vn * nx, ty = d.vy - vn * ny, out = Math.max(vn * SET.keep.paws, vn > SET.softHit ? SET.pushOff : 0);
    c.out = {vx: tx * .9 - nx * out, vy: ty * .9 - ny * out, w: clamp(d.w * .3 + rnd(-.9, .9), -3, 3)}; c.slide = 0;
  } else {                                                              // a stiff body hitting off its middle: it also starts to turn
    const rx = nx < 0 ? e.l : nx > 0 ? e.r : ny < 0 ? e.pt : e.pb, ry = ny < 0 ? e.t : ny > 0 ? e.b : nx < 0 ? e.pl : e.pr, I = SET.inertia;
    const cvx = d.vx - d.w * ry, cvy = d.vy + d.w * rx, cn = cvx * nx + cvy * ny, rn = rx * ny - ry * nx, k = SET.keep[kind];
    const j = -(1 + k) * Math.max(cn, vn * .5) / (1 + rn * rn / I), tx = -ny, ty = nx, ct = cvx * tx + cvy * ty, rt = rx * ty - ry * tx, jt = clamp(-ct / (1 + rt * rt / I), -Math.abs(j) * .3, Math.abs(j) * .3);
    let vx = d.vx + j * nx + jt * tx, vy = d.vy + j * ny + jt * ty; const w = d.w + (rn * j + rt * jt) / I, o = -(vx * nx + vy * ny), need = vn * .35; if (o < need) { vx -= (need - o) * nx; vy -= (need - o) * ny; }
    c.out = {vx, vy, w: clamp(w, -SET.maxSpin, SET.maxSpin)}; c.slide = .5;
  }
  const v = clamp(vn / 500, .12, 1); puff(nx, ny, e, vn); play('land', v, kind === 'paws' ? 1.1 : .85);
  if (kind === 'nose' && vn > 90) { play('clunk', .3 + .4 * v, 1.2); play('yip', .3 + .35 * v); }
  if ((kind === 'back' || kind === 'bum') && vn > 330 && Math.random() < .5) play('yip', .3 + .4 * v);
}
function bounce(dt) {
  const c = d.clip, m = FRAMES[c.kind]; c.t += dt * m.fps; let f = Math.floor(c.t);
  if (!c.done) {                                                        // reaching for it
    f = Math.min(f, m.hit - 1); d.x += d.vx * dt; d.y += d.vy * dt;
    if (c.kind === 'paws') d.a += wrap(c.a - d.a) * (1 - Math.exp(-dt * 14)); else d.a += d.w * dt;
    const e = edges(pick(c.kind, f)); if (nextWallGap(c, e) <= 0) { hit(c); c.t = f = m.hit; } else { inside(e); show(c.kind, f); return; }
  }
  if (f >= m.n) { d.clip = null; d.ph = 0; d.look = c.kind === 'paws' ? 'fly' : 'float'; d.mix = 0; d.saw = Math.random() < SET.sawIt; return free(0); }
  if (f < m.go) {                                                       // on the wall
    if (c.kind === 'paws') d.a += wrap(c.a - d.a) * (1 - Math.exp(-dt * 30)); else d.a += c.out.w * .4 * dt;
    d.x += c.out.vx * c.slide * dt * Math.abs(c.ny); d.y += c.out.vy * c.slide * dt * Math.abs(c.nx);
    const e = edges(pick(c.kind, f)); inside(e); against(c.nx, c.ny, e, Math.max(c.speed, 200) * dt); show(c.kind, f); return;
  }
  if (!c.left) { c.left = true; d.vx = c.out.vx; d.vy = c.out.vy; d.w = c.out.w; if (c.kind === 'paws' && c.speed > 220) play('whoosh', .35); }
  move(dt); const e = edges(pick(c.kind, f)), n = nextWall(e);
  if (n && n[0] <= 0) {                                                 // a corner: he glances off the second wall in the same pose
    const [, nx, ny] = n, vn = d.vx * nx + d.vy * ny; d.vx -= 1.85 * vn * nx; d.vy -= 1.85 * vn * ny; if (vn > 40) { play('land', clamp(vn / 600, .1, .8), 1.1); puff(nx, ny, e, vn); }
  }
  inside(e); show(c.kind, f);
}
const nextWallGap = (c, e) => c.nx < 0 ? d.x + e.l : c.nx > 0 ? W - d.x - e.r : c.ny < 0 ? d.y + e.t : H - d.y - e.b;
function start(n, now) {
  const [t, nx, ny] = n, a = d.a + d.w * Math.max(0, t), kind = part(nx, ny, a), g = pawsAt(nx, ny);
  d.swim = null; d.clip = {kind, nx, ny, t: now ? FRAMES[kind].hit : 0, a: d.a + wrap(g - d.a)}; if (now) hit(d.clip); bounce(0);
}

// ---------------------------------------------------------------- floating free
function move(dt) {
  const k = Math.exp(-dt * SET.airDrag); d.vx *= k; d.vy *= k; d.w *= Math.exp(-dt * (Math.abs(d.w) > 3 ? .5 : .12)); d.x += d.vx * dt; d.y += d.vy * dt; d.a += d.w * dt;
}
function show(set, f) { d.set = set; d.f = f; }
function free(dt) {
  move(dt); const v = Math.hypot(d.vx, d.vy), fast = v > SET.flyFrom || Math.abs(d.w) > 3.4, slow = v < SET.floatUnder && Math.abs(d.w) < 2.4;
  // slow for a while: he paddles until he's upright, later he swims a little by himself
  d.slow = v < 75 && Math.abs(d.w) < 1.6 ? d.slow + dt : 0;
  if (!d.swim && d.slow > SET.swimAfter) {
    const off = Math.abs(wrap(d.a));
    if (off > .3) d.swim = {t: 0, up: true};
    else { d.rest -= dt; if (d.rest < 0) { const r = d.x < W * .3 ? true : d.x > W * .7 ? false : Math.random() < .5; d.right = r; d.swim = {t: 0, len: rnd(1.6, 2.8), up: false, to: rnd(-9, 9)}; } }
  }
  if (d.swim) {
    const s = d.swim; s.t += dt; const e = wrap(d.a); d.w += (-e * 5 - d.w * 3.4) * dt;
    if (s.up) { d.vx *= Math.exp(-dt * .5); d.vy *= Math.exp(-dt * .5); } else { d.vx += ((d.right ? 34 : -34) - d.vx) * dt * .9; d.vy += (s.to - d.vy) * dt * .8; }
    if (!s.end && s.t > .9 && (s.up ? Math.abs(e) < .08 && Math.abs(d.w) < .25 : s.t > s.len)) s.end = s.t;
    if (s.end && s.t > s.end + .25) { d.swim = null; d.ph = 0; d.look = 'float'; d.slow = SET.swimAfter; d.rest = rnd(4, 8); }
    else { d.ph = (d.ph + dt * 1.45) % 1; const p = [s.t < .22 || s.end ? 'pad0' : 'paddle', Math.floor(d.ph * 12)]; if (touch(...p)) return; return; }
  } else if (d.slow > SET.swimAfter) d.w += (-wrap(d.a) * .5 - d.w * .7) * dt + Math.sin(performance.now() / 1300) * .1 * dt;
  if (fast) d.look = 'fly'; else if (slow) d.look = 'float';
  d.mix = clamp(d.mix + (d.look === 'fly' ? dt : -dt) / .22, 0, 1); d.ph = (d.ph + dt * (.25 + .85 * d.mix)) % 1;
  const p = d.mix > .7 ? ['fly', Math.floor(d.ph * 8)] : d.mix > .15 ? ['mid', Math.floor(d.ph * 8)] : ['float', Math.floor(d.ph * 16)];
  if (p[0] === 'float' && p[1] === 4 && d.ph * 16 % 1 < .5) { p[0] = 'blink'; p[1] = 0; }
  touch(...p);
}
function touch(set, f) {                                                // shows this picture, or starts a bounce
  const e = edges(pick(set, f)), n = nextWall(e);
  if (n) {
    const [t, nx, ny] = n, vn = d.vx * nx + d.vy * ny, g = wrap(pawsAt(nx, ny) - d.a), kind = part(nx, ny, d.a + d.w * Math.max(0, t));
    if (vn > SET.softHit) {
      if (d.saw && t < SET.lookAhead && t > .1 && Math.abs(g) < 1.9 && !d.swim) d.w += (clamp(g / t, -6, 6) - d.w) * .14;
      if (t <= FRAMES[kind].hit / FRAMES[kind].fps + .02 + (kind === 'paws' ? 14 / vn : 0)) { start(n, t <= 0); return true; }
    } else if (t <= 0) { d.vx -= 1.8 * vn * nx; d.vy -= 1.8 * vn * ny; d.w *= .6; if (vn > 14) play('land', .08, 1.3); if (d.swim && !d.swim.up) d.right = nx < 0; }
  }
  inside(e); show(set, f); return false;
}

// ---------------------------------------------------------------- in your hand
function scruff(a = d.a) { const s = gravity ? HANG : SCRUFF; return rot(d.right ? -s[0] : s[0], s[1], a); }
function held(dt) {
  const h = hand, f = Math.exp(-dt / .1); h.ox *= f; h.oy *= f; const gx = h.x / S + h.ox, gy = h.y / S + h.oy;
  if (dt > 0) {
    const k = 1 - Math.exp(-dt / .035), nx = h.vx + ((gx - h.gx) / dt - h.vx) * k, ny = h.vy + ((gy - h.gy) / dt - h.vy) * k, ax = (nx - h.vx) / dt, ay = (ny - h.vy) / dt; h.vx = nx; h.vy = ny; h.gx = gx; h.gy = gy;
    if (!gravity) {                                                     // his body trails behind the hand and swings on past it: nothing pulls him down
      const s = scruff(), bx = -s[0], by = -s[1], fx = -ax * .8 - (nx - d.w * by) * 7, fy = -ay * .8 - (ny + d.w * bx) * 7; d.w += (bx * fy - by * fx) / (SET.inertia + bx * bx + by * by) * dt; d.w *= Math.exp(-dt * 1.1); d.w = clamp(d.w, -14, 14); d.a += d.w * dt;
    } else d.a = 0;
  }
  const s = scruff(); d.x = h.gx - s[0]; d.y = h.gy - s[1]; h.sp = (h.sp || 0) + (Math.hypot(h.vx, h.vy) - (h.sp || 0)) * Math.min(1, dt * 9);
  d.ph = (d.ph + dt * (.25 + Math.min(1, h.sp / 400))) % 1;
  const p = gravity ? ['dragged_loop', Math.floor(performance.now() / 125) % 8] : h.sp > 330 ? ['pull2', Math.floor(d.ph * 8)] : h.sp > 110 ? ['pull1', Math.floor(d.ph * 8)] : ['float', Math.floor(d.ph * 16)];
  inside(edges(pick(...p))); show(...p);
}
function grab(x, y) {
  const s = scruffAfter(); hand = {x, y, ox: d.x + s[0] - x / S, oy: d.y + s[1] - y / S, vx: 0, vy: 0, trail: [[performance.now(), x, y]]}; hand.gx = x / S + hand.ox; hand.gy = y / S + hand.oy;
  d.mode = 'held'; d.clip = d.swim = null; d.slow = 0; d.vx = d.vy = 0; $('hint').style.opacity = 0; play('yip', .45);
}
const scruffAfter = () => scruff();
function letGo() {
  const h = hand, now = performance.now(), old = h.trail.find(q => now - q[0] < 70) || h.trail[h.trail.length - 1], t = Math.max(.016, (now - old[0]) / 1000);
  let vx = (h.x - old[1]) / S / t, vy = (h.y - old[2]) / S / t; const v = Math.hypot(vx, vy), k = v > SET.maxThrow ? SET.maxThrow / v : 1; hand = null;
  if (gravity) { d.mode = 'fall'; d.vx = 0; d.vy = 0; d.w = 0; play('whoosh', .4); return; }
  const s = scruff(); d.w = clamp(d.w, -SET.maxSpin, SET.maxSpin); d.vx = vx * k + d.w * s[1] * .5; d.vy = vy * k - d.w * s[0] * .5; d.mode = 'free'; d.look = v > SET.flyFrom ? 'fly' : 'float'; d.mix = 0; d.saw = Math.random() < SET.sawIt; if (v > 250) play('whoosh', clamp(v / 900, .3, .8));
}

// ---------------------------------------------------------------- gravity on and off
function falling(dt) {
  const e0 = wrap(d.a); d.a = e0; d.w += (-e0 * 160 - d.w * 24) * dt; d.a += d.w * dt; d.vy += SET.gravity * dt; d.vx *= Math.exp(-dt * 3); d.x += d.vx * dt; d.y += d.vy * dt; d.ph = (d.ph + dt * 1.2) % 1;
  const up = Math.abs(d.a) < .1, p = up ? ['fall_loop', Math.floor(performance.now() / 90) % 4] : ['fly', Math.floor(d.ph * 8)], e = edges(pick(...p));
  if (up && d.y + e.b >= H) { d.a = d.w = d.vx = d.vy = 0; d.y = H - FEET; d.mode = 'land'; d.t = 0; play('land', .8); puff(0, 1, {pb: 0}, 200); show('land', 0); return; }
  if (d.y + e.b > H) d.vy = 0; inside(e); show(...p);
}
function lift(dt) {
  d.t += dt; const g = d.t - .3, f = g < 0 ? 0 : 1 + Math.floor(g * 16), u = clamp(g / 1.9, 0, 1); d.y = H - FEET - 44 * u * u * (2 - u);
  if (f >= FRAMES.lift.n) { d.mode = 'free'; d.ph = 0; d.look = 'float'; d.mix = 0; d.vy = -20; d.vx = rnd(-6, 6); d.w = 0; d.slow = 0; free(0); return; }
  show('lift', f);
}
function setGravity(on) {
  gravity = on; $('grav').textContent = 'Gravity: ' + (on ? 'on' : 'off'); $('grav').setAttribute('aria-pressed', on);
  if (hand) { const s = scruff(); hand.ox = hand.gx - hand.x / S; hand.oy = hand.gy - hand.y / S; if (on) d.a = d.w = 0; return; }
  if (on) { if (d.mode !== 'idle' && d.mode !== 'land') { if (d.clip && !d.clip.left && d.clip.out) { d.vx = d.clip.out.vx * .4; d.w = 0; } d.clip = d.swim = null; d.mode = 'fall'; } }
  else if (d.mode === 'fall') { d.mode = 'free'; d.look = 'float'; d.slow = 0; }
  else { d.mode = 'lift'; d.t = 0; play('yip', .25, 1.1); }
}
function toss() {
  if (gravity) setGravity(false); if (hand) return;
  const a = rnd(0, TAU), v = rnd(380, 720); d.clip = d.swim = null; d.mode = 'free'; d.vx = Math.cos(a) * v; d.vy = Math.sin(a) * v * .8; if (d.y > H - 45) d.vy = -Math.abs(d.vy) - 80; d.w = rnd(-6, 6); d.slow = 0; d.saw = Math.random() < SET.sawIt; $('hint').style.opacity = 0; play('whoosh', .6);
}

// ---------------------------------------------------------------- every screen refresh
let last = 0;
function step(dt) {
  if (d.mode === 'held') held(dt);
  else if (d.mode === 'free') d.clip ? bounce(dt) : free(dt);
  else if (d.mode === 'fall') falling(dt);
  else if (d.mode === 'lift') lift(dt);
  else if (d.mode === 'land') { d.t += dt; const f = Math.floor(d.t * 8); if (f >= FRAMES.land.n) { d.mode = 'idle'; d.t = 0; show('idle_loop', 0); } else show('land', f); }
  else { d.t += dt; d.y = H - FEET; show('idle_loop', Math.floor(d.t * 8) % FRAMES.idle_loop.n); }
  for (const b of bits) { b.x += b.vx * dt; b.y += b.vy * dt; b.vx *= Math.exp(-dt * 2); b.vy *= Math.exp(-dt * 2); b.left -= dt; } bits = bits.filter(b => b.left > 0);
}
function loop(now) {
  let dt = Math.min(.05, (now - last) / 1000 || 0); last = now;
  while (dt > 0) { const q = Math.min(dt, 1 / 120); step(q); dt -= q; }
  draw(pick(d.set, d.f)); requestAnimationFrame(loop);
}

// ---------------------------------------------------------------- the monitor
function paper() {                                                      // the moon, in big pixels, with the Earth over it
  const z = 4, w = Math.ceil(scr.clientWidth / z), h = Math.ceil((scr.clientHeight - SET.bar) / z), g = wall.getContext('2d'); wall.width = w; wall.height = h; wall.style.cssText = `width:${w * z}px;height:${h * z}px;image-rendering:pixelated`;
  let seed = 7; const R = () => (seed = seed * 16807 % 2147483647) / 2147483647, dot = (c, x, y, p = 1, q = 1) => { g.fillStyle = c; g.fillRect(Math.round(x), Math.round(y), p, q); };
  ['#0c1024', '#10152d', '#151b38', '#1b2244'].forEach((c, i) => dot(c, 0, h * i * .2, w, h));
  for (let i = 0; i < w * h / 170; i++) dot(R() < .2 ? '#ffffff' : R() < .5 ? '#8f9bc8' : '#56608f', R() * w, R() * h * .8);
  const ex = w * .8, ey = h * .27, er = Math.round(Math.min(w * .13, h * .13)), land = (u, v) => Math.sin(u * 4 + 1) + Math.sin(v * 5 + u * 2) + Math.sin(u * 9 - v * 7) * .5;
  for (let y = -er; y <= er; y++) for (let x = -er; x <= er; x++) if (x * x + y * y <= er * er) { const u = x / er, v = y / er, dark = u * .7 + v * .7 > .42, l = land(u, v) > .75, c = Math.sin(v * 9 + Math.sin(u * 4 + 1) * 1.5) > .75 && Math.sin(u * 7 + v * 6 + 2) > .25; dot(c ? (dark ? '#8ea3c4' : '#f2f7ff') : l ? (dark ? '#2f6a55' : '#58a868') : dark ? '#1f4f94' : '#3a86d6', ex + x, ey + y); }
  const top = x => h * (.84 - .025 * Math.sin(x / w * 5 + 1) - .012 * Math.sin(x / w * 13));
  for (let x = 0; x < w; x++) { const y = Math.round(top(x)); dot('#c3c7d2', x, y, 1, h); dot('#e3e6ee', x, y, 1, 1); dot('#a9aebd', x, y + (h - y) * .5 + Math.sin(x / 17) * 2, 1, h); }
  for (let i = 0; i < w / 14; i++) { const x = R() * w, y = top(x) + 5 + R() * (h * .16 - 6), k = (y - h * .8) / (h * .2), p = Math.round(3 + R() * 6 + 7 * k), q = Math.max(1, Math.round(p * .22)); for (let j = -q; j <= q; j++) { const m = Math.round(p * Math.sqrt(1 - j * j / (q + .5) ** 2)); dot(j < 0 ? '#7f8597' : '#949aab', x - m, y + j, 2 * m, 1); } dot('#eceef4', x - p * .7, y + q + 1, Math.round(p * 1.4), 1); }
}
function size() {
  dpr = devicePixelRatio || 1; const small = Math.min(scr.clientWidth, scr.clientHeight) < 480; S = Math.max(1, Math.round((small ? 1.5 : SET.scale) * dpr)); cv.width = Math.round(scr.clientWidth * dpr); cv.height = Math.round(scr.clientHeight * dpr);
  W = cv.width / S; H = (cv.height - Math.round(SET.bar * dpr)) / S; paper(); if (img.idle_loop) inside(edges(pick(d.set, d.f)));
}
const at = e => { const r = cv.getBoundingClientRect(); return [(e.clientX - r.left) * dpr, (e.clientY - r.top) * dpr]; };
const over = ([x, y]) => { const e = edges(pick(d.set, d.f)), u = x / S - d.x, v = y / S - d.y, m = 5; return u > e.l - m && u < e.r + m && v > e.t - m && v < e.b + m; };
cv.addEventListener('pointerdown', e => { wake(); const p = at(e); if (over(p)) { cv.setPointerCapture(e.pointerId); grab(...p); cv.style.cursor = 'grabbing'; } });
cv.addEventListener('pointermove', e => { const p = at(e); if (hand) { hand.x = p[0]; hand.y = p[1]; hand.trail.push([performance.now(), ...p]); if (hand.trail.length > 40) hand.trail.shift(); } else cv.style.cursor = over(p) ? 'grab' : ''; });
for (const n of ['pointerup', 'pointercancel']) cv.addEventListener(n, () => { if (hand) { letGo(); cv.style.cursor = ''; } });
$('grav').onclick = () => { wake(); setGravity(!gravity); }; $('toss').onclick = () => { wake(); toss(); };
$('snd').onclick = () => { sound = !sound; wake(); $('snd').textContent = 'Sound: ' + (sound ? 'on' : 'off'); $('snd').setAttribute('aria-pressed', sound); };
addEventListener('resize', size);
size();
Promise.all(Object.keys(FRAMES).map(n => new Promise((ok, no) => { const i = img[n] = new Image(); i.onload = ok; i.onerror = no; i.src = n + '.png'; }))).then(() => {
  d.x = W / 2; d.y = H - FEET; requestAnimationFrame(t => { last = t; loop(t); }); if (!calm) setTimeout(() => { if (gravity && d.mode === 'idle') setGravity(false); }, 900);
}).catch(() => { $('hint').textContent = 'His pictures did not load. Reload the page.'; });
window.zero = {d, step, pick, edges, setGravity, size: () => [W, H, S]};

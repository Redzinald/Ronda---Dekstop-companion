// How the trick signs behave, copied from the preview page (claude.ai artifact "Grown Ronda trick messages"): draw() has the ground,
// the sign, the clods and the falling nail; react() what he does meanwhile. For reading, not run by the app. Picture names there are the
// preview's; the app's are in Sprites/trick_sign.json. glad_taps = sign_glad, glad_over = sign_glad_over, sad_sign = sign_sad, sad_over = sign_sad_over.
const $ = id => document.getElementById(id), calm = matchMedia('(prefers-reduced-motion:reduce)').matches;
const TRICKS = { paw: 'Give paw', spin: 'Spin', roll: 'Roll over', five: 'High five', flip: 'Backflip', kiss: 'Kiss' };
const FRAME = 1000 / 32, SHAKE = 36, LEAD = 26;             // frames the ground shakes before anything shows; it starts LEAD frames before his clip ends
// his pixels under its place: three heaves with a rest after each, a little too high, down
const RISE = [130, 125, 119, 114, 110, 109, 110, 111, 111, 110, 104, 96, 86, 78, 72, 70, 70, 72, 73, 73, 72, 66, 56, 44, 32, 20, 10, 3, -2, -4, -4, -3, -1, 0, 1, 0];
const DROP = [0, 1, 4, 9, 16, 25, 36, 49, 64, 81, 100, 121, 134], STAY = 5000;   // it just falls, faster and faster, 5 s after it's up
// the strip of earth, his pixels under its full height: it swells in jerks, then sinks back once the boards are out
const EARTHUP = [16, 14, 12, 11, 12, 12, 11, 10, 9, 9, 10, 10, 9, 8, 7, 7, 8, 8, 7, 6, 5, 5, 6, 6, 5, 4, 3, 3, 4, 4, 3, 2, 1, 1, 2, 1, 0, 0, 0, 0, 0, 0, 0, 1, 1, 2, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16];
const BURSTS = [[6, 50, 5, 1], [13, 65, 7, 1], [19, 80, 8, 1], [25, 95, 10, 1], [31, 105, 11, 1], [SHAKE, 120, 9], [SHAKE + 10, 135, 9], [SHAKE + 21, 160, 12]];   // clods: at frame, how fast, how many, all along
const ROS = [0, 1, 1, 2, 2, 2, 2, 2, 2, 2, 2, 2, 3, 4, 5, 6, 7, 2], SLIP = 60, SLIPS = 380;
const H = 350, FLOOR = 322, H_SIGN = [128, 134];   // failed: 5 over the boards, 52 of boards, 71 of posts; learned: 5, 48, 81
const WIDE = [184, 179], POSTS = w => [5, w - 15], EARTH = { day: ['#5f3d25', '#462b17', '#6d4a2e'], night: ['#33263a', '#231929', '#3e2f45'] };
let D, sheet, M, art, trick = 'paw', way = 'glad_taps', look = 'day', last = 0;
const scenes = [{ good: 1, cv: $('ok') }, { good: 0, cv: $('no') }];

function start(s) {
  s.q = D.clips[trick + (s.good ? '_ok' : '')]; let t = 0; s.end = s.q.ms.map(m => t += m); s.len = t; s.go = t - LEAD * FRAME;
  s.t = calm ? t + 5000 : 0; s.out = null;
}
const reset = () => { if (D) scenes.forEach(start); };
for (const k in TRICKS) { const b = document.createElement('button'); b.id = k; b.textContent = TRICKS[k]; b.setAttribute('aria-pressed', k === trick); b.onclick = () => { trick = k; mark('tricks', k); reset(); }; $('tricks').append(b); }
function mark(g, id) { for (const b of $(g).children) b.setAttribute('aria-pressed', b.id === id); }
for (const l of ['day', 'night']) $(l).onclick = () => { look = l; mark('looks', l); };
$('again').onclick = reset;

// the picture of a clip at a moment; null when it's over
function pick(n, t, loop) {
  const c = D.clips[n], all = c.ms.reduce((a, m) => a + m, 0); if (t >= all && !loop) return null; t = Math.max(0, t) % all;
  let i = 0; while (i < c.s.length - 1 && (t -= c.ms[i]) >= 0) i++; return c.s[i];
}
// what he does after his clip: breathes while the sign comes up, then he's glad, or a little sad
function react(s) {
  const up = s.t - s.go - (SHAKE + RISE.length) * FRAME;
  if (s.good) {                                                          // the rosette pops: hooray! He's sitting under it when the sign drops
    if (up < 200) return pick('idle', s.t - s.len, true);
    if (s.out === null) return pick(way, up - 200) ?? D.clips[way].s.at(-1);
    return pick('glad_over', s.out) ?? pick('idle', s.out - 59 * FRAME, true);
  }
  if (up < 0) return pick('idle', s.t - s.len, true);
  if (s.out === null) return pick('sad_sign', up) ?? D.clips.sad_sign.s.at(-1);
  return pick('sad_over', s.out) ?? pick('idle', s.out - 2375, true);
}
function draw(s) {
  const css = s.cv.clientWidth, dpr = Math.min(3, devicePixelRatio || 1), k = Math.min(1, css / 440), W = css / k;
  const w = Math.round(css * dpr), h = Math.round(H * k * dpr);
  if (s.cv.width !== w || s.cv.height !== h) { s.cv.width = w; s.cv.height = h; }
  const g = s.cv.getContext('2d'), z = k * dpr; g.setTransform(z, 0, 0, z, 0, 0); g.imageSmoothingEnabled = false;
  const n = look === 'night', hill = (c, x, r, y) => { g.fillStyle = c; g.beginPath(); g.ellipse(x, y + r, r * 2.4, r, 0, 0, 7); g.fill(); };
  g.fillStyle = n ? '#232c47' : '#9cc6da'; g.fillRect(0, 0, W, H);
  hill(n ? '#2b3757' : '#86b6c4', W * .78, 190, 120); hill(n ? '#30405f' : '#74a7a6', W * .12, 160, 165);
  // the dog's place
  let i = 0; while (i < s.q.s.length - 1 && s.t >= s.end[i]) i++;
  const xs = s.q.x, wall = trick === 'flip', half = Math.round(W / 4), off = wall ? 0 : half - 48 - (xs ? xs[xs.length - 1] : 0);
  const mid = wall ? xs[xs.length - 1] + 48 : half;
  const dt = s.t - s.go, sw = WIDE[s.good], sx = Math.round(Math.max(4, Math.min(W / 2 - sw - 4, mid - sw / 2))) * 2;
  const pic = (key, x, y) => { const m = M[key]; g.drawImage(art, m[0], m[1], m[2], m[3], x, y, m[2], m[3]); };
  let hop = 0;
  if (dt > 0) {
    const F = Math.floor(dt / FRAME), f = F - SHAKE, o = Math.floor(s.out / FRAME), still = s.out === null;
    const dy = still ? RISE[Math.max(0, Math.min(f, RISE.length - 1))] : DROP[Math.min(DROP.length - 1, o)];
    const heave = still ? f >= 0 && f < 32 && Math.abs(RISE[f] - RISE[f - 1 < 0 ? 0 : f - 1]) > 2 : false;      // it's being pushed
    const shaking = !calm && (still ? F < SHAKE || heave : o > 10 && o < 17), tick2 = Math.floor((still ? F : o) / 2);
    const jx = shaking ? [1, -1, 0, 1, -1][tick2 % 5] : 0;                                                  // the earth trembles
    if (shaking && (still ? F > 5 : true)) hop = [0, 1, 0, 0, 1][tick2 % 5] * (still && F > 18 && F < SHAKE ? 2 : 1);                                    // and so does he
    const y = FLOOR - H_SIGN[s.good] * 2 + dy * 2, up = dt - (SHAKE + RISE.length) * FRAME, X = sx + (heave && !calm ? jx * 2 : 0);
    g.save(); g.beginPath(); g.rect(0, 0, W, FLOOR); g.clip();
    if (f >= 0 || !still) {
    pic(`${trick}_${s.good}_${look}`, X, y); pic(`name_${trick}_${look}`, X + 136, y + 17);
    const px = X + 32 - 10, py = y + 20 - 8;
    if (s.good) { pic(`${trick}_good_${look}`, px, py); if (up > 200) pic('ros' + ROS[Math.min(ROS.length - 1, Math.floor((up - 200) / 50))], X + 262, y + 14); }
    else {
      pic(`${trick}_bad${Math.max(0, Math.min(5, Math.floor((up - SLIPS) / SLIP)))}_${look}`, px, py);
      const n = (up - SLIPS) / 1000;                                   // the nail that let go: falls, bounces once, lies there
      if (n > 0) {
        const G = 420, h0 = 113, t1 = Math.sqrt(2 * h0 / G), t2 = .34, a = Math.min(n, t1), c = Math.max(0, Math.min(n - t1, t2));
        const h = n < t1 ? h0 - G * a * a / 2 : c < t2 ? G / 2 * c * (t2 - c) : 0;
        pic('nail' + (n > t1 + t2 ? 2 : Math.floor(n * 14) % 4), sx + 2 * Math.round(55 - 20 * (a + c)), FLOOR - 14 - 2 * Math.round(h) + (still ? 0 : dy * 2));
      }
    }
    }
    // the earth it comes out of
    const low = still ? (F < SHAKE ? 13 : Math.max(0, 9 - f * 2)) : Math.max(0, (o - 13) * 2);
    const strip = M[`ridge${s.good}_${look}`], base = still ? F < EARTHUP.length ? EARTHUP[F] : 16 : o > 9 ? 7 + Math.max(0, o - 14) * 2 : 16, amp = shaking ? still && F < SHAKE ? 1 + F / 18 : 1.6 : 0;
    if (base < 16) for (let i = 0; i < strip[2]; i += 8) {                 // every slice jumps by itself
      const j = Math.sin(i * 1.7 + tick2 * 2.3) * amp, e = Math.max(0, Math.min(16, Math.round(base + j)));
      const w = Math.min(8, strip[2] - i); if (e < 16) g.drawImage(art, strip[0] + i, strip[1], w, 32 - e * 2, sx - 4 + i + jx * 2, FLOOR - 32 + e * 2, w, 32 - e * 2);
    }
    POSTS(sw).forEach((x, j) => {
      pic(`ground${s.good}${j}_${look}`, sx + x * 2 - 20 + jx * 2 * (j ? -1 : 1), FLOOR - 26 + low * 2);
      if (!calm) (still ? BURSTS : [[9, 125, 10], [11, 90, 8, 1]]).forEach(([at, v0, n, all], k) => {                       // clods fly
        for (let c = 0; c < n; c++) {
          const r = (c * 37 + k * 53 + j * 29) % 60 / 60, q = ((still ? dt : s.out) - at * FRAME) / 1000 - c % 3 * .03, v = v0 * (.55 + .45 * r), h = v * q - 210 * q * q, m = (c + k) % n - (n - 1) / 2;
          const from = all ? (j + (c + r) / n) * (sw - 12) / 2 + 6 : x + 5 + m * 1.2;
          if (q > 0 && h > 0) { g.fillStyle = EARTH[look][c % 3]; g.fillRect(sx + 2 * Math.round(from + m * (9 + v0 / 12) * q * (all ? .6 : 1.6)), FLOOR - 2 * Math.round(h) - (all ? 12 : 6), c % 2 ? 4 : 2, c % 3 ? 4 : 2); }
        }
      });
    });
    g.restore();
  }
  g.fillStyle = n ? '#141828' : '#eef3f5'; g.fillRect(0, FLOOR, W, H - FLOOR);
  g.fillStyle = n ? '#3f86c9' : '#2f78bd'; for (const [a, b] of [[0, 0], [7, 0], [0, 7], [7, 7]]) g.fillRect(Math.round(W / 2) - 60 + a, FLOOR + 7 + b, 6, 6);
  ['#e0a23c', '#5fb35a', '#d8433a'].forEach((c, j) => { g.fillStyle = c; g.fillRect(Math.round(W / 2) - 32 + j * 26, FLOOR + 7, 13, 13); });
  // turned: after the backflip he faces away from the wall, and everything he does next is mirrored
  const put = (id, a, b, turned) => {
    const [u, v, p, q, ox, oy] = D.s[id], x = Math.round(a + off) * 2, y = FLOOR + 2 + Math.round(b + oy - 93) * 2;
    if (!turned) return g.drawImage(sheet, u, v, p, q, x + ox * 2, y, p * 2, q * 2);
    g.save(); g.translate(x + 192, 0); g.scale(-1, 1); g.drawImage(sheet, u, v, p, q, ox * 2, y, p * 2, q * 2); g.restore();
  };
  if (s.t > s.len) put(react(s), xs ? xs[xs.length - 1] : 0, -hop, wall && !s.good);
  else { const up = s.q.h ? s.q.h[i] : 0, p = s.q.p && s.q.p[i]; put(s.q.s[i], xs ? xs[i] : 0, up > 0 ? -up : -hop); if (p) put(p[0], p[1], p[2]); }
  if (trick === 'spin' && !s.good && s.t < 6000) {                                    // the raven: its middle over him on his frame 54
    const t = s.t / FRAME, x = 50 + (t - 54) * 4.3, y = 30 + 9 * Math.exp(-(((x - 50) / 70) ** 2)) - 49;
    const [u, v, p, q, ox, oy] = D.s[D.clips.raven.s[Math.floor(t) % 10]]; g.drawImage(sheet, u, v, p, q, Math.round(x + off - 36 + ox) * 2, FLOOR - 184 + Math.round(y - 40 + oy) * 2, p * 2, q * 2);
  }
}
window.msg = { at(ms) { last = 1e15; for (const s of scenes) { s.out = null; s.t = s.go + ms; draw(s); } }, sink(ms) { last = 1e15; for (const s of scenes) { s.t = s.go + 7250; s.out = ms; draw(s); } } };   // to look at one moment
function tick(now) {
  if (last === 1e15) return; const dt = Math.min(80, now - last); last = now;
  for (const s of scenes) {
    if (s.out === null) { s.t += dt; if (!calm && s.t > s.go + (SHAKE + RISE.length) * FRAME + STAY) s.out = 0; }
    else if ((s.out += dt) > 3400) start(s);                               // the preview begins again
    draw(s);
  }
  requestAnimationFrame(tick);
}
(async () => {
  sheet = new Image(); sheet.src = 'dog.png'; art = new Image(); art.src = 'msg.png';
  [D, M] = await Promise.all(['clips.json', 'msg.json'].map(async f => (await fetch(f)).json()));
  await Promise.all([sheet.decode(), art.decode()]);
  reset(); requestAnimationFrame(t => { last = t; tick(t); });
})();

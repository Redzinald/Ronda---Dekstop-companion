/* The rulebook's animations, 32 frames a second (31.25 ms), the same tick as the app.
   Everything is in screen pixels; the book's own art is 2 x 2 of them. No library.
   ask -> drop from the sky (seen from above) + dust all around -> open -> turn (any page to any page) -> close -> eaten */
const FPS = 32, W = 960, H = 820;
const T = {                      // lengths in frames
  press: 5, fall: 15, settle: 12, wait: 7, open: 22, collar: 9,
  turn: 15, stagger: 4,          // one page; jumps turn up to 3 pages, each starting a little later
  close: 18, hold: 13,
  bites: [10, 9, 9, 9, 9, 10, 12, 9, 9, 8, 9],           // from one bite to the next, a dog's pace
  last: 6, tag: 18, dust: 20                             // the tag is left over for a moment, then it fades away where it lies
};
const OX = 128, OY = 150;        // where the open book lies, its middle is the middle of the screen
const CX = 296;                  // where the closed book lies
const SP = 352;                  // the spine, inside the open book
const LID = { x: 16, w: 328, y: 20, h: 408 };          // the lid in front.png
const HALF = { w: 344, y: 20, h: 440 };                // one side of the open book
const PAGE = { w: 316, y: 28, h: 398 };                // one sheet of paper
const EYE = 1500, MIDY = 234;                          // how far away you look from: things that come up get bigger

const NAMES = ['cover', 'front', 'strap', 'tag', 'mask', 'eaten', 'dust', 'ask', 'p0n', ...Array.from({ length: 10 }, (_, i) => 'p' + i)];
const img = {};
const cv = document.getElementById('stage'), g = cv.getContext('2d');
const layer = (w, h) => { const c = document.createElement('canvas'); c.width = w; c.height = h; const x = c.getContext('2d'); x.imageSmoothingEnabled = false; return x; };
const leafG = layer(W, H), baseG = layer(760, 468);
const sheet = [];                // the paper alone, per spread
g.imageSmoothingEnabled = false;

const S = { view: 'none', page: 0, tagX: 0, hover: null, askFrame: 0, busy: false, next: null, tick: 0, lit: 0 };
const clamp = (v, a, b) => v < a ? a : v > b ? b : v;
const inOut = t => t < .5 ? 2 * t * t : 1 - (2 - 2 * t) ** 2 / 2;
const even = v => Math.round(v / 2) * 2;

/* ---- sound: one long recording, cut up by sounds.json (book_sounds.py). sound(name, how loud, in how many frames its moment has to come) ---- */
const A = { on: true, ctx: null, out: null, pcm: null, map: null, last: {}, log: [] };
const audio = Promise.all([fetch('sounds.json').then(r => r.json()), fetch('sounds.wav').then(r => r.arrayBuffer())]).then(([m, w]) => { A.map = m; A.pcm = new Int16Array(w, 44); }).catch(() => {});
function wake() {                                      // a page may only make sound after a press
  if (!A.pcm) return;
  if (!A.ctx) {
    A.ctx = new (self.AudioContext || self.webkitAudioContext)(); A.out = A.ctx.createGain(); A.out.gain.value = A.on ? 1.2 : 0; A.out.connect(A.ctx.destination);
    const b = A.ctx.createBuffer(1, A.pcm.length, 44100), f = b.getChannelData(0); for (let i = 0; i < A.pcm.length; i++) f[i] = A.pcm[i] / 32768; A.buf = b;
  }
  if (A.ctx.state !== 'running') A.ctx.resume();
}
function sound(name, loud = 1, ahead = 0, which = null) {
  if (!A.map) return;
  const all = A.map[name].at; let i = which ?? Math.floor(Math.random() * all.length); if (which === null && i === A.last[name]) i = (i + 1) % all.length; A.last[name] = i;        // never the same version twice in a row
  if (window.HOLD) A.log.push([S.tick, name, i, loud, ahead]);
  if (!A.on || !A.ctx) return;
  const [at, len, moment] = all[i], late = Math.min(.25, A.ctx.outputLatency || A.ctx.baseLatency || 0);       // what the speakers add
  let wait = ahead / FPS * slow - moment; if (wait > 0) wait = Math.max(0, wait - late);
  const skip = Math.max(0, -wait), s = A.ctx.createBufferSource(), v = A.ctx.createGain(), t = A.ctx.currentTime + Math.max(0, wait);
  s.buffer = A.buf; s.playbackRate.value = which !== null ? 1 : .97 + Math.random() * .06; v.gain.setValueAtTime(skip ? 0 : loud, t); if (skip) v.gain.linearRampToValueAtTime(loud, t + .03); s.connect(v); v.connect(A.out); s.start(t, at + skip, len - skip + .01);
  return s;
}

/* ---- drawing ---- */
function clear() {
  g.clearRect(0, 0, W, H);
}
function ask() {
  const draw = f => g.drawImage(img.ask, 0, 38 * f, 36, 38, 462, 766, 36, 38);
  draw(S.askFrame); if (S.lit && !S.askFrame) { const a = g.globalAlpha; g.globalAlpha = a * S.lit / 4; draw(1); g.globalAlpha = a; }     // the ? lights up in four steps
}
/* we look down from the sky: the higher the book, the further away and the softer its shadow */
function skyShadow(h) {                                // h 1 high .. 0 on the ground
  const dx = even(150 * h), dy = even(190 * h), n = 1 + Math.round(5 * h);
  g.fillStyle = `rgba(20,14,10,${(.30 - .20 * h) / n})`;
  for (let i = 0; i < n; i++) { const e = 10 * (n - 1) / 2 - 10 * i; g.fillRect(CX + 16 + dx - e, OY + 20 + dy - e, 344 + 2 * e, 436 + 2 * e); }
}
function collar(dy = 0) {
  g.drawImage(img.strap, OX + SP - 10, OY + 8 + dy);
  g.drawImage(img.tag, OX + SP - 28 + S.tagX, OY + 128 + dy);
}
function tabsOf(p, ox) { g.drawImage(img['p' + p], 682, 0, 78, 468, ox + 682, OY, 78, 468); }
function openBook(p) { g.drawImage(img['p' + p], OX, OY); collar(); }

/* a stiff or bent sheet that swings round the spine.
   phi(u): the angle at distance u (0..1) from the spine; 0 lies on the right, PI on the left.
   front is seen while it lies on the right, back once it lies on the left. */
function swing(phi, w, front, back, ox) {
  const N = Math.round(w / 2), xs = [0], zs = [0], ph = [];
  for (let i = 0; i < N; i++) {
    const a = phi((i + .5) / N); ph.push(a);
    xs.push(xs[i] + Math.cos(a) * w / N); zs.push(Math.max(0, zs[i] + Math.sin(a) * w / N));
  }
  const seg = [];
  for (let i = 0; i < N; i++) {
    const p0 = EYE / (EYE - zs[i]), p1 = EYE / (EYE - zs[i + 1]);
    seg.push({ i, x0: xs[i] * p0, x1: xs[i + 1] * p1, p: (p0 + p1) / 2, z: zs[i] + zs[i + 1], a: ph[i] });
  }
  seg.sort((a, b) => a.z - b.z);
  leafG.clearRect(0, 0, W, H);
  for (const s of seg) {
    const isFront = s.x1 >= s.x0, side = isFront ? front : back;
    let a = Math.round(Math.min(s.x0, s.x1)), b = Math.round(Math.max(s.x0, s.x1)); if (b <= a) b = a + 1;
    const u0 = s.i / N, y = OY + MIDY + (side.dy - MIDY) * s.p, h = side.dh * s.p;
    const sx = isFront ? side.x + u0 * side.w : side.x + side.w - (s.i + 1) / N * side.w;
    leafG.drawImage(side.img, sx, side.y, side.w / N, side.h, ox + SP + a, even(y), b - a, even(h));
    // light comes from the upper left: a sheet turned away from it gets darker, in a few clear steps
    const lit = isFront ? -.30 * Math.sin(s.a) : (.06 - .20 * Math.sin(s.a)), st = Math.round(lit * 26) / 26;
    if (st < 0) {
      leafG.globalCompositeOperation = 'source-atop'; leafG.fillStyle = `rgba(70,40,18,${-st})`;
      leafG.fillRect(ox + SP + a, 0, b - a, H); leafG.globalCompositeOperation = 'source-over';
    }
  }
  g.drawImage(leafG.canvas, 0, 0);
  return { x: seg.length ? xs[N] * EYE / (EYE - zs[N]) : 0, z: zs[N] };
}
/* the shadow a turning sheet throws on the page below */
function sheetShadow(x, lift) {
  const dir = x >= 0 ? 1 : -1, reach = Math.min(PAGE.w, Math.abs(x) + 46 * lift), a = .20 * lift;
  baseG.globalCompositeOperation = 'source-atop';
  for (let k = 0; k < 6; k++) {
    const w = even(reach * (1 - k * .06)); baseG.fillStyle = `rgba(70,40,18,${a / 6 + .012 * lift})`;
    baseG.fillRect(dir > 0 ? SP : SP - w, PAGE.y, w, PAGE.h);
  }
  baseG.globalCompositeOperation = 'source-over';
}

/* ---- the animations: every yield is one frame ---- */
function* dropBook() {
  sound('book_button'); S.askFrame = 2; for (let i = 0; i < T.press; i++) { clear(); ask(); yield; if (i === 2) S.askFrame = 0; }
  for (let i = 0; i < T.fall; i++) {                   // it drops past us and gets smaller, faster and faster, turning a little
    if (i === 0) sound('book_fall'); if (i === T.fall - 3) sound('book_drop', 1, 3, 0);
    const t = i / T.fall, h = 1 - (.3 * t + .7 * t * t), s = EYE / (EYE - 860 * h);
    clear(); ask(); g.globalAlpha = Math.min(1, (i + 1) / 4); skyShadow(h); flat(s, -.42 * h); g.globalAlpha = 1; yield;
  }
  const hit = [[.965, 0, 6], [.985, 0, -6], [1.03, .012, 4], [1.05, .018, -2], [1.045, .014, 0], [1.02, .006, 0], [.99, 0, 2], [1, 0, 0]];
  for (let i = 0; i < T.settle + T.wait; i++) {        // slaps down flat, one small hop; the slap shoots the dust out to all sides
    
    const [s, r, shake] = hit[Math.min(i, hit.length - 1)];
    clear(); if (s > 1) skyShadow((s - 1) * 1.2); flat(s, r, shake); dust(i); ask(); yield;
  }
  S.dust = T.settle + T.wait;
}
/* the closed book seen from above, bigger when it's closer to us */
function flat(s = 1, r = 0, sx = 0) {
  g.save(); g.translate(CX + 184 + sx, OY + 236); g.rotate(r); g.scale(s, s); g.drawImage(img.cover, -184, -236); g.restore();
}
/* the dust lies on the ground, on its own canvas under the book, so none of it can ever be on the book (dust.py). It flies further than the stage is big */
const dustG = document.getElementById('dust').getContext('2d'); dustG.imageSmoothingEnabled = false;
function dust(f) { dustG.clearRect(0, 0, 1440, 1100); if (f >= 0 && f < T.dust) dustG.drawImage(img.dust, 720 * (f % 5), 550 * Math.floor(f / 5), 720, 550, 0, 0, 1440, 1100); }

function lid(t, p, ox, tabs) {                         // t 0 closed .. 1 open, p: the pages that lie open
  const k = 1 - tabs;
  g.drawImage(img['p' + p], 697, 0, 63, 468, ox + 697 - even(60 * k), OY, 63, 468);       // the tabs slide out from under the pages
  g.drawImage(p ? img['p' + p] : img.p0n, SP, 0, 697 - SP, 468, ox + SP, OY, 697 - SP, 468);
  const a = Math.PI * t, w = LID.w + (HALF.w - LID.w) * t, hh = LID.h + (432 - LID.h) * t;
  if (t < .5) { g.fillStyle = `rgba(30,12,8,${.42 * (1 - t * 1.6)})`; g.fillRect(ox + SP, OY + PAGE.y, even(Math.min(PAGE.w, 330 * Math.cos(a) + 40)), PAGE.h); }
  swing(() => a, w, { img: img.front, x: LID.x, w: LID.w, y: LID.y, h: LID.h, dy: LID.y, dh: hh }, { img: img['p' + p], x: SP - HALF.w, w: HALF.w, y: HALF.y, h: HALF.h, dy: HALF.y, dh: HALF.h }, ox);
  if (Math.abs(Math.cos(a)) < .08) { g.fillStyle = '#5a1515'; g.fillRect(ox + SP - 4, OY - 20, 8, 508); }                 // its edge, when it stands up straight
}
function* openLid() {
  let d = S.dust || 99; sound('book_open', 1, T.open - 2);        // the lid lies flat two frames before the end
  for (let i = 1; i <= T.open; i++) {
    const t = inOut(i / T.open), ox = even(CX + LID.x - SP + (OX - (CX + LID.x - SP)) * t);
    clear(); lid(t, 0, ox, clamp((i - T.open * .55) / (T.open * .4), 0, 1)); dust(d++); ask(); yield;
  }
  const fall = [-150, -118, -76, -30, 6, 10, 4, -2, 0];
  for (const y of fall) { if (y === 6) sound('book_tag'); clear(); ask(); g.drawImage(img.p0, OX, OY); if (y < 0) { g.save(); g.beginPath(); g.rect(0, OY - 12, W, H); g.clip(); collar(y); g.restore(); } else collar(y); dust(d++); yield; }
  S.view = 'open'; S.page = 0;
}
function* turnTo(to) {
  const from = S.page, n = Math.min(3, Math.abs(to - from)), f = to > from ? 1 : -1, seq = Array.from({ length: n + 1 }, (_, i) => Math.round(from + (to - from) * i / n));
  const len = T.turn + (n - 1) * T.stagger, swingTag = [0, 2, 4, 4, 2, 0, -2, -4, -4, -2, 0, 2, 2, 0];
  const side = (p, right) => right ? { img: sheet[p], x: SP, w: PAGE.w, y: PAGE.y, h: PAGE.h, dy: PAGE.y, dh: PAGE.h } : { img: sheet[p], x: SP - PAGE.w, w: PAGE.w, y: PAGE.y, h: PAGE.h, dy: PAGE.y, dh: PAGE.h };
  for (let i = 1; i <= len; i++) {
    if ((i - 1) % T.stagger === 0 && (i - 1) / T.stagger < n) sound('book_page', n > 1 ? .75 : 1);
    const ts = seq.slice(1).map((_, k) => clamp((i - k * T.stagger) / T.turn, 0, 1));
    // what lies still: on the side the pages leave, the new spread; on the other side the old one
    const R = img['p' + (f > 0 ? to : from)], L = img['p' + (f > 0 ? from : to)];
    baseG.clearRect(0, 0, 760, 468); baseG.drawImage(L, 0, 0, SP, 468, 0, 0, SP, 468); baseG.drawImage(R, SP, 0, 760 - SP, 468, SP, 0, 760 - SP, 468); baseG.clearRect(682, 0, 78, 468); baseG.drawImage(img['p' + to], 682, 0, 78, 468, 682, 0, 78, 468);
    const lead = f > 0 ? Math.cos(Math.PI * inOut(ts[n - 1])) : -Math.cos(Math.PI * inOut(ts[n - 1])), lift = Math.sin(Math.PI * inOut(ts[n - 1])), first = Math.sin(Math.PI * inOut(ts[0])), fx = (f > 0 ? 1 : -1) * Math.cos(Math.PI * inOut(ts[0]));
    if (lift > .02) sheetShadow(lead * PAGE.w, lift); if (n > 1 && first > .02 && fx * lead < 0) sheetShadow(fx * PAGE.w, first);
    clear(); ask(); g.drawImage(baseG.canvas, OX, OY);
    const list = ts.map((t, k) => ({ t, k })), away = list.filter(o => o.t < .5).reverse(), over = list.filter(o => o.t >= .5);
    for (const { t, k } of [...away, ...over]) {
      const e = inOut(t), env = Math.min(1, t * 5, (1 - t) * 5), bend = 1.5 * (1 - 2 * t) * env;         // the outer edge goes first, then comes down last
      const phi = u => { const a = clamp(Math.PI * e + bend * (u - .35), 0, Math.PI); return f > 0 ? a : Math.PI - a; };
      swing(phi, PAGE.w, side(f > 0 ? seq[k] : seq[k + 1], true), side(f > 0 ? seq[k + 1] : seq[k], false), OX);
    }
    S.tagX = f * -(swingTag[i - 1] || 0); collar(); yield;
  }
  S.page = to; S.tagX = 0;
}
function* closeBook() {
  const p = S.page; sound('book_tag', .6); sound('book_close', 1, 5 + T.close - 1);
  for (const y of [0, 6, -20, -70, -130]) { clear(); ask(); g.drawImage(img['p' + p], OX, OY); g.save(); g.beginPath(); g.rect(0, OY - 12, W, H); g.clip(); collar(y); g.restore(); yield; }
  for (let i = T.close; i >= 1; i--) {
    const q = i / T.close, t = 1 - (1 - q) ** 1.9 * 1 , e = clamp(inOut(t), 0, 1), ox = even(CX + LID.x - SP + (OX - (CX + LID.x - SP)) * e);
    clear(); ask(); lid(e, p, ox, clamp((i - T.close * .55) / (T.close * .35), 0, 1)); yield;
  }
  S.view = 'closed'; S.page = 0;
  for (const s of [.98, .99, 1.01, 1.01, 1]) { clear(); ask(); flat(s); yield; }
}
/* where every bite lands (in the cover's own pixels), the same list as in assets.py */
const BITES = [[324, 64], [236, 52], [136, 48], [40, 88], [344, 184], [40, 224], [194, 184], [340, 292], [44, 352], [324, 396], [104, 424], [194, 352]];
function* eatBook() {
  let bits = [], seed = 7; const rnd = (a, b) => { seed = (seed * 16807) % 2147483647; return a + (b - a) * seed / 2147483647; };
  // scraps fly out to all sides, slow down, lie there for a moment and are gone
  const crumbs = () => { for (const c of bits) { c.x += c.vx; c.y += c.vy; c.vx *= .84; c.vy *= .84; c.age++; const k = c.age > c.life - 5 ? 2 : 0; g.fillStyle = c.c; g.fillRect(even(c.x), even(c.y), Math.max(2, c.w - k), Math.max(2, c.h - k)); } bits = bits.filter(c => c.age < c.life); };
  const book = (n, dx, dy) => n ? g.drawImage(img.eaten, 392 * ((n - 1) % 4), 468 * Math.floor((n - 1) / 4), 392, 468, CX + dx, OY + dy, 392, 468) : g.drawImage(img.cover, CX + dx, OY + dy);
  // every bite has its own chew, and it's sent off three frames early, so it's heard exactly when the piece comes off
  const tear = [T.hold + 1]; for (const n of T.bites) tear.push(tear[tear.length - 1] + n); let f = 0;
  const chew = () => { const n = tear.indexOf(f++ + 3); if (n >= 0) sound('book_bite', 1, 3, n); };
  for (let i = 0; i < T.hold; i++) { chew(); clear(); ask(); book(0, 0, 0); yield; }
  for (let n = 1; n <= 12; n++) {
    const [bx, by] = BITES[n - 1], len = T.bites[n - 1] || T.last, tug = Math.sign(bx - 188) || 1;
    for (let i = 0; i < len; i++) {
      chew(); clear(); ask(); crumbs();
      const pull = [-2, 6, 4, -2, 0][i] || 0;                       // teeth in, a tug, and it tears off
      if (i === 1) for (let k = 0; k < 16; k++) { const a = rnd(0, 6.28), v = rnd(5, 19); const w = 2 * Math.round(rnd(1, 6)); bits.push({ x: CX + bx + rnd(-40, 40), y: OY + by + rnd(-40, 40), vx: Math.cos(a) * v, vy: Math.sin(a) * v, age: 0, life: Math.round(rnd(16, 34)), w, h: 2 * Math.round(rnd(1, 4)), c: ['#f8edda', '#a82c2a', '#d8c49c', '#8f2423', '#f8edda'][k % 5] }); }
      if (n < 12 || i < 1) book(i < 1 ? n - 1 : n, tug * pull, i === 1 ? -2 : 0);
      if (n === 12 && i >= 1) loneTag(i - 1);
      yield;
    }
  }
  for (let i = T.last - 1; i < T.tag || bits.length; i++) { clear(); ask(); crumbs(); loneTag(i); yield; }
  S.view = 'none'; clear(); ask();
}
/* he doesn't eat metal: the tag lies there for a moment and is gone */
function loneTag(i) {
  const a = clamp((T.tag - i) / 7, 0, 1); if (!a) return;
  g.globalAlpha = a; g.drawImage(img.tag, CX + 168, OY + 354); g.globalAlpha = 1;
}

/* ---- running it ---- */
let run = null, last = 0, acc = 0, slow = 1, auto = null;
function rest() { clear(); if (S.view === 'open') { ask(); openBook(S.page); } else ask(); }
function start(...gens) { S.busy = true; run = (function* () { for (const x of gens) yield* x(); })(); }
function step() {
  if (!run) return; S.tick++;
  if (run.next().done) {
    run = null; S.busy = false; rest();
    if (S.next !== null && S.view === 'open') { const n = S.next; S.next = null; act(n); } else { S.next = null; if (auto) auto(); }
  }
}
function act(what) {
  if (S.busy) { if (S.view === 'open' && what !== 'ask') S.next = what; return; }
  if (what === 'ask') return S.view === 'none' ? start(dropBook, openLid) : act('close');
  if (S.view !== 'open') return;
  if (what === 'close') return start(closeBook, eatBook);
  const to = what === 'next' ? S.page + 1 : what === 'prev' ? S.page - 1 : what;
  if (to > 9) return start(closeBook, eatBook);
  if (to < 0 || to === S.page) return;
  start(() => turnTo(to));
}
/* the same places to click as in the book design */
function at(x, y) {
  if (x >= 420 && x < 540 && y >= 730 && y < 820) return 'ask';
  if (S.view !== 'open') return null;
  x -= OX; y -= OY; const inside = (a, b, w, h) => x >= a && x < a + w && y >= b && y < b + h;
  if (inside(624, 36, 36, 36)) return 'close'; if (inside(324, 128, 52, 62)) return 0;
  if (inside(610, 376, 58, 52)) return 'next'; if (S.page && inside(34, 376, 52, 52)) return 'prev';
  for (let i = 0; i < 9; i++) { if (inside(680, 38 + 42 * i, 66, 36)) return i + 1; if (!S.page && inside(404, 43 + 38 * i, 262, 36)) return i + 1; }
  return null;
}
const spot = e => { const r = cv.getBoundingClientRect(); return at((e.clientX - r.left) * W / r.width, (e.clientY - r.top) * H / r.height); };
cv.addEventListener('pointermove', e => { const h = spot(e); if (h !== S.hover) { S.hover = h; cv.style.cursor = h !== null ? 'pointer' : 'default'; if (!run) rest(); } });
cv.addEventListener('pointerleave', () => { S.hover = null; if (!run && img.ask) rest(); });
cv.addEventListener('click', e => { const h = spot(e); wake(); if (h !== null) { auto = null; act(h); } });
addEventListener('keydown', e => { const k = { ArrowRight: 'next', ArrowLeft: 'prev', Escape: 'close', '?': 'ask' }[e.key]; if (k) { wake(); auto = null; act(k); e.preventDefault(); } });

/* the row under the picture */
const slowBtn = document.getElementById('slow');
slowBtn.addEventListener('click', () => { slow = slow === 1 ? 4 : 1; slowBtn.setAttribute('aria-pressed', slow !== 1); });
const loudBtn = document.getElementById('loud');
loudBtn.addEventListener('click', () => { A.on = !A.on; wake(); if (A.out) A.out.gain.value = A.on ? 1.2 : 0; loudBtn.textContent = A.on ? 'Sound on' : 'Sound off'; loudBtn.setAttribute('aria-pressed', A.on); });
audio.then(() => {                                     // every sound by itself
  if (!A.map) return; const box = document.getElementById('one');
  for (const [n, s] of Object.entries(A.map)) { const k = document.createElement('button'); k.type = 'button'; k.textContent = s.label; k.addEventListener('click', () => { wake(); if (!A.on) loudBtn.click(); sound(n); }); box.append(k); }
});
document.getElementById('all').addEventListener('click', () => {
  wake();
  if (S.busy || auto) return; const plan = ['ask', 'next', 'next', 'prev', 7, 0, 'close']; if (S.view === 'open') plan.shift();
  auto = () => { if (!plan.length) { auto = null; return; } const w = plan.shift(); setTimeout(() => auto && act(w), w === 'ask' ? 0 : 450 * slow); }; auto();
});
function glow() { const to = S.hover === 'ask' ? 4 : 0; if (S.lit !== to) { S.lit += Math.sign(to - S.lit); if (!run && img.ask) rest(); } }
function loop(t) { const d = Math.min(200, t - last); last = t; acc += d; const tick = 1000 / FPS * slow; while (acc >= tick) { acc -= tick; glow(); step(); } requestAnimationFrame(loop); }

const ready = Promise.all(NAMES.map(n => new Promise((ok, no) => { const i = new Image(); i.onload = ok; i.onerror = no; i.src = (n === 'ask' ? '' : '../../../src/App/Assets/Book/') + n + (n === 'dust' ? '.webp' : '.png'); img[n] = i; }))).then(() => {
  for (let i = 0; i < 10; i++) { const c = layer(760, 468); c.drawImage(img['p' + i], 0, 0); c.globalCompositeOperation = 'destination-in'; c.drawImage(img.mask, 0, 0); sheet[i] = c.canvas; }
  rest(); if (!window.HOLD) requestAnimationFrame(t => { last = t; loop(t); });
}).catch(() => { document.getElementById('hint').textContent = 'A picture did not load. Reload the page to try again.'; });

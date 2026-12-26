// The squeaky duck as the preview played it: how it bounces, when it squeaks and what he does. Not used by the app; read it when building the game.
// Units: sprite px (2 screen px at 2x) and seconds. y is a row of his 96 px frame (the floor is under row 92, ceil is the top of the screen there).
// Frames below are the app's own (32 fps clips counted in 32nds).
const DUCK = { bounce: .56, wall: .62, ceiling: .6, keep: .82, roll: 520, cap: 950, spin: 1.9, small: 210, long: 640 }, G = 1500, DT = 1 / 960;
const clamp = (v, a, b) => Math.min(b, Math.max(a, v)), rnd = (a, b) => a + Math.random() * (b - a);

// ---- the squeak: every hit makes one, louder and lower the harder it is
function squeak(v) {
  const sound = v > DUCK.long ? 'duck_squeak_long' : v > DUCK.small ? 'duck_squeak' : 'duck_squeak_small', hard = clamp(v / 420, 0, 1);
  play(sound, { volume: Math.max(.22, hard), pitch: (1.22 - .22 * hard) * rnd(.95, 1.06) });
}
function hit(t, v, axis) { squeak(v); t.squash = clamp(v / 420, .3, 1); t.axis = axis; }      // squash goes back to 0 at 7 a second

// ---- in the air, 960 steps a second. ext(t) = how far the picture reaches from its middle at this angle: l, r, u, d (read off props/duck.png)
function duckStep(t, left, right, ceil) {
  if (t.rest) return;
  const e = ext(t);
  if (!t.roll) {
    t.vy += (G - .0009 * t.vy * Math.abs(t.vy)) * DT; t.y += t.vy * DT; t.x += t.vx * DT; t.angle += t.w * DT;
    if (t.y + e.d >= 92 && t.vy > 0) {                             // the floor: it's an odd shape, so it kicks off a little sideways
      const v = t.vy; t.y = 92 - e.d; hit(t, v, 'v');
      t.vy = -v * (DUCK.bounce + rnd(-.05, .05)); t.vx = t.vx * DUCK.keep + rnd(-.17, .17) * v; t.w = t.vx * DUCK.spin + rnd(-.5, .5) * v;
      if (-t.vy < 75) { t.vy = 0; t.roll = true; t.w *= .5; }
    }
    if (t.y - e.u <= ceil && t.vy < 0) { hit(t, -t.vy, 'v'); t.y = ceil + e.u; t.vy *= -DUCK.ceiling; t.w *= -.6; }
  } else {                                                         // on the floor: heavy in the bottom, it rocks itself upright
    const s = Math.sign(t.vx); t.vx -= s * DUCK.roll * DT; if (Math.sign(t.vx) !== s) t.vx = 0; t.x += t.vx * DT;
    const up = 360 * Math.round(t.angle / 360), off = t.angle - up; t.w += (-off * 170 - t.w * 9) * DT; t.angle += t.w * DT; t.y = 92 - ext(t).d;
    if (!t.vx && Math.abs(off) < 3 && Math.abs(t.w) < 25) { t.rest = true; t.angle = up; t.w = 0; t.y = 86; }
  }
  if (t.x - e.l <= left && t.vx < 0) { hit(t, -t.vx, 'h'); t.x = left + e.l; t.vx = Math.max(120, -t.vx * DUCK.wall); t.w = -t.w * .5 + t.vy * .8; }
  if (t.x + e.r >= right && t.vx > 0) { hit(t, t.vx, 'h'); t.x = right - e.r; t.vx = Math.min(-120, -t.vx * DUCK.wall); t.w = -t.w * .5 - t.vy * .8; }
}
// It must not come to rest within 22 px of a side, where he can't reach it: there it keeps rolling inwards at 40 px a second.

// ---- the picture: props/duck.png, 27x27 cells. Column = angle / 10. Row 0 round, 1 to 4 squashed by the floor, 5 to 8 by a wall (squash x 4, rounded)
// Mirrored when he faced right as it left his mouth: then the column is -angle / 10. Move a squashed cell so its edge stays on what it hit.

// ---- your side
// Press it (within 26 px): duck_squeeze, full squash while held. Let go without dragging: duck_let_go, volume .8.
// Drag it over 10 px: it's in your hand, under the cursor. Shake it (turn back over 16 px, at most every 3rd 16th of a second): duck_squeak at .7, squash .7.
// Let go: it flies at the cursor's speed over the last moment (nothing if you held still over 90 ms), at most DUCK.cap, w = 1.4 x vx.
// In his mouth: a press squeezes it (he answers, below); a drag takes it (duck_give from frame 1, or duck_give_up from the up offer).

// ---- his side. Column 17.5 of his frame = where duck_dive lands on it (frame 14), column 14 = where he sniffs and nudges it
// 1. Flying or bouncing: he runs after where it will stop (start_run, run_loop, stop_run) and ends 46 px short; duck_stalk_start, held on its last frame while it bounces.
// 2. The first time he sees it at rest: walk up, duck_sniff_start, duck_sniff_loop x 1 or 2, duck_nudge (it squashes .7 sideways on frame 6), duck_spook, duck_wiggle, duck_dive.
// 3. Every other time: run to 58 px short if it's further than 74, duck_stalk_start, duck_stalk_loop as needed (24 px each, scaled), duck_wiggle, duck_dive.
//    Closer than 10 px: no room to pounce, so duck_pick. Dive moves are scaled .3 to 1.9 up to frame 14; if the duck isn't within 9 px then, he lands without it (land).
//    Moved or pressed before the catch: he breaks off and starts again.
// 4. He has it: he brings it to the cursor and offers it (duck_offer or duck_offer_up, 8 loops), then one game, then brings it again.
//    Games come from a shuffled bag, each once per round, never the same twice running:
//      duck_pull | duck_roll + duck_get_up | duck_put_down + duck_dig | duck_sit_on
//    dig and sit_on: turn first so there's room behind him. On duckLeavesFrame it squirts out behind him from duckX/duckY at its duckAngle:
const squirt = { dig: () => ({ vx: rnd(230, 330), vy: -rnd(230, 320) }), sitOn: () => ({ vx: rnd(150, 240), vy: -rnd(170, 260) }) };      // vx away from where he faces
//    then the clip plays on, happy_turn, and back to 1.
// 5. You hold it or squeeze it on the floor: duck_sit, duck_sit_loop. Each squeak tips his head the other way:
let a = 0, v = 0; const headTick = to => { v = (v + (to - a) * .3) * .6; a += v; return clamp(Math.round(a / 4) + 6, 0, 12); };      // 16 times a second, -> frame of duck_tilt. to = +22 or -22 for 24 ticks, then 0
//    duck_sit_up about 2 s after the last squeak, or from frame 5 when it's thrown.
// 6. You squeeze it in his mouth: duck_wow, held on frames 6 to 8 until half a second without a squeeze, duck_chomp once per squeeze (8 at most), duck_proud.

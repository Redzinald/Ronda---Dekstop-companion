// Tug of war as the preview played it: the rope itself and what he does. Not used by the app; read it when building the game.
// Units: sprite px (2 screen px at 2x) and seconds. y is a row of his 96 px frame (the floor is under row 92).
// mouth = the frame's ropeX/ropeY (facing right: 96 - ropeX). hand = your cursor, plus how far he has pulled it.
const ROPE = { len: 34, give: 7, slide: .8, maxSlide: 12, pull: 4.6, tire: 16, lose: 210, hang: 9 };

// ---- the rope: 10 points, 240 steps a second. Ends are pinned to his mouth and to the hand (loose: neither; you have it: hand only)
function ropeStep(r, mouth, hand) {
  const dt2 = 1 / 240 / 240, G = 1500, len = ROPE.len / (r.length - 1), last = r.length - 1;
  for (const p of r) { const vx = (p.x - p.px) * .992, vy = (p.y - p.py) * .992; p.px = p.x; p.py = p.y; p.x += vx; p.y += vy + G * dt2; }
  for (let k = 0; k < 14; k++) {
    if (mouth) Object.assign(r[0], mouth); if (hand) Object.assign(r[last], hand);
    for (let i = 0; i < last; i++) {
      const a = r[i], b = r[i + 1], dx = b.x - a.x, dy = b.y - a.y, d = Math.hypot(dx, dy) || .01, e = (d - len) / d / 2;
      a.x += dx * e; a.y += dy * e; b.x -= dx * e; b.y -= dy * e;
    }
    for (const p of r) if (p.y > 89) { p.y = 89; p.px = p.x - (p.x - p.px) * .55; }          // the floor, with some grip
  }
  if (mouth) Object.assign(r[0], mouth); if (hand) Object.assign(r[last], hand);
}

// ---- drawing it, pixel by pixel. t = px along the rope, side = px across it (- left, + right of the way it runs)
const INK = '#2a1a2e';                                           // 1 px all round
function strand(t, side) {                                       // drawn where |side| < 1.38
  const ph = (((t + side * 1.1) / 6) % 1 + 1) % 1;
  return ph < .2 ? '#3f8ae6' : ph > .5 && ph < .7 ? '#dc4448' : side > .4 ? '#dedae6' : '#fbf9ff';
}
function knot(u, v) {                                            // at an end: u = px on past the end, v = across
  if ((u / 2.6) ** 2 + (v / 2.9) ** 2 < 1) return v + u * .6 < -1 ? '#fbf9ff' : Math.abs(v - u * .5) < .55 ? '#dc4448' : v > 1.2 ? '#a9a3b8' : '#dedae6';
  if (u > 0 && u < 5.6 - .5 * Math.abs(v) && Math.abs(v) < 1.2 + .26 * u) return ['#3f8ae6', '#fbf9ff', '#dedae6'][((Math.floor(v * .9 + 9) % 3) + 3) % 3];
  return null;                                                   // the hand's end always has a knot; his end only when it isn't in his mouth
}

// ---- once a frame (16 fps) while you hold the button. Returns what he does; the app plays that clip's next frame
function tugMode(s) {                                            // s: hand, mouth, dogFrontX (15 px in from his frame's front edge), shaking, mode, held
  const dx = Math.abs(s.hand.x - s.dogFrontX), reach = ROPE.len + ROPE.give;
  const need = (62 - s.hand.y) - Math.sqrt(Math.max(0, reach * reach - dx * dx));            // how far up you are past the rope's reach
  const d = Math.hypot(s.hand.x - s.mouth.x, s.hand.y - s.mouth.y) - ROPE.len;               // + taut, - slack
  const want = need > 36 ? 'hang' : need > 7 ? 'rear' : d > ROPE.give ? 'slide' : d < (s.mode === 'back' ? -1 : -9) ? 'back' : s.shaking ? 'shake' : 'loop';
  return s.held > 0 && want !== 'hang' ? s.mode : want;           // a mode lasts at least 3 frames (loop 2)
}
// loop / shake   tug_loop, tug_shake (tug_up_* while the hand is above row 44). The clip's `pull` (0 to 1) x ROPE.pull x strength px a frame
//                moves your cursor toward his mouth, only when the rope is taut (d > -8). After a tug_loop he shakes half the time.
// slide          tug_slide_loop. He is dragged at (d - give + 2) x slide px a frame, at most maxSlide. After `lose` px in all you win: tug_slip.
//                (the count goes down 1.2 px a frame while he holds his ground)
// back           tug_back_loop. Steps back 2 to 4 px a frame until it's taut again.
// rear           tug_rear_start, then tug_rear_loop, while you hold it above him.
// hang           tug_hang_loop, his mouth `len` px under the hand. After `hang` frames in the air he loses it: fall_loop, land. You have the rope.
// strength = max(0.35, 1 - seconds / tire). Hand past his middle by 12 px: he turns. Letting go of the button always ends it: tug_win.

/* Ronda's clothes as small 3-D models, lit like the bone in bone_collect.py. collect.py calls render(): for every
   pixel the material (0 = nothing), how light it is, a highlight and an inner edge. The colours are put on in Python.
   Space: x right, y up, z to the viewer; a piece fills about 1 unit. Body pieces are cut from his torso: neck at the
   left, tail at the right. */
#include <math.h>
#include <stdlib.h>
#include <string.h>

typedef struct { float x, y, z; } V;
#define PI 3.14159265f
#define TAU 6.2831853f
static inline V v3(float x, float y, float z) { V r = {x, y, z}; return r; }
static inline V add(V a, V b) { return v3(a.x + b.x, a.y + b.y, a.z + b.z); }
static inline V sub(V a, V b) { return v3(a.x - b.x, a.y - b.y, a.z - b.z); }
static inline V mul(V a, float s) { return v3(a.x * s, a.y * s, a.z * s); }
static inline float dot(V a, V b) { return a.x * b.x + a.y * b.y + a.z * b.z; }
static inline float len(V a) { return sqrtf(dot(a, a)); }
static inline float mn(float a, float b) { return a < b ? a : b; }
static inline float mx(float a, float b) { return a > b ? a : b; }
static inline float cl(float a, float lo, float hi) { return a < lo ? lo : a > hi ? hi : a; }
static inline float mix(float a, float b, float t) { return a + (b - a) * t; }
static inline float fr(float a) { return a - floorf(a); }
static inline float ab(float a) { return fabsf(a); }
static inline float smin(float a, float b, float k) { float h = mx(k - ab(a - b), 0) / k; return mn(a, b) - h * h * k * .25f; }
static inline V rx(V p, float a) { float c = cosf(a), s = sinf(a); return v3(p.x, c * p.y - s * p.z, s * p.y + c * p.z); }
static inline V ry(V p, float a) { float c = cosf(a), s = sinf(a); return v3(c * p.x + s * p.z, p.y, -s * p.x + c * p.z); }
static inline V rz(V p, float a) { float c = cosf(a), s = sinf(a); return v3(c * p.x - s * p.y, s * p.x + c * p.y, p.z); }

static float rcone(V p, V a, V b, float r1, float r2) { V pa = sub(p, a), ba = sub(b, a); float t = cl(dot(pa, ba) / dot(ba, ba), 0, 1); return len(sub(pa, mul(ba, t))) - mix(r1, r2, t); }
static float caps(V p, V a, V b, float r) { return rcone(p, a, b, r, r); }
static float ball(V p, V c, float r) { return len(sub(p, c)) - r; }
static float box(V p, V c, V h, float r) { V q = sub(p, c); q = v3(ab(q.x) - h.x + r, ab(q.y) - h.y + r, ab(q.z) - h.z + r); return len(v3(mx(q.x, 0), mx(q.y, 0), mx(q.z, 0))) + mn(mx(q.x, mx(q.y, q.z)), 0) - r; }
static float ell(V p, V c, V r) { V q = sub(p, c); float a = len(v3(q.x / r.x, q.y / r.y, q.z / r.z)), b = len(v3(q.x / (r.x * r.x), q.y / (r.y * r.y), q.z / (r.z * r.z))); return b < 1e-5f ? -mn(r.x, mn(r.y, r.z)) : a * (a - 1) / b; }
static float cyl(V p, float r, float y0, float y1, float rd) { float a = hypotf(p.x, p.z) - r + rd, b = ab(p.y - (y0 + y1) / 2) - (y1 - y0) / 2 + rd; return mn(mx(a, b), 0) + hypotf(mx(a, 0), mx(b, 0)) - rd; }
static float cone(V p, float y0, float r0, float y1, float r1) { float t = (p.y - y0) / (y1 - y0), k = (r1 - r0) / (y1 - y0), d = (hypotf(p.x, p.z) - mix(r0, r1, t)) / sqrtf(1 + k * k); return mx(d, mx(y0 - p.y, p.y - y1)); }
static float tor(V p, V c, float R, float r) { V q = sub(p, c); return hypotf(hypotf(q.x, q.z) - R, q.y) - r; }
/* an upright ring band, like a collar */
static float hoop(V p, V c, float R, float half, float th, float rd) { V q = sub(p, c); float a = ab(hypotf(q.x, q.z) - R) - th + rd, b = ab(q.y) - half + rd; return mn(mx(a, b), 0) + hypotf(mx(a, 0), mx(b, 0)) - rd; }

static float hash(int x, int y, int z) { unsigned h = (unsigned)x * 374761393u + (unsigned)y * 668265263u + (unsigned)z * 2147483647u; h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xffff) / 65535.f; }
static float noise(V p) {
    int i = (int)floorf(p.x), j = (int)floorf(p.y), k = (int)floorf(p.z); float x = p.x - i, y = p.y - j, z = p.z - k;
    x = x * x * (3 - 2 * x); y = y * y * (3 - 2 * y); z = z * z * (3 - 2 * z);
    float r = 0; for (int a = 0; a < 2; a++) for (int b = 0; b < 2; b++) for (int c = 0; c < 2; c++) r += hash(i + a, j + b, k + c) * (a ? x : 1 - x) * (b ? y : 1 - y) * (c ? z : 1 - z);
    return r;
}
static float fur(V p) { return .034f * (noise(mul(p, 15)) - .5f); }

enum { COLLAR, HIVIS, RAINCOAT, PUFFER, BOOTS, BOWTIE, RAINBOOTS, BOX, CONE, HOTDOG, PROPELLER, BANDANA, BOMBER, TACTICAL, SCARF, BEANIE, VISOR,
       PARTYHAT, TUXBOW, GLASSES, SANTAHAT, SANTACOAT, SANTABOOTS, FIELDJACKET, HELMET, DOGTAGS, COMBATBOOTS, SUIT, FEDORA, TIE, TWOTONE, BANANA,
       PLUNGER, SIXSEVEN, SLIDES, MOONSUIT, MOONHELMET, MOONBOOTS, CLASSICSUIT, TRACKSUIT,
       TENNIS, DISC, ROPE, DUCK, BISCUIT, BUCKET };          /* the shop's goods, for shop.py */

typedef struct { float d; int m; } H;
#define ADD(D, M) do { float d_ = (D); if (d_ < h.d) { h.d = d_; h.m = (M); } } while (0)
#define ON(V_, C, W) (ab((V_) - (C)) < (W))
static __thread float T;      /* the frame, for the parts that move */
static __thread float dv;     /* paint: lighter or darker than the light makes it */
static __thread int flat_;    /* paint: the light doesn't touch it */

/* ---- jackets and vests, upright, the front to the viewer ---- */
static __thread float FLARE;
static float chest(V p) {      /* the body part: open at the hem, sloping shoulders */
    float w = .285f - FLARE * (p.y - .1f), d = .185f - .6f * FLARE * (p.y - .1f), a = ab(p.x / w), b = ab(p.z / d);
    float k = powf(powf(a, 2.5f) + powf(b, 2.5f) + 1e-6f, .4f), gx = powf(a / k, 1.5f) / w, gz = powf(b / k, 1.5f) / d;
    float s1 = (k - 1) / hypotf(gx, gz), s2 = (p.y + .45f * ab(p.x) + .55f * mx(p.z, 0) - .355f) / 1.2f;
    return -smin(-s1, -s2, .13f);
}
static inline float down(V p) { return .579f * (ab(p.x) - .22f) - .815f * (p.y - .16f); }     /* how far down the sleeve */
static float sleeve(V p) { return rcone(v3(ab(p.x), p.y, p.z), v3(.20f, .19f, 0), v3(.50f, -.232f, 0), .125f, .122f); }
static float neck(V p) { return (hypotf(p.x / .155f, (p.z - .015f) / .13f) - 1) * .13f; }
static inline float vee(V p, float y0, float k) { return p.z > 0 ? (ab(p.x) - (p.y - y0) * k) : 9; }   /* under 0 inside a V neck */
static float arms(V p) { return ell(v3(ab(p.x), p.y, p.z), v3(.33f, .075f, 0), v3(.115f, .175f, .135f)); }
/* a layer on the shape S, inside the cuts */
static inline float shell(float S, float th, float cut) { return mx(ab(S) - th, cut); }
static inline float band(float S, float th, float c, float half) { float a = ab(S) - th + .012f, b = ab(c) - half + .012f; return mn(mx(a, b), 0) + hypotf(mx(a, 0), mx(b, 0)) - .012f; }

/* ---- full suits: the jacket with trouser legs under it, in a space of their own (sq) so they fit ---- */
#define SK .70f
static inline V sq(V p) { return v3(p.x / SK, p.y / SK - .22f, p.z / SK); }
static float leg_(V p, float r0, float r1) { return rcone(v3(ab(p.x), p.y, p.z), v3(.135f, -.26f, 0), v3(.175f, -.84f, 0), r0, r1); }
#define PATCH_X .150f
#define PATCH_Y .125f

/* ---- boots: a pair ---- */
static V boot_at(V p, int far) { V q = far ? sub(p, v3(.27f, .03f, -.09f)) : sub(p, v3(-.14f, -.03f, .09f)); return q; }

static float seg(float x, float y, float ax, float ay, float bx, float by) { float px = x - ax, py = y - ay, dx = bx - ax, dy = by - ay, t = cl((px * dx + py * dy) / (dx * dx + dy * dy), 0, 1); return hypotf(px - dx * t, py - dy * t); }
static float digit(int n, float x, float y) {   /* the middle line of a digit in a box of 1 x 1.5 */
    float d = 9;
#define S(a, b, c, e) d = mn(d, seg(x, y, a, b, c, e))
    if (n == 2) { S(-.34f, .6f, .3f, .6f); S(.36f, .54f, .36f, .06f); S(.3f, 0, -.3f, 0); S(-.36f, -.06f, -.36f, -.6f); S(-.36f, -.6f, .38f, -.6f); }
    if (n == 0) { S(-.36f, .5f, -.36f, -.5f); S(.36f, .5f, .36f, -.5f); S(-.26f, .6f, .26f, .6f); S(-.26f, -.6f, .26f, -.6f); }
    if (n == 7) { S(-.38f, .6f, .36f, .6f); S(.36f, .6f, .36f, .3f); S(.36f, .3f, .02f, -.6f); }
    if (n == 6) { S(-.36f, .45f, -.36f, -.5f); S(-.26f, .6f, .34f, .6f); S(.36f, -.04f, .36f, -.5f); S(-.3f, .06f, .26f, .06f); S(-.26f, -.6f, .26f, -.6f); }
#undef S
    return d;
}
static float plate(float d2, float z, float th, float rd) { float a = d2 + rd, b = ab(z) - th + rd; return mn(mx(a, b), 0) + hypotf(mx(a, 0), mx(b, 0)) - rd; }

static H map(int item, V p) {
    H h = {9, 0};
    switch (item) {
    case BEANIE: {
        float a = atan2f(p.x, p.z), dome = ell(p, v3(0, -.08f, 0), v3(.37f, .43f, .37f)) + .008f * cosf(a * 14);
        ADD(mx(mx(dome, -.16f - p.y), -ell(p, v3(0, -.12f, 0), v3(.32f, .34f, .32f))), 1);
        ADD(hoop(p, v3(0, -.21f, 0), .375f, .115f, .05f, .045f) + .008f * cosf(a * 18), 2);
        ADD(ball(p, v3(0, .41f, 0), .135f) + .05f * (noise(mul(p, 13)) - .5f), 3);
        break; }
    case PROPELLER: {
        ADD(mx(mx(ell(p, v3(0, -.2f, 0), v3(.38f, .37f, .38f)), -.24f - p.y), -ell(p, v3(0, -.24f, 0), v3(.33f, .32f, .33f))), 1);
        V q = sub(p, v3(0, -.215f, .30f)); q.y += .35f * q.z * q.z;
        ADD(mx(ell(q, v3(0, 0, 0), v3(.33f, .035f, .36f)), -p.z + .12f), 2);
        ADD(ball(p, v3(0, .175f, 0), .05f), 3);
        ADD(cyl(p, .026f, .15f, .34f, .005f), 5);
        ADD(ball(p, v3(0, .335f, 0), .05f), 5);
        V b = ry(sub(p, v3(0, .335f, 0)), .35f + T * .62f); V s = rx(b, b.x > 0 ? .5f : -.5f);
        ADD(box(s, v3(b.x > 0 ? .235f : -.235f, 0, 0), v3(.2f, .018f, .075f), .017f) * .9f, b.x > 0 ? 4 : 1);
        break; }
    case PARTYHAT: {
        ADD(mx(cone(p, -.44f, .30f, .34f, .025f), -cone(p, -.46f, .285f, .25f, .02f)), 1);
        ADD(tor(p, v3(0, -.43f, 0), .29f, .022f), 3);
        ADD(ball(p, v3(0, .37f, 0), .115f) + .045f * (noise(mul(p, 15)) - .5f), 3);
        break; }
    case CONE: {        /* only what isn't see-through: the plastic itself is drawn by clear() */
        V q = v3(p.y, p.x, p.z);
        ADD(tor(q, v3(0, -.40f, 0), .43f, .017f), 1);
        ADD(tor(q, v3(0, .36f, 0), .19f, .017f), 1);
        for (int i = 0; i < 3; i++) { float x = -.2f + i * .2f, r = mix(.43f, .19f, (x + .40f) / .76f); ADD(ball(p, v3(x, -r * .5f, r * .866f), .026f), 2); }
        break; }
    case HELMET: {
        ADD(mx(mx(ell(p, v3(0, -.09f, 0), v3(.36f, .36f, .39f)), -.1f - p.y), -ell(p, v3(0, -.13f, 0), v3(.32f, .32f, .35f))), 1);
        float r = hypotf(p.x, p.z * .92f); V q = p; q.y += .10f + .22f * (r - .35f);
        ADD(mx(ab(q.y) - .024f, ab(r - .39f) - .085f) * .9f, 2);
        ADD(hoop(p, v3(0, -.045f, 0), .368f, .035f, .02f, .01f), 3);
        for (int s = -1; s <= 1; s += 2) ADD(caps(p, v3(s * .33f, -.12f, 0), v3(s * .10f, -.46f, .10f), .022f), 3);
        ADD(caps(p, v3(-.10f, -.46f, .10f), v3(.10f, -.46f, .10f), .034f), 4);
        V l = sub(p, v3(-.16f, .17f, .2f));
        for (int i = 0; i < 5; i++) { V e = ry(rz(l, .95f - i * .47f), 0); e.z += .5f * e.y * e.y; ADD(ell(e, v3(0, .13f, 0), v3(.055f, .125f, .02f)) * .8f, 5 + (i & 1)); }
        break; }
    case FEDORA: {
        float r = hypotf(p.x, p.z * 1.06f); V q = p; q.y += .20f - .55f * p.x * p.x + .22f * mx(p.z, 0);
        ADD(mx(ab(q.y) - .02f, r - .50f) * .85f, 1);
        float k = cone(v3(p.x, p.y, p.z * 1.05f), -.2f, .30f, .32f, .235f) - .02f;
        k = mx(k, -ell(p, v3(0, .40f, 0), v3(.085f, .15f, .34f)));
        k = mx(k, -ell(p, v3(-.27f, .22f, .24f), v3(.1f, .2f, .1f))); k = mx(k, -ell(p, v3(.27f, .22f, .24f), v3(.1f, .2f, .1f)));
        ADD(k * .85f, 2);
        ADD(hoop(v3(p.x, p.y, p.z * 1.05f), v3(0, -.12f, 0), .305f, .055f, .022f, .008f), 3);
        V f = rz(sub(p, v3(.25f, -.12f, .24f)), .42f);
        ADD(ell(f, v3(0, .22f, 0), v3(.05f, .24f, .022f)) * .8f, 4);
        break; }
    case TENNIS: ADD(ball(p, v3(0, 0, 0), .37f), 1); break;
    case DISC: {
        float r = hypotf(p.x, p.z), y = p.y - .055f * cl(1 - r / .40f, 0, 1);
        ADD(mx(ab(y - .03f) - .022f, r - .43f), 1);
        ADD(hypotf(r - .43f, p.y - .005f) - .055f, 1);
        break; }
    case ROPE: {
        V q = p; q.y += .30f * q.x * q.x - .03f;
        float a = atan2f(q.z, q.y), tw = .020f * cosf(a * 3 + q.x * 21);
        ADD((mx(hypotf(q.y, q.z) - .098f, ab(q.x) - .30f) - tw) * .7f, 1);
        for (int s = -1; s <= 1; s += 2) {
            V k = rz(sub(q, v3(s * .27f, 0, 0)), s * .35f);
            ADD((ell(k, v3(0, 0, 0), v3(.115f, .185f, .175f)) - .012f * cosf(k.x * 46)) * .8f, 2);
            V e = v3((q.x * s - .36f), q.y, q.z); float t = cl(e.x / .20f, 0, 1), g = atan2f(e.z, e.y);
            ADD(mx(hypotf(e.y, e.z) - mix(.065f, .155f, t) - .024f * cosf(g * 6), ab(e.x - .09f) - .105f + .025f * cosf(g * 6)) * .7f, 3);
        }
        break; }
    case DUCK: {
        float b = ell(p, v3(.05f, -.17f, 0), v3(.36f, .235f, .26f));
        b = smin(b, rcone(p, v3(.24f, -.13f, 0), v3(.43f, .06f, 0), .13f, .035f), .12f);
        b = smin(b, ball(p, v3(-.17f, .17f, 0), .20f), .07f); b = mx(b, -.36f - p.y);
        ADD(b, 1);
        for (int s = -1; s <= 1; s += 2) {
            V w = rz(sub(p, v3(.12f, -.12f, s * .235f)), -.25f); ADD(ell(w, v3(0, 0, 0), v3(.18f, .115f, .06f)) * .9f, 2);
            ADD(ell(p, v3(-.262f, .225f, s * .150f), v3(.038f, .052f, .034f)) * .8f, 4);
        }
        ADD(ell(p, v3(-.385f, .125f, 0), v3(.115f, .036f, .105f)) * .8f, 3); ADD(ell(p, v3(-.355f, .085f, 0), v3(.09f, .03f, .085f)) * .8f, 3);
        break; }
    case BISCUIT: {
        V q = v3(ab(p.x), ab(p.y), p.z); float a = hypotf(q.x - .33f, q.y - .115f) - .135f, c = mx(q.x - .34f, q.y - .115f);
        float d2 = smin(a, c, .05f), th = .085f, w0 = d2 + .06f, w1 = ab(p.z) - th + .06f;
        ADD(mn(mx(w0, w1), 0) + hypotf(mx(w0, 0), mx(w1, 0)) - .06f, 1);
        break; }
    case BUCKET: {
        float out = cone(p, -.38f, .235f, .20f, .335f), in = cone(p, -.33f, .215f, .30f, .325f);
        ADD(mx(out, -in) * .9f, 1);
        ADD(tor(p, v3(0, .20f, 0), .335f, .030f), 5);
        break; }
    case PLUNGER: {
        float c = mx(ell(p, v3(0, -.32f, 0), v3(.33f, .30f, .33f)), -.40f - p.y);
        c = smin(c, cone(p, -.12f, .13f, .04f, .085f) - .01f, .08f);
        ADD(mx(mn(c, tor(p, v3(0, -.40f, 0), .335f, .045f)), -ell(p, v3(0, -.42f, 0), v3(.28f, .25f, .28f))), 1);
        ADD(cyl(p, .058f, 0, .52f, .05f), 2);
        break; }
    case SANTAHAT: {
        float c = rcone(p, v3(0, -.24f, 0), v3(.01f, .08f, 0), .335f, .25f);
        c = smin(c, rcone(p, v3(.01f, .08f, 0), v3(.17f, .29f, .02f), .24f, .14f), .08f);
        c = smin(c, rcone(p, v3(.17f, .29f, .02f), v3(.37f, .20f, .08f), .14f, .085f), .05f);
        c = smin(c, rcone(p, v3(.37f, .20f, .08f), v3(.43f, .04f, .10f), .085f, .05f), .04f);
        ADD(mx(mx(c, -.25f - p.y), -ell(p, v3(0, -.27f, 0), v3(.28f, .3f, .28f))), 1);
        ADD(hoop(p, v3(0, -.265f, 0), .335f, .095f, .075f, .07f) + fur(p), 2);
        ADD(ball(p, v3(.44f, -.045f, .105f), .105f) + fur(p), 2);
        break; }
    case VISOR: {
        V q = v3(p.x, p.y, p.z + .32f); float r = hypotf(q.x, q.z), a = atan2f(q.x, q.z);
        float s = ab(a) * .5f - .47f;
        ADD(plate(mx(ab(p.y) - .125f, s), r - .5f, .026f, .012f), 1);
        ADD(plate(mx(ab(p.y) - .165f, s - .035f), r - .485f, .03f, .015f), 2);
        for (int i = -1; i <= 1; i += 2) ADD(box(p, v3(i * .43f, .035f, -.22f), v3(.022f, .045f, .16f), .015f), 2);
        break; }
    case GLASSES: case SIXSEVEN: {
        int n = item == GLASSES ? 4 : 2; float w = n == 4 ? .25f : .46f, k = n == 4 ? .215f : .42f, st = n == 4 ? .036f : .068f, z = p.z + .45f * p.x * p.x;
        static const int D[2][4] = {{2, 0, 2, 7}, {6, 7, 0, 0}};
        for (int i = 0; i < n; i++) {
            float cx = (i - (n - 1) / 2.f) * w, d2 = digit(D[n == 2][i], (p.x - cx) / k, p.y / k) * k - st;
            ADD(plate(d2, z, .038f, .016f) * .85f, n == 4 ? 1 : 1 + i);
        }
        if (n == 2) ADD(caps(p, v3(-.06f, .02f, -.02f), v3(.06f, .02f, -.02f), .025f), 3);
        float e = n == 4 ? .47f : .41f, zz = -.45f * e * e;
        for (int i = -1; i <= 1; i += 2) { ADD(box(p, v3(i * e, n == 4 ? .1f : .16f, zz - .15f), v3(.016f, .024f, .17f), .012f), 3); }
        break; }
    case COLLAR: case BOWTIE: case TUXBOW: case TIE: {
        int bow = item == BOWTIE || item == TUXBOW;
        float R = item == COLLAR ? .38f : item == TIE ? .25f : .27f, hh = item == COLLAR ? .068f : item == TIE ? .075f : .05f;
        V c = item == COLLAR ? v3(0, .1f, 0) : item == TIE ? v3(0, .33f, -.24f) : v3(0, .12f, -.26f);
        ADD(hoop(p, c, R, hh, .024f, .014f), 1);
        if (item == COLLAR) {
            V q = ry(sub(p, c), -.95f); q.z -= .405f;                         /* the buckle */
            ADD(mx(box(q, v3(0, 0, 0), v3(.07f, .095f, .022f), .014f), -box(q, v3(0, 0, 0), v3(.036f, .058f, .1f), .01f)), 2);
            ADD(box(q, v3(.0f, 0, .01f), v3(.05f, .012f, .012f), .008f), 2);
            ADD(hoop(v3(sub(p, v3(0, .005f, .41f)).y, p.x, p.z - .41f), v3(0, 0, 0), .035f, .012f, .012f, .01f), 2);
            V t = rz(sub(p, v3(0, -.03f, .415f)), .16f * sinf(T * .39f)); float r = hypotf(t.x, t.y + .135f);
            ADD(plate(r - .125f, t.z, .022f, .012f), 3);
        } else if (bow) {
            V q = p; q.y += .0f; float ax = ab(q.x), big = item == TUXBOW ? 1.f : 1.f;
            float hgt = mix(.075f, .215f, cl((ax - .03f) / .36f, 0, 1)) * big, a = atan2f(q.y, ax);
            float fold = .012f * cosf(a * 13);
            V e = v3(ax - .24f, q.y * .19f / hgt, q.z - .06f);
            float puff = .085f + .02f * sinf(cl(ax / .45f, 0, 1) * PI);
            ADD((box(e, v3(0, 0, 0), v3(.205f, .19f, puff), .075f) + fold) * .55f, 2);
            ADD(box(q, v3(0, 0, .085f), v3(.07f, .085f, .085f), .045f) + .008f * cosf(q.x * 70), 3);
        } else {
            float y = p.y, w = y > -.36f ? mix(.062f, .15f, (.24f - y) / .6f) : .15f * (y + .53f) / .17f;
            float z = p.z - .045f + .10f * ab(p.x);
            ADD(mx(plate((ab(p.x) - w) * .8f, z, .026f, .012f), y - .27f) * .8f, 2);
            V k = sub(p, v3(0, .31f, .055f)); float kw = .072f + .25f * (k.y + .02f);
            ADD(box(v3(k.x * .08f / mx(kw, .03f), k.y, k.z), v3(0, 0, 0), v3(.08f, .085f, .055f), .03f) * .6f, 3);
            for (int i = -1; i <= 1; i += 2) { V q = rz(sub(p, v3(i * .125f, .315f, .025f)), i * .75f); q.z += .3f * ab(q.x); ADD(mx(box(q, v3(0, 0, 0), v3(.085f, .085f, .016f), .01f), (q.y * -1 + ab(q.x) * .5f) - .09f), 1); }
        }
        break; }
    case SCARF: {
        V q = v3(p.x, p.y - .2f, p.z); float R = hypotf(q.x, q.z) - .27f;
        ADD((hypotf(R, q.y * .88f) - .088f + .01f * cosf(atan2f(q.x, q.z) * 20 + q.y * 14)) * .85f, 1);
        float sw = .10f * sinf(T * .30f);
        for (int i = 0; i < 2; i++) {
            V t = rz(sub(p, i ? v3(.05f, .15f, .335f) : v3(-.05f, .15f, .375f)), (i ? .42f : -.12f) + sw * (i ? .6f : 1.f)); float L = i ? .46f : .60f, z = t.z + .03f * sinf(t.y * 9);
            float cut = t.y < -L ? .012f - ab(fr(t.x * 17 + .5f) - .5f) / 17 : -1;
            ADD(mx(box(v3(t.x, t.y + L / 2 + .04f, z), v3(0, 0, 0), v3(.092f, L / 2 + .06f, .04f), .03f), cut) * .8f, 2 + i);
        }
        ADD(ell(p, v3(-.02f, .155f, .345f), v3(.105f, .10f, .085f)), 1);
        break; }
    case BANDANA: {
        float a = atan2f(p.x, p.z), r = hypotf(p.x, p.z), y = p.y - .22f;
        ADD((tor(p, v3(0, .22f, 0), .34f, .052f) + .010f * cosf(a * 3 + p.y * 60)) * .9f, 1);
        float w = .47f * (1 + y / .66f), wave = .018f * cosf(a * 7) * cl(-y * 4, 0, 1);
        ADD(plate(mx(ab(a) * .36f - w, y), r - .36f - wave - .10f * y * y, .016f, .01f) * .75f, 2);
        ADD(ell(p, v3(0, .22f, -.37f), v3(.075f, .065f, .06f)), 1);
        for (int i = -1; i <= 1; i += 2) { V q = rz(sub(p, v3(i * .04f, .2f, -.38f)), i * 1.05f); ADD(mx(ell(q, v3(0, -.14f, 0), v3(.07f, .17f, .02f)), 0 * q.x) * .8f, 1); }
        break; }
    case DOGTAGS: {
        V q = sub(p, v3(0, .20f, 0)); float a = atan2f(q.y / .28f, q.x / .33f), n = 36, b = (floorf(a / TAU * n) + .5f) / n * TAU;
        float da = ball(q, v3(.33f * cosf(b), .28f * sinf(b), -.10f * (sinf(b) + 1)), .024f);
        ADD(da, 1);
        float sw = .13f * sinf(T * .36f);
        for (int i = 0; i < 2; i++) {
            V t = rz(sub(p, v3(0, -.07f, i ? .045f : .0f)), (i ? .20f : -.24f) + sw * (i ? 1 : -.6f)); t.y += .215f;
            float dx = mx(ab(t.x) - .125f + .09f, 0), dy = mx(ab(t.y) - .205f + .09f, 0), d2 = hypotf(dx, dy) - .09f, hole = .022f - hypotf(t.x, t.y - .155f);
            ADD(mx(plate(d2, t.z, .02f, .01f), hole), 2);
            ADD(mx(plate(ab(d2 + .014f) - .012f, t.z, .03f, .008f), 0 * hole - 1), 3);
        }
        break; }
    case HIVIS: case RAINCOAT: case TACTICAL: case PUFFER: case BOMBER: case FIELDJACKET: case SUIT: case SANTACOAT: {
        FLARE = item == RAINCOAT ? .13f : item == SANTACOAT ? .10f : item == BOMBER ? -.03f : .03f;
        int sl = item == RAINCOAT || item == BOMBER || item == FIELDJACKET || item == SUIT;
        float B = chest(p), A = sl ? sleeve(p) : 9, su = down(p), LS = item == BOMBER ? .28f : .30f, HEM = item == TACTICAL ? -.30f : item == BOMBER ? -.30f : -.37f;
        float hole = mx(neck(p), .12f - p.y), th = .024f, cut = HEM - p.y;
        if (item == HIVIS) hole = mn(hole, vee(p, -.02f, .55f) * .8f);
        if (item == TACTICAL) hole = mn(hole, mx(vee(p, .16f, 1.1f), -9) * .7f);
        cut = mx(cut, -hole); cut = mx(cut, sl ? -A : -arms(p));
        float puff = item == PUFFER ? .042f * sqrtf(ab(sinf((p.y + .37f) * PI / .142f))) : 0;
        ADD(shell(B - .006f - puff * .4f, th + puff * .6f, cut) * (item == PUFFER ? .6f : .85f), 1);
        if (sl) ADD(mx(mx(ab(A) - th, su - LS), -B) * .9f, 1);
        float yc = p.y - .30f + .42f * mx(p.z, 0) + .0f, N = neck(p);                    /* round the neck, lower in front */
        float front = mx(ab(p.x) - .5f, -p.z);
        if (item == HIVIS) {
            float e = ab(ab(p.x) - .155f);
            ADD(mx(band(B - .012f, .026f, e, .036f), cut), 2);
            ADD(mx(band(B - .014f, .026f, p.y + .175f, .038f), cut), 2);
            ADD(mx(band(B - .010f, .030f, vee(p, -.02f, .55f) * .8f - .012f, .013f), -.02f - p.y), 6);
            ADD(mx(band(B - .010f, .030f, arms(p) - .008f, .012f), -9), 6);
            ADD(mx(band(B - .010f, .030f, HEM - p.y + .012f, .012f), -9), 6);
            ADD(mx(mx(band(B - .018f, .024f, p.x, .05f), ab(p.y + .275f) - .02f), -p.z), 3);
        } else if (item == RAINCOAT) {
            float cy = p.y - .325f + .50f * mx(p.z, 0); ADD(mx(ab(N - .015f - .25f * mx(cy, 0)) - .026f, mx(ab(cy) - .085f, p.z > 0 ? .012f + .5f * mx(cy, 0) - ab(p.x) : -9)) * .6f, 2);
            ADD(mx(mx(band(B - .016f, .024f, p.x - .02f, .045f), -p.z), cut), 2);
            for (int i = 0; i < 4; i++) ADD(ell(v3(p.x - .02f, p.y - .20f + i * .145f, 0), v3(0, 0, 0), v3(.022f, .022f, .5f)) > 0 ? 9 : mx(ab(B - .045f) - .012f, -p.z), 4);
            ADD(mx(mx(band(B - .018f, .030f, p.y + .10f, .035f), ab(ab(p.x) - .165f) - .072f), -p.z), 3);
            ADD(mx(band(B - .010f, .030f, HEM - p.y + .014f, .014f), -9), 2);
            ADD(mx(band(A - .010f, .030f, su - LS + .02f, .03f), -B), 2);
        } else if (item == TACTICAL) {
            ADD(mx(mx(band(B - .014f, .030f, ab(p.x) - .185f, .042f), .10f - p.y), -hole), 2);                    /* shoulder straps */
            ADD(mx(band(B - .010f, .032f, HEM - p.y + .02f, .024f), -9), 2);
            ADD(mx(band(B - .010f, .030f, arms(p) - .008f, .014f), -9), 2);
            for (int i = -1; i <= 1; i++) { V q = v3(p.x - i * .165f, p.y + .165f, p.z - .215f + .35f * i * i * .1f); q = ry(q, -i * .22f);
                ADD(box(q, v3(0, -.01f, 0), v3(.072f, .105f, .06f), .02f), 3); ADD(box(q, v3(0, .065f, .010f), v3(.078f, .042f, .06f), .014f), 7); ADD(box(q, v3(0, .018f, .066f), v3(.015f, .028f, .016f), .008f), 2); }
            { V q = v3(p.x, p.y - .045f, p.z - .20f); ADD(box(q, v3(0, 0, 0), v3(.10f, .045f, .025f), .012f), 7); }
            for (int i = -1; i <= 1; i += 2) ADD(mx(mx(band(B - .02f, .034f, p.y - .165f, .024f), ab(p.x - i * .185f) - .05f), -p.z), 6);
            { V q = v3(p.x, p.y - .33f, p.z + .06f); ADD(mx(hypotf(hypotf(q.x, q.y * 1.15f) - .115f, q.z) - .028f, -q.y), 4); }
        } else if (item == PUFFER) {
            float cy = p.y - .325f + .45f * mx(p.z, 0); ADD(mx(ab(N - .02f) - .028f - .020f * sqrtf(ab(cosf(cy * PI / .17f))), ab(cy) - .082f) * .6f, 2);
            ADD(mx(band(B - .02f, .062f, arms(p) - .012f, .022f), -9), 3);
            ADD(mx(mx(band(B - .032f, .030f, p.x, .018f), -p.z), mx(HEM - p.y, p.y - .30f)), 4);
        } else if (item == BOMBER) {
            float o = mx(.05f - ab(p.x) - .25f * mx(.30f - p.y, 0), -p.z) ; (void)o;
            float col = hypotf(N - .035f, yc) - .078f; if (p.z > 0) col = mx(col, .012f - ab(p.x));
            ADD(col * .85f + fur(p), 2);
            ADD(mx(hypotf(A - .008f, su - LS) - .046f, -9) * .9f + fur(p) * .6f, 2);
            ADD(band(B + .004f, .030f, p.y - HEM + .03f, .05f), 3);
            ADD(mx(mx(band(B - .010f, .024f, p.x, .014f), -p.z), HEM - p.y), 4);
            ADD(mx(mx(band(B - .010f, .026f, ab(p.x) * .8f - p.y * .45f - .205f + .0f, .014f), ab(p.y + .12f) - .06f), -p.z), 5);
        } else if (item == FIELDJACKET) {
            float col = mx(ab(N - .025f - .35f * mx(.33f - p.y, 0)) - .026f, mx(ab(yc - .03f) - .062f, p.z > 0 ? .02f + .5f * mx(yc + .0f, 0) - ab(p.x) : -9)); ADD(col * .7f, 2);
            ADD(mx(mx(band(B - .012f, .024f, p.x, .034f), -p.z), cut), 2);
            ADD(mx(band(B - .010f, .030f, HEM - p.y + .02f, .024f), -9), 2);
            ADD(mx(band(A - .010f, .030f, su - LS + .02f, .032f), -B), 2);
            for (int i = -1; i <= 1; i += 2) { V q = v3(p.x - i * .155f, p.y - .035f, p.z - .165f); q = ry(q, -i * .25f); ADD(box(q, v3(0, -.015f, 0), v3(.078f, .082f, .05f), .018f), 3); ADD(box(q, v3(0, .052f, .010f), v3(.084f, .034f, .05f), .010f), 4); }
        } else if (item == SUIT) {
            float e = vee(p, -.10f, .30f);
            ADD(mx(mx(band(B - .022f, .024f, e - .045f, .052f + .10f * mx(p.y + .05f, 0)), -.10f - p.y), hole * -1), 3);
            float cy = p.y - .325f + .50f * mx(p.z, 0); ADD(mx(ab(N - .01f) - .024f, mx(ab(cy) - .06f, p.z > 0 ? .012f + .6f * mx(cy, 0) - ab(p.x) : -9)) * .7f, 2);
            ADD(mx(band(A - .004f, .026f, su - LS - .02f, .028f), -B), 2);
            V r = v3(p.x + .135f, p.y - .075f, p.z - .222f); ADD(len(r) - .060f, 4); ADD(ell(r, v3(.045f, -.055f, -.01f), v3(.055f, .032f, .03f)), 5);
            ADD(mx(mx(band(B - .014f, .026f, p.y - .045f - .5f * ab(p.x - .165f), .03f), ab(p.x - .165f) - .05f), -p.z), 6);
            for (int i = 0; i < 2; i++) ADD(ball(p, v3(.0f, -.15f - i * .11f, .215f), .024f), 8);
        } else {
            float col = hypotf(N - .035f, yc) - .075f; if (p.z > 0) col = mx(col, .012f - ab(p.x));
            ADD(col * .85f + fur(p), 2);
            ADD(mx(mx(band(B - .022f, .034f, p.x, .05f), -p.z), mx(HEM - p.y, p.y - .20f)) * .8f + fur(p) * .7f, 2);
            ADD(mx(band(B - .018f, .046f, HEM - p.y + .03f, .055f), -9) * .85f + fur(p), 2);
            ADD((hypotf(arms(p), B - .01f) - .040f) * .8f + fur(p) * .6f, 2);
            ADD(band(B - .030f, .036f, p.y + .115f, .046f), 3);
            float bx = ab(p.x), by = ab(p.y + .115f) * 1.15f, f = ab(mx(bx, by) - .068f) - .020f; ADD(mx(mx(f, ab(B - .065f) - .022f), -p.z), 4);
            ADD(mx(mx(mx(bx - .06f, by - .012f), ab(B - .065f) - .02f), -p.z), 4);
        }
        break; }
    case HOTDOG: {
        float bend = .18f * p.x * p.x; V q = v3(p.x, p.y - bend, p.z);
        ADD(caps(q, v3(-.40f, .085f, 0), v3(.40f, .085f, 0), .128f), 1);
        float b = caps(q, v3(-.29f, -.06f, .125f), v3(.29f, -.06f, .125f), .165f); b = mn(b, caps(q, v3(-.29f, -.06f, -.125f), v3(.29f, -.06f, -.125f), .165f));
        b = smin(b, caps(q, v3(-.28f, -.12f, 0), v3(.28f, -.12f, 0), .12f), .1f);
        ADD(b, 2);
        float zz = .062f * sinf(q.x * 25), dz = hypotf((q.z - zz) * .62f, q.y - sqrtf(mx(.0184f - zz * zz, 0)) - .083f);
        ADD(mx(dz - .026f, ab(q.x) - .40f) * .6f, 3);
        break; }
    case BOX: {
        V c = v3(0, -.06f, 0); float o = box(p, c, v3(.36f, .28f, .29f), .012f), in = box(p, sub(c, v3(0, .06f, 0)), v3(.335f, .315f, .265f), .01f);
        float b = mx(o, -in);
        b = mx(b, -(hypotf(p.y - .0f, p.z) - .175f + 9 * (p.x > 0)));                               /* his head */
        b = mx(b, .02f - .14f + hypotf(ab(p.x) - .215f, p.y + .37f) > 0 ? b : -(hypotf(ab(p.x) - .215f, p.y + .37f) - .125f));   /* his legs */
        ADD(b, 1);
        for (int i = -1; i <= 1; i += 2) {
            V q = sub(p, v3(i * .355f, .215f, 0)); q = rz(q, i > 0 ? -1.05f : .62f); ADD(box(q, v3(i * .10f, 0, 0), v3(.11f, .012f, .28f), .008f), 2);
        }
        break; }
    case BANANA: {
        static const float X[6] = {-.24f, -.10f, .08f, .25f, .37f, .42f}, Y[6] = {-.10f, -.165f, -.165f, -.06f, .10f, .22f}, R[6] = {.19f, .205f, .20f, .165f, .10f, .06f};
        float b = 9; for (int i = 0; i < 5; i++) b = smin(b, rcone(p, v3(X[i], Y[i], 0), v3(X[i + 1], Y[i + 1], 0), R[i], R[i + 1]), .06f);
        V o = sub(p, v3(-.26f, -.085f, 0)); float face = dot(o, v3(-.87f, .5f, 0));
        ADD(mx(mx(b, face), -(caps(p, v3(-.5f, .05f, 0), v3(-.08f, -.15f, 0), .165f))), 1);
        ADD(rcone(p, v3(.42f, .2f, 0), v3(.45f, .39f, 0), .055f, .045f), 2);
        ADD(rcone(p, v3(.45f, .37f, 0), v3(.455f, .43f, 0), .052f, .056f), 3);
        /* the flaps start at the opening and fold back */
        for (int i = 0; i < 5; i++) {
            float a = TAU * (i + .5f) / 5; V n = v3(.5f * cosf(a), .87f * cosf(a), sinf(a));              /* out from the opening */
            V u = v3(-.87f, .5f, 0), w = v3(-.5f * sinf(a), -.87f * sinf(a), cosf(a)); V q = sub(o, mul(n, .185f));
            float N = dot(q, n), U = dot(q, u), W = dot(q, w);
            float th = atan2f(U, N - .0f), rr = hypotf(U, N);                                          /* an arc: up from the edge, then out and down */
            float L = cl(N, 0, .34f), sag = .13f * sinf(cl(N / .30f, 0, 1.15f) * PI * .80f) - .35f * L * L; (void)th; (void)rr;
            float wd = .105f * sqrtf(mx(1 - (L / .345f) * (L / .345f), .0f)) + .004f;
            float e = hypotf(mx(ab(W) - wd, 0), mx(ab(N - .165f) - .175f, 0));
            ADD((hypotf(e, mx(ab(U - sag + .6f * W * W) - .018f, 0)) - .012f) * .6f, U - sag + .6f * W * W > 0 ? 4 : 5);
        }
        break; }
    case MOONHELMET: {  /* only what isn't see-through: the bubble itself is drawn by clear_() */
        V c = v3(0, .05f, 0), q = sub(p, c); float r = len(q), el = q.y * .92f + q.z * .39f;                      /* the visor, pushed up over the front */
        ADD(mx(mx(ab(r - .418f) - .014f, .275f - el), ab(q.x) - .34f) * .8f, 1);
        for (int i = -1; i <= 1; i += 2) ADD(ell(p, v3(i * .405f, .09f, .02f), v3(.035f, .062f, .062f)) * .8f, 2);
        ADD(hoop(p, v3(0, -.345f, 0), .285f, .062f, .045f, .030f), 2);
        ADD(hoop(p, v3(0, -.292f, 0), .275f, .022f, .040f, .018f), 4);
        { V k = ry(p, .55f); ADD(box(k, v3(0, -.345f, .325f), v3(.052f, .040f, .022f), .012f), 3); }
        break; }
    case MOONSUIT: case CLASSICSUIT: case TRACKSUIT: {
        V q = sq(p); int moon = item == MOONSUIT; FLARE = moon ? 0 : item == CLASSICSUIT ? .05f : -.02f;
        float B = chest(q), A = sleeve(q), su = down(q), LS = .30f, N = neck(q), yc = q.y - .30f + .42f * mx(q.z, 0);
        float HEM = moon ? -.30f : item == CLASSICSUIT ? -.36f : -.30f, L = leg_(q, moon ? .158f : .138f, moon ? .150f : .118f), foot = -.82f - q.y;
        float hole = mx(N, .12f - q.y), fat = moon ? .014f : 0;
        float legs = mx(L, foot); if (moon) legs -= .010f * cosf((q.y + .56f) * 62) * cl(1 - ab(q.y + .56f) / .15f, 0, 1);
        float hips = mx(B + (moon ? 0 : .018f), mx(q.y - HEM - .10f, -.40f - q.y));
        float low = smin(legs, hips, .05f);
        float arm = mx(A, su - LS); if (moon) arm -= .010f * cosf((su - .15f) * 62) * cl(1 - ab(su - .15f) / .12f, 0, 1);
        float top = mx(B - fat, HEM - q.y);
        if (moon) ADD(mx(smin(smin(top, arm - .008f, .05f), low, .06f), -hole) * .75f, 1);
        else { ADD(low * .85f, 1); ADD(mx(mx(ab(B) - .024f, HEM - q.y), -hole) * .85f, 1); ADD(mx(mx(arm, -hole), -9) * .9f, 1); }
        if (moon) {
            ADD(mx(ab(N - .030f) - .048f, ab(yc - .030f) - .046f) * .7f, 3);                                       /* the neck ring */
            ADD(mx(band(A - .012f, .030f, su - LS + .022f, .026f), -B), 3); ADD(band(L - .008f, .030f, q.y + .785f, .028f), 3);
            ADD(mx(band(A - .010f, .022f, su - .015f, .026f), -B), 2); ADD(mx(band(L - .006f, .020f, q.y + .37f, .024f), -9), 2);
            ADD(band(mn(B, 9) - .012f, .022f, q.y + .235f, .022f), 12);                                             /* the belt */
            ADD(box(q, v3(0, -.045f, .205f), v3(.115f, .088f, .050f), .018f), 4);
            for (int i = -1; i <= 1; i++) ADD(ell(q, v3(i * .062f, -.018f, .256f), v3(.021f, .021f, .014f)) * .8f, i < 0 ? 5 : i ? 7 : 6);
            ADD(box(q, v3(0, -.085f, .254f), v3(.078f, .014f, .010f), .006f), 13);
            for (int i = -1; i <= 1; i += 2) { V a = v3(i * .105f, -.05f, .215f), b = v3(i * .185f, -.10f, .185f), c = v3(i * .245f, -.03f, .12f); ADD(mn(caps(q, a, b, .020f), caps(q, b, c, .020f)), 7); }
            ADD(box(q, v3(0, .13f, -.265f), v3(.245f, .31f, .115f), .05f), 8); ADD(box(q, v3(0, .39f, -.265f), v3(.225f, .055f, .100f), .03f), 14);
        } else if (item == CLASSICSUIT) {
            float e = vee(q, -.10f, .30f);
            ADD(mx(mx(band(B - .022f, .024f, e - .045f, .052f + .10f * mx(q.y + .05f, 0)), -.10f - q.y), hole * -1), 3);
            float cy = q.y - .325f + .50f * mx(q.z, 0); ADD(mx(ab(N - .01f) - .024f, mx(ab(cy) - .06f, q.z > 0 ? .012f + .6f * mx(cy, 0) - ab(q.x) : -9)) * .7f, 2);
            ADD(mx(band(A - .010f, .020f, su - LS - .018f, .026f), -B), 2);
            ADD(mx(mx(band(B - .012f, .022f, q.y - .055f, .014f), ab(q.x - .165f) - .05f), -q.z), 6);
            for (int i = 0; i < 2; i++) ADD(ball(q, v3(0, -.15f - i * .11f, .215f), .026f), 8);
            for (int i = -1; i <= 1; i += 2) ADD(mx(mx(band(B - .010f, .022f, q.y + .215f, .016f), ab(q.x - i * .175f) - .062f), -q.z), 3);
        } else {
            float cy = q.y - .335f + .45f * mx(q.z, 0); ADD(mx(ab(N - .012f) - .026f, mx(ab(cy) - .075f, q.z > 0 ? .010f + .35f * mx(cy, 0) - ab(q.x) : -9)) * .6f, 5);
            ADD(mx(mx(band(B - .010f, .022f, q.x, .015f), -q.z), mx(HEM - q.y, q.y - .30f)), 4);
            ADD(band(B - .004f, .030f, q.y - HEM + .010f, .034f), 3);
            ADD(mx(band(A - .002f, .024f, su - LS + .024f, .032f), -B), 3); ADD(band(L - .002f, .022f, q.y + .785f, .036f), 3);
        }
        h.d *= SK;
        break; }
    default: {   /* the paws */
        for (int far = 0; far < 2; far++) {
            V q = boot_at(p, far); float top = .27f, r = .15f, toe = .22f, low = 0;
            if (item == RAINBOOTS) { top = .33f; r = .17f; toe = .25f; }
            if (item == COMBATBOOTS) { top = .36f; r = .145f; }
            if (item == SANTABOOTS) { top = .26f; r = .155f; }
            if (item == TWOTONE) { top = -.02f; r = .15f; toe = .30f; low = 1; }
            if (item == SLIDES) { top = .36f; r = .125f; toe = .2f; }
            if (item == MOONBOOTS) { top = .27f; r = .182f; toe = .27f; }
            float sh = cone(q, -.34f, r * .95f, top, r * (item == RAINBOOTS ? 1.12f : 1.02f)) - .012f;
            float ft = mx(ell(q, v3(-.115f, -.31f, 0), v3(toe, .19f, .175f)), -.40f - q.y);
            float up = smin(sh, ft, low ? .12f : .10f), hollow = cyl(q, r * .84f, top - .3f, top + .1f, .02f);
            float solex = ell(v3(q.x, 0, q.z), v3(-.085f, 0, 0), v3(toe + .045f, .5f, .195f));
            float sole = plate(solex, q.y + .385f, item == MOONBOOTS ? .066f : item == SLIDES || item == RAINBOOTS ? .05f : .042f, .02f) * .8f;
            if (item == SLIDES) {
                ADD(mx(up, -hollow), 1);
                ADD(sole, 2);
                ADD(mx(mx(shell(up - .022f, .03f, ab(q.x + .19f) - .085f), -.39f - q.y), q.y + .12f + .5f * (q.x + .19f)) * .9f, 3);
                continue;
            }
            ADD(mx(up, -hollow), 1);
            ADD(sole, 2);
            if (item == BOOTS) { ADD(mx(mx(band(up, .03f, q.y - .02f, .05f), -1), -hollow), 3); ADD(mx(band(up, .022f, q.y - .235f, .035f), -hollow), 4); }
            if (item == RAINBOOTS) { ADD(mx(band(up, .024f, q.y - .31f, .03f), -hollow), 3); ADD(band(up, .02f, q.y + .31f, .03f), 3); }
            if (item == COMBATBOOTS) { ADD(mx(band(up, .022f, q.y - .33f, .035f), -hollow), 4); }
            if (item == MOONBOOTS) { ADD(mx(band(up, .030f, q.y - .235f, .042f), -hollow), 4); ADD(mx(band(up, .026f, q.y + .06f, .036f), -hollow), 3); ADD(box(q, v3(-.185f, -.06f, .0f), v3(.030f, .050f, .062f), .012f), 5); }
            if (item == SANTABOOTS) ADD(hoop(q, v3(0, .25f, 0), r + .015f, .085f, .07f, .06f) + fur(p), 3);
            if (item == TWOTONE) { ADD(mx(mx(band(up, .02f, q.y + .03f, .03f), -1), -hollow), 4); }
        }
    } }
    return h;
}

/* what the see-through plastic is hit by, the cone's or the moon helmet's bubble: the distance to its wall */
static float clear_(int item, V p) { if (item == MOONHELMET) return mx(ab(ball(p, v3(0, .05f, 0), .425f)) - .006f, -.31f - p.y); V q = v3(p.y, p.x, p.z); float t = cl((p.x + .40f) / .76f, 0, 1); return mx(ab(hypotf(q.x, q.z) - mix(.43f, .19f, t)) * .95f - .006f, mx(-.40f - p.x, p.x - .36f)); }

/* ---- patterns: another material on the same shape ---- */
static int camo(V p) { float a = noise(v3(p.x * 6.5f + 3, p.y * 7.5f, p.z * 6.5f)), b = noise(v3(p.x * 6 + 20, p.y * 8 + 7, p.z * 6 + 3)); return a > .60f ? 8 : b > .58f ? 9 : a < .30f ? 10 : 7; }
static float seam(V p) { p = mul(p, 1 / len(p)); float best = 9; for (int i = 0; i < 90; i++) { float t = i * TAU / 90; V c = v3(.72f * cosf(t) + .28f * cosf(3 * t), .72f * sinf(t) - .28f * sinf(3 * t), .898f * sinf(2 * t)); best = mn(best, len(sub(p, c))); } return best; }
static int paint(int item, int m, V p, V n) {
    dv = 0; flat_ = 0; float a = atan2f(p.x, p.z);
    switch (item) {
    case BEANIE:
        if (hypotf(p.x, p.z) < .33f && p.y < -.1f && n.y < .2f && m != 3 && dot(v3(p.x, 0, p.z), n) < 0) { dv = -.5f; return 1; }
        if (m == 1) dv = fr(a / TAU * 14) < .28f ? -.22f : 0; if (m == 2) dv = fr(a / TAU * 18) < .3f ? -.24f : .05f; break;
    case PROPELLER:
        if (m == 1 && p.y < .2f) { if (dot(v3(p.x, 0, p.z), n) < 0) { dv = -.4f; return 6; } int k = (int)floorf(fr(a / TAU + .083f) * 6); float e = fr(fr(a / TAU + .083f) * 6); static const int C[6] = {4, 1, 2, 7, 1, 2}; if (e < .06f) dv = -.25f; return C[k]; } break;
    case PARTYHAT:
        if (m == 1) { if (dot(v3(p.x, .1f, p.z), n) < 0) { dv = -.4f; return 1; } return fr(a / TAU * 2 + p.y * 2.1f) < .5f ? 1 : 2; } break;
    case HELMET: if (m <= 2) { if (m == 1 && dot(v3(p.x, p.y + .1f, p.z), n) < 0) { dv = -.4f; return 3; } return camo(p); } break;
    case FEDORA: if (m == 4 && ON(rz(sub(p, v3(.25f, -.12f, .24f)), .42f).x, 0, .009f)) return 5; if (m == 1 && n.y < 0) dv = -.2f; break;
    case PLUNGER: if (m == 1 && dot(v3(p.x, 0, p.z), n) < -.05f) dv = -.5f; break;
    case SANTAHAT: if (m == 1) { float f = sinf(p.x * 9 + p.y * 19); if (f > .93f && p.y > -.1f) dv = -.25f; if (p.y < -.2f && n.y < 0) dv = -.5f; } break;
    case VISOR: if (m == 1) { flat_ = 1; if (p.z < -.2f || n.z < 0) return 6; float s = p.x + p.y * .9f - (fr(T / 26.f) * 1.9f - .8f); if (ON(s, 0, .07f)) return 5; if (ON(s, .13f, .025f)) return 5; return p.y > .06f ? 5 : p.y > -.045f ? 4 : 3; } break;
    case GLASSES: case SIXSEVEN: if (m < 3) { float h2 = item == GLASSES ? .165f : .32f; dv = p.y > h2 * .45f ? .02f : p.y < -h2 * .62f ? -.40f : -.17f; } break;
    case CONE: break;
    case COLLAR: { float r = hypotf(p.x, p.z);
        if (m == 1) { if (r < .38f && dot(v3(p.x, 0, p.z), n) < 0) return 4; if (ON(ab(p.y - .1f), .046f, .011f) && fr(a / TAU * 26) < .55f) return 5; }
        if (m == 3) { V t = rz(sub(p, v3(0, -.03f, .415f)), .16f * sinf(T * .39f)); t.y += .135f; float b = mn(mn(hypotf(ab(t.x) - .042f, ab(t.y) - .017f) - .023f, box(v3(t.x, t.y, 0), v3(0, 0, 0), v3(.042f, .014f, 1), 0)), 9); if (b < 0 && n.z > .5f) dv = -.45f; } break; }
    case BOWTIE: case TUXBOW: if (m == 1 && dot(v3(p.x, 0, p.z + .26f), n) < 0) dv = -.3f; if (m == 2) { float g = atan2f(p.y, ab(p.x)); if (fr(g * 13 / TAU + .5f) < .2f && ab(p.x) < .32f) dv = -.2f; } break;
    case TIE: if (m == 1 && dot(v3(p.x, 0, p.z + .24f), n) < 0) dv = -.25f; if (m == 2 && fr((p.x + p.y) * 6.2f) < .3f) return 4; break;
    case SCARF: if (m == 1) dv = fr(atan2f(p.x, p.z) * 20 / TAU + (p.y - .2f) * 14 / TAU + .5f) < .35f ? -.22f : .04f; else { if (fr(p.y * 13) < .34f) dv = -.16f; if (p.y < (m == 2 ? -.36f : -.19f) && p.y > (m == 2 ? -.42f : -.25f)) return 4; } break;
    case BANDANA: if (m == 2) { float y = p.y - .22f, u = a * .36f, gx = fr(u / .15f + (((int)floorf(y / .105f)) & 1) * .5f) - .5f, gy = fr(y / .105f) - .5f; if (dot(v3(p.x, 0, p.z), n) < 0) dv = -.3f; else if (hypotf(gx * .15f, gy * .105f) < .023f && y < -.07f) { flat_ = 1; return 3; } } break;
    case DOGTAGS: if (m == 2) for (int i = 1; i >= 0; i--) { V t = rz(sub(p, v3(0, -.07f, i ? .045f : 0)), (i ? .20f : -.24f) + .13f * sinf(T * .36f) * (i ? 1 : -.6f)); t.y += .215f; if (i == 1 && p.z < .02f) continue;
            float b = mn(hypotf(ab(t.x) - .043f, ab(t.y - .05f) - .018f) - .024f, box(v3(t.x, t.y - .05f, 0), v3(0, 0, 0), v3(.043f, .014f, 1), 0)); if (b < 0) dv = -.5f; if (ab(t.x) < .07f && (ON(t.y, -.055f, .013f) || (ON(t.y, -.115f, .013f) && t.x < .03f))) dv = -.42f; break; } break;
    case HIVIS: case RAINCOAT: case TACTICAL: case PUFFER: case BOMBER: case FIELDJACKET: case SUIT: case SANTACOAT: {
        FLARE = item == RAINCOAT ? .13f : item == SANTACOAT ? .10f : item == BOMBER ? -.03f : .03f;
        int sl = item == RAINCOAT || item == BOMBER || item == FIELDJACKET || item == SUIT, fr_ = p.z > .02f;
        float B = chest(p), A = sl ? sleeve(p) : 9, HEM = item == BOMBER ? -.30f : -.37f;
        if (m == 1 && (mn(B, A) < -.012f)) return 11;
        if (m == 2 && (item == RAINCOAT || item == PUFFER || item == FIELDJACKET || item == SUIT) && neck(p) < .02f && p.y > .1f && dot(v3(p.x, 0, p.z - .015f), n) < 0) { if (item == FIELDJACKET) return 11; dv = -.32f; }
        if (item == HIVIS && m == 1 && fr_ && ON(p.x, 0, .009f)) { dv = -.5f; return 11; }
        if (item == TACTICAL && m == 1 && fr((p.y + .3f) * 9) < .28f) dv = -.22f;
        if (item == PUFFER && m == 1 && fr((p.y + .37f) / .142f + .1f) < .2f) dv = -.35f;
        if (item == PUFFER && m == 4 && fr(p.y * 16) < .4f) dv = -.4f;
        if (item == BOMBER) { if (m == 3 && fr((ab(p.x) > .2f ? p.z : p.x) * 21) < .4f) dv = -.25f; if (m == 4 && fr(p.y * 16) < .45f) dv = -.5f; }
        if (item == RAINCOAT && m == 1 && ab(A) < ab(B) && 0) dv = -.1f;
        if (item == FIELDJACKET) { if (m == 1) return camo(p); if (m == 2) { if (fr_ && ab(p.x) < .02f && p.y < .2f && fr(p.y * 7.5f) < .3f) { flat_ = 1; return 12; } return 9; } if (m == 3) return camo(add(p, v3(.2f, .3f, 0)));
            if (m == 4) { float bx = p.x - .155f, by = p.y - .083f; if (mn(hypotf(ab(bx) - .036f, ab(by) - .014f) - .019f, box(v3(bx, by, 0), v3(0, 0, 0), v3(.036f, .012f, 1), 0)) < 0) { flat_ = 1; return 12; } return 9; } }
        if (item == SUIT) {
            if (m == 1 && fr_ && vee(p, -.10f, .30f) < 0) { if (ab(p.x) < .017f && fr(p.y * 9) < .38f) return 10; return 2; }
            if (m == 1 && fr_ && p.y < -.10f && ON(p.x, .03f - .5f * mx(-.28f - p.y, 0), .008f)) { dv = -.5f; return 11; }
            if (m == 3) { float e = vee(p, -.10f, .30f) - .045f - .052f - .10f * mx(p.y + .05f, 0); if (e > -.022f) { dv = -.3f; return 11; } dv = .08f; return 1; }
            if (m == 4) { float gx = p.x + .135f, gy = p.y - .075f, g = atan2f(gx, gy), R = hypotf(gx, gy); if (fr(g / TAU * 1.5f + R * 18) < .3f) dv = -.45f; }
            if (m == 1) { float u = ab(A) < ab(B) ? p.z * 1.0f + .02f : p.x; if (ab(A) >= ab(B) && ab(p.x) > .22f) u = p.z; if (fr(u / .079f + .5f) < .20f) return 7; } }
        (void)HEM; break; }
    case HOTDOG: if (m == 2) { float y = p.y - .18f * p.x * p.x; if (y > -.015f + .02f * noise(mul(p, 12)) && ab(p.z) < .17f) return 4; if (noise(mul(p, 26)) > .80f && y > -.17f) return 4; } if (m == 1 && noise(v3(p.x * 9, p.y * 20, p.z * 20)) > .74f) dv = -.16f; break;
    case BOX: {
        if (m == 1) { V q = v3(p.x, p.y + .06f, p.z); if ((ab(q.x) < .35f && ab(q.z) < .28f && q.y < .27f)) { dv = -.12f; return 5; }
            if (n.y > .7f) { if (ab(p.x) < .055f) return 3; if (ON(p.x, .0f, .062f)) dv = -.2f; }
            if (ab(n.z) > .7f) { if (ab(p.x) < .05f && p.y > -.0f) return 3; float x = ab(p.x) - .2f, y = p.y - .05f; if ((ab(x) < .018f && y > -.09f && y < .06f) || (y > .02f && y < .10f && ab(x) < (.10f - y) * .85f) || (ON(y, -.125f, .013f) && ab(x) < .07f)) { flat_ = 1; return 4; } }
            if (n.x > .7f && ON(p.y, -.03f, .035f) && ab(p.z) < .13f) return 4; }
        if (m == 2 && n.y < 0) dv = -.15f; break; }
    case BANANA: if (m == 1) { V o = sub(p, v3(-.26f, -.085f, 0)); (void)o; float g = atan2f(p.z, p.y + .13f); if (caps(p, v3(-.5f, .05f, 0), v3(-.08f, -.15f, 0), .165f) < .008f) return 6;
            float bx = p.x - .10f, by = p.y + .10f; if (p.z > 0 && hypotf(bx, by) < .085f) { flat_ = 1; float b = mn(hypotf(ab(bx) - .034f, ab(by) - .015f) - .02f, box(v3(bx, by, 0), v3(0, 0, 0), v3(.034f, .012f, 1), 0)); return b < 0 ? 8 : 7; }
            if (ON(fr(g / TAU * 5), .5f, .05f)) dv = -.25f; if (p.x > .30f) return 9; } break;
    case TENNIS: if (seam(p) < .085f) { return 2; } dv = .16f * (noise(mul(p, 22)) - .5f); break;
    case DISC: { float r = hypotf(p.x, p.z); if (p.y > 0 && r > .20f && r < .285f) return 2; if (p.y < -.02f) dv = -.25f; if (p.y > 0 && ON(r, .37f, .012f)) dv = -.25f; break; }
    case ROPE: { V q = p; q.y += .30f * q.x * q.x - .03f; float a = atan2f(q.z, q.y), u; if (m == 1) u = a / TAU * 1.f + q.x * 21 / TAU / 3; else if (m == 2) { float s = q.x > 0 ? 1 : -1; V k = rz(sub(q, v3(s * .27f, 0, 0)), s * .35f); u = k.x * 3.6f + .5f; } else u = a / TAU * 2; float f = fr(u) * 3; int k = (int)f; if (fr(f) < .16f) dv = -.35f; return k == 0 ? 1 : k == 1 ? 2 : 3; }
    case DUCK: if (m == 4 && p.y > .238f && p.x > -.262f) { flat_ = 1; return 5; } if (m == 1 && p.y < -.3f) dv = -.1f; if (m == 3 && ON(p.y, .106f, .008f)) dv = -.5f; break;
    case BISCUIT: { if (ab(p.z) > .06f) { float u = p.x * 13 + 3, w = p.y * 13 + 5; if (noise(v3(u, w, p.z > 0 ? 4 : 9)) > .80f) return 2; } break; }
    case BUCKET: if (m == 1) { if (dot(v3(p.x, 0, p.z), n) < 0) { dv = -.5f; return 1; }
            V q = v3(p.x, p.y + .10f, 0); if (p.z > 0 && hypotf(q.x / .19f, q.y / .165f) < 1) { flat_ = 1; V b = v3(ab(q.x), ab(q.y), 0); return mn(hypotf(b.x - .088f, b.y - .040f) - .050f, mx(b.x - .09f, b.y - .032f)) < 0 ? 3 : 4; }
            if (fr(a / TAU * 12 + .25f) < .5f) return 2; } break;
    case MOONHELMET: if (m == 1 && dot(sub(p, v3(0, .05f, 0)), n) < 0) dv = -.35f; else if (m == 1) { V q = sub(p, v3(0, .05f, 0)); float el = q.y * .92f + q.z * .39f; dv = el < .300f ? -.45f : ON(el, .352f, .014f) && q.x < .10f && q.x > -.20f && q.z > 0 ? .5f : -.12f; } if (m == 2 && p.y < -.2f && dot(v3(p.x, 0, p.z), n) < 0) dv = -.35f; break;
    case MOONSUIT: case CLASSICSUIT: case TRACKSUIT: {
        V q = sq(p); FLARE = item == MOONSUIT ? 0 : item == CLASSICSUIT ? .05f : -.02f; int fr_ = q.z > .02f; float A = sleeve(q), B = chest(q), su = down(q), L = leg_(q, .138f, .118f), HEM = item == CLASSICSUIT ? -.36f : -.30f;
        int in = neck(q) < .02f && q.y > .08f && dot(v3(q.x, 0, q.z - .015f), n) < 0, onleg = q.y < HEM - .01f, onarm = !onleg && A < B;
        if (m == 1 && in) return 11;
        if (item == MOONSUIT) {
            if (m == 1 && onleg && ON(q.y, -.56f, .14f) && cosf((q.y + .56f) * 62) < -.55f) dv = -.22f;
            if (m == 1 && onarm && ON(su, .15f, .11f) && cosf((su - .15f) * 62) < -.55f) dv = -.22f;
            if (m == 1 && fr_ && !onarm && !onleg) { float x = q.x - PATCH_X, y = q.y - PATCH_Y; if (hypotf(x, y) < .068f) { flat_ = 1; return hypotf(x + .006f, y) < .047f && hypotf(x - .020f, y - .010f) > .040f ? 10 : 9; } }
            if (m == 3 && in) dv = -.35f;
            if (m == 8 && n.z < -.7f) { if (ON(q.y, .16f, .014f)) { dv = -.4f; } if (ON(q.x, .115f, .032f) && q.y < .09f && q.y > -.10f) { flat_ = 1; return 2; } if (q.x < .04f && q.x > -.16f && q.y < .08f && q.y > -.10f && fr((q.y + .1f) * 15) < .4f) dv = -.4f; }
            if (m == 5) dv = fr(T / 16.f) < .5f ? .2f : -.45f; if (m == 6) dv = fr(T / 32.f + .3f) < .5f ? .2f : -.45f;
        } else if (item == CLASSICSUIT) {
            if (m == 2 && in) { dv = -.32f; }
            if (m == 1 && fr_ && !onarm && vee(q, -.10f, .30f) < 0) { if (ab(q.x) < .017f && fr(q.y * 9) < .38f) return 10; return 2; }
            if (m == 1 && fr_ && !onarm && !onleg && q.y < -.10f && ON(q.x, .03f - .5f * mx(-.28f - q.y, 0), .010f)) { dv = -.5f; return 11; }
            if (m == 1 && onleg && fr_ && ON(ab(q.x), .135f + (-.26f - q.y) * .069f, .010f)) dv = .22f;             /* the crease */
            if (m == 3 && q.y > -.12f) { float e = vee(q, -.10f, .30f) - .045f - .052f - .10f * mx(q.y + .05f, 0); if (e > -.022f) { dv = -.3f; return 11; } }
            if (m == 3 && q.y < -.12f) { dv = -.1f; return 7; }
        } else {
            if (m == 5 && in) { dv = -.3f; return 1; }
            if (m == 5 && q.y - .335f + .45f * mx(q.z, 0) > .042f) return 2;
            if (m == 3 && fr((onleg ? atan2f(ab(q.x) - .17f, q.z) * .13f : ab(q.x) > .22f ? q.z : q.x) * 21) < .4f) dv = -.25f;
            if (m == 4 && fr(q.y * 16) < .45f) dv = -.5f;
            if (m == 1 && onarm) { V d = v3(.815f, .579f, 0); float off = q.z; if (ON(off, .012f, .036f) && (ab(n.x) * d.x + n.y * d.y) > .1f) return 2; }                /* the stripe, down the outside */
            if (m == 1 && onleg && ab(q.x) > .15f && ON(q.z, .040f, .036f)) return 2;
            if (m == 1 && fr_ && !onarm && !onleg) { float x = q.x - .150f, y = q.y - .10f; if (mn(hypotf(ab(x) - .044f, ab(y) - .018f) - .024f, box(v3(x, y, 0), v3(0, 0, 0), v3(.044f, .015f, 1), 0)) < 0) { flat_ = 1; return 2; } }
        }
        (void)L; break; }
    default: for (int far = 0; far < 2; far++) {
        V q = boot_at(p, far), o = boot_at(p, !far); if (hypotf(q.x + .06f, q.z) > hypotf(o.x + .06f, o.z)) continue;
        if (m == 1 && dot(v3(q.x, 0, q.z), n) < 0 && q.y > -.1f && hypotf(q.x, q.z) < .16f) { dv = -.6f; return item == TWOTONE ? 2 : 1; }
        if (item == BOOTS) { if (m == 1 && q.x < -.20f && q.y < -.2f) dv = -.22f; if (m == 2 && fr(q.x * 12) < .3f) dv = -.3f; }
        if (item == COMBATBOOTS) { if (m == 1 && n.x < -.25f && ab(q.z) < .075f && q.y > -.17f) { float y = fr((q.y + .17f) * 8.5f); if (ab(y - .5f - q.z * 2.2f * (((int)floorf((q.y + .17f) * 8.5f) & 1) ? 1 : -1)) < .19f) { flat_ = 1; return 3; } dv = -.25f; } if (m == 1 && ON(q.x + .14f, 0, .01f) && q.y < -.2f) dv = -.3f; if (m == 2 && fr(q.x * 12) < .3f) dv = -.3f; }
        if (item == TWOTONE) { if (m == 1) { if (q.x > .07f) return 3; if (q.x < -.21f) return 3; if (ON(q.x, -.205f, .012f) || ON(q.x, .06f, .01f)) dv = -.3f; if (n.y > .1f && ab(q.z) < .07f && q.x < -.08f && fr(q.x * 17) < .45f) { flat_ = 1; return 5; } } }
        if (item == SLIDES) { if (m == 1) { if (ON(q.y, .29f, .028f)) return 4; if (ON(q.y, .19f, .028f)) return 5; if (q.y > -.2f && q.y < .13f && fr(atan2f(q.x, q.z) * 3.2f) < .25f) dv = -.12f; } if (m == 3) { if (ON(q.x, -.20f, .032f) && q.y > -.36f && ab(q.z) < .10f) { flat_ = 1; return 6; } } if (m == 2 && q.y < -.395f) dv = -.25f; }
        if (item == MOONBOOTS) { if (m == 2 && fr(q.x * 11) < .34f) dv = -.35f; if (m == 1 && ON(q.y, .10f, .012f)) dv = -.25f; if (m == 1 && q.x < -.20f && q.y < -.2f) dv = -.1f; }
        if (item == SANTABOOTS && m == 2 && fr(q.x * 12) < .3f) dv = -.2f;
        break; }
    }
    return m;
}

static V to_obj(V p, float yaw, float pitch, float roll) { return ry(rx(rz(p, -roll), -pitch), -yaw); }
static V from_obj(V p, float yaw, float pitch, float roll) { return rz(rx(ry(p, yaw), pitch), roll); }

/* size: pixels per unit; cx, cy: where the middle goes; mat, shade, gleam, depth: w*h. aa samples a side. see: 0 the piece, 1 the cone's plastic */
void render(int item, int w, int hh, float cx, float cy, float size, float yaw, float pitch, float roll, float t, int aa, int see,
            unsigned char *mat, float *shade, float *gleam, float *depth) {
    T = t; const float light[3] = {-.42f, .68f, .60f}; float ll = sqrtf(light[0] * light[0] + light[1] * light[1] + light[2] * light[2]);
    V L = v3(light[0] / ll, light[1] / ll, light[2] / ll), hv = v3(L.x, L.y, L.z + 1); hv = mul(hv, 1 / len(hv));
    V dir = to_obj(v3(0, 0, -1), yaw, pitch, roll);
    for (int y = 0; y < hh; y++) for (int x = 0; x < w; x++) {
        int i = y * w + x, cnt[16] = {0}, hits = 0; float sv[16] = {0}, sg[16] = {0}, dz = 9; mat[i] = 0; shade[i] = gleam[i] = 0; depth[i] = 9;
        float px0 = (x + .5f - cx) / size, py0 = -(y + .5f - cy) / size; if (hypotf(px0, py0) > .82f) continue;
        for (int s = 0; s < aa * aa; s++) {
            float px = px0 + ((s % aa + .5f) / aa - .5f) / size, py = py0 + ((s / aa + .5f) / aa - .5f) / size;
            V o = to_obj(v3(px, py, .85f), yaw, pitch, roll); float d = 0; H h = {9, 0}; int ok = 0;
            for (int k = 0; k < 130 && d < 1.75f; k++) { V p = add(o, mul(dir, d)); if (see) { h.d = clear_(item, p); h.m = 1; } else h = map(item, p); if (h.d < .0018f) { ok = 1; break; } d += mx(h.d * .8f, .0015f); }
            if (!ok) continue;
            V p = add(o, mul(dir, d)); const float e = .006f;
            if (see && item == MOONHELMET) { hits++; cnt[1]++; V u = from_obj(sub(p, v3(0, .05f, 0)), yaw, pitch, roll); float R = hypotf(u.x, u.y) / .425f, g = atan2f(u.y, u.x);       /* the shine stays where the light is */
                sv[1] += (ON(R, .80f, .060f) && g > 2.55f) || (ON(R, .80f, .055f) && g < -2.85f) || (ON(R, .84f, .035f) && g > -.75f && g < -.20f) ? 1 : 0; continue; }
            if (see) { hits++; cnt[1]++; float g = atan2f(p.y, p.z); sv[1] += ON(g, .95f, .07f) || ON(g, .74f, .025f) ? 1 : 0; continue; }
            V n = v3(map(item, v3(p.x + e, p.y, p.z)).d - map(item, v3(p.x - e, p.y, p.z)).d, map(item, v3(p.x, p.y + e, p.z)).d - map(item, v3(p.x, p.y - e, p.z)).d, map(item, v3(p.x, p.y, p.z + e)).d - map(item, v3(p.x, p.y, p.z - e)).d);
            n = mul(n, 1 / mx(len(n), 1e-6f));
            int m = paint(item, h.m, p, n); float extra = dv; int fl = flat_;
            float ao = cl(map(item, add(p, mul(n, .05f))).d / .05f, 0, 1) * .5f + cl(map(item, add(p, mul(n, .12f))).d / .12f, 0, 1) * .5f;
            V nv = from_obj(n, yaw, pitch, roll);
            float v = fl ? 1 : cl(.5f + .5f * dot(nv, L) + extra - .30f * (1 - ao), 0, .999f), g = fl ? 0 : powf(mx(dot(nv, hv), 0), 22) * (extra < -.1f ? 0 : 1);
            hits++; cnt[m]++; sv[m] += v; sg[m] += g; dz = mn(dz, d);
        }
        if (hits * 2 < aa * aa) continue;
        int b = 1; for (int m = 1; m < 16; m++) if (cnt[m] > cnt[b]) b = m;
        mat[i] = b; shade[i] = sv[b] / cnt[b]; gleam[i] = sg[b] / cnt[b]; depth[i] = dz;
    }
}

"""Every clip in the app's ronda_anim.json as name -> function returning its frames, drawn by the repo's own
generators (ClaudeDrawItems). Import dress.py first when the clips should be dressed.
The petting and sleeping clips are added by build.py (pet.py, pet2.py, sleep.py)."""
import os, sys
GEN = os.environ.get('RONDA_GEN', os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
if GEN not in sys.path: sys.path.insert(0, GEN)


def clip_groups():
    import anim, walk, fall, grab, look, feed
    import bark as BK, happy as HP, packet as PK, jump as JP
    import ballchase as B, offer as O, ballwait as W, bone, tricks, bowl_fetch, snack, paw_shake, high_five, flip, kiss_clips, rope, window_grab
    G = {}
    for mod in (anim, walk, fall, grab, look, BK, HP, PK, JP):
        for n in mod.SEQ:
            G[n] = (lambda m=mod, n=n: m.render(n))
    for n in feed.SEQ:
        G[n] = (lambda n=n: feed.render(n))                    # the dog only: the app draws the bowl
    for mod, cl in ((B, B.clips()), (O, O.clips())):
        for n, c in cl.items():
            G[n] = (lambda m=mod, c=c: [m.render_one(k, f, with_ball=False) for k, f in c['seq']])
    for n, c in W.clips().items():
        G[n] = (lambda c=c: [W.render_one(k, f) for k, f in c['seq']])
    G.update(bone.CLIPS)                                          # the bone is drawn in, like the petting hand
    G.update(tricks.CLIPS)
    G.update(kiss_clips.CLIPS)                                    # the close-up between them has its own clothes: kisswear.py
    G.update(flip.CLIPS)
    G.update(paw_shake.CLIPS)                                     # the dog only: the app draws the hand
    G.update(high_five.CLIPS)                                     # your cursor is the hand; the rays and the heart are drawn in
    G.update(bowl_fetch.CLIPS)                                    # the dog only: the app draws the bowl
    G.update(rope.CLIPS)                                          # the rope is drawn in, only the bit in his teeth in the tug clips
    G.update(window_grab.CLIPS)                                   # the dog only: the window is the real one
    G.update(snack.CLIPS)                                         # the biscuit and the crumbs are drawn in
    return G

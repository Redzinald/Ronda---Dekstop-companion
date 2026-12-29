# Ronda's look in the app

These scripts draw every clip, the clothes on it and the kiss close-up as they are in the app. They hook the older scripts in `ClaudeDrawItems/`: those give the poses, these the coat, body, paws, bows and the 32 fps frames.

```
pip install numpy pillow scipy opencv-python
python ClaudeDrawItems/new_look/make.py            # everything, about 1.5 hours on 2 cores
python ClaudeDrawItems/new_look/make.py clips      # one step: clips, clothes, kiss, fast, install
```

Only `install` changes the app's files. The rest is made in this folder, gitignored.

## Which file does what

- `newdog.py` (with `views.py`, `spin.py`): the hook. `d1p.npy` is the approved standing picture; every pose takes its coat from there.
- `fur.py` the hairs, `heads3.py` + `heads3b.py` the head, `neck.py`, `paws.py`, `bow.py` the two play bows.
- `wearfix.py`: the hot dog, harness and box, fitted to the new body.
- `kiss_make.py`: the close-up, from `kiss.py` and `kissface.py` one folder up with the new colours.
- `sel.py`: the 42 clips at 32 fps. `tween.py`: takes two drawn frames apart into joints, outlines, paws, head and tail, and draws the pose halfway. No blended pictures, no motion blur.
- `base/`: `ronda_anim.json` and `sounds.json` at 16 fps. `fast` doubles these, so **a new clip, move or cue goes in here too**, or `install` loses it.

- `duck32.py`: the squeaky duck's 34 clips and their clothes. Not part of `make.py`: **run `duck32.py install` again after `make.py install`**, or the duck is lost. Its start says how.
- `../trick_signs/`: the tricks that go wrong and his clips under the signs (10 clips). Not part of `make.py` either: **run its `build.py install` again after `make.py install`**.

## Checks

- `chk32.py` and `meta32.py`: the new frames lie between their neighbours, nothing below the floor, planted paws don't slide. A few lines about size are normal, `paw` lines aren't.
- `asm32.py` stops unless every finished frame is unchanged and each clip keeps its length and distance.
- `cl32.py`: clothes that vanish or jump on a new frame. About 56 lines are normal: glasses and cones on the spins, when he faces away.
- To look at him: `app32.dress('run_loop', 3, ['scarf'])`, from this folder, after `fast`.

## Known limits

- Not in the new look yet: the puppy. The black coat is made from this one: `../black/make.py`.
- On the 3 quick frames where he rolls onto his back, parts of hats are left out.

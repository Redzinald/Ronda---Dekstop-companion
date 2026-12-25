# Balance: every change, and the art it needs

The user's decisions of 2026-12-24 on food, energy, mood, bond, bones, prices, tricks and presents, all in one place. How each works in detail: its file in `docs/features/`.

**The goal:** he needs you a few times a day, playing matters, nothing refills at once, and there is something to look forward to for about a month.

## Built

### Food (`feeding.md`)

| | before | now |
|---|---|---|
| a catch | 1% | 1% |
| a trick | 0 | 1% |
| a petting, a bone | 0.5% | 0 |
| hungry (0%) | energy and mood drop 1.5x as fast | the same, and no ball and no bone trips; tricks still work |
| mood from a meal | +30 | +30, or +15 more than 1 h after Feed unlocked |

- Hungry and Feed unlocked: he brings his empty bowl and follows your cursor with it until he's fed (`bowl-fetch.md`). A crash or tiredness goes first; it goes before following you with a low mood.
- Unchanged: empty in 6 h, also with the app closed; one meal every 6 h.

### Energy (`stats.md`, `rest.md`, `wandering.md`)

| | before | now |
|---|---|---|
| asleep or the app closed, 0 to 100 | 10 min | 30 min |
| you use the PC | -0.3 a minute | -0.2 a minute (tired after about 6.5 h) |
| hidden by a fullscreen app | 0 | +0.5 a minute |
| a catch | -5 | -3 (about 27 from full) |
| a trick | -50 | Give paw -1, Spin -2, Roll over -5, High five -1, Backflip -5, Kiss -5 |
| a crash ends at | 100 | 50, about 15 min |
| the Rest nap | 10 min | until 100, at least 5 min |
| walks around | your setting | from 50 down one level calmer |

### Mood (`stats.md`)

| | before | now |
|---|---|---|
| 100 to 0 | 8 h | 5.5 h |
| asleep with the app open | drops | stands still, and +10 after a full Rest nap |
| you're back after 6 h or more | nothing | +40 |
| the same thing again within 30 min | the same | petting and each trick half, a catch a fifth less |
| above 70 | nothing | 1.5x bond, and happy fidgets |

### Bond (`stats.md`)

| | before | now |
|---|---|---|
| most in a day | 7.5 | 3.5, about a month to 100 |
| what counts | every care, 0.5 | the day's first petting, meal, catch, bone and trick, 0.9 each |
| missed days | every day without care | only days you used the PC with him there |

### Bones (`bone-fetch.md`)

- Before: every 5 min, 30 s longer after each, starting over at each launch.
- Now his mood decides: every 40 min at mood 20, every 10 min at 100. The bond still halves it at 100, the first 3 of a day take half the wait, and a restart changes nothing.

### Shop and tricks (`shop.md`, `tricks.md`)

- Prices by piece, 2 to 18 bones, 221 for everything (was 133 by body part). A costume with two or more missing pieces: 20% off.
- Tricks: 3, 8 and 15 bones (were 2, 3 and 5); High five 5, Backflip 25 and Kiss 15 came later.
- Clothes have no effect on his meters.

### Snacks (`snacks.md`)

- Snacks cost bones: 3 for 1 bone, bought ahead in the Shop, 0 at first (were free and unlimited). None left: no treat after a trick.
- A snack: +10% food, the next meal doesn't move. Mood +5, half for each one before it within 30 min.
- A trick alone: mood +8 (was +20). With the treat that comes after it: +12 more, weakened like the trick.

### Presents (`presents.md`)

- Before: a piece of clothing every 5 to 9 days from bond 50.
- Now a piece at bond 10, 25, 50, 75 and 100, once each (15 bones if you own everything), and a parcel with 2 or 3 bones once a day at a random time.

### Stats page (`stats.md`)

- Pointing at a meter says what raises it and what happens when it's low.

## Waits for art or UI

| what | how it should work | art |
|---|---|---|
| **Greeting** | with the +40 mood, when you're back after 6 h or more | him greeting you |
| **Snacks in parcels** (`snacks.md`) | in the daily parcel, and 3 with the 15 bones of a bond present | none decided |
| **Shop and Clothes as one page** | maybe; the Shop then also sells toys | the page's design |
| **Bond presents of their own** | clothes only presents give; the user picks them. Costume pieces have to leave the Shop as a whole costume; in none are the cone, bow tie, hi-vis vest and box | new pieces, if they aren't existing ones |
| **New behaviour from the bond** | such as lying down near your cursor, or bringing you the ball. Which bond unlocks what isn't decided | lying down near you and bringing the ball |
| **Opening a parcel** | between the click and what flies out | the parcel opening |

- Until the presents' own clothes are picked, a bond present is any piece you don't own.
- Happy fidgets use clips he had: `happy_bow`, `happy_feet`, `happy_spin`. More can be added.

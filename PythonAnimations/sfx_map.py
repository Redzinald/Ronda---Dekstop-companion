"""Which sound plays when. Shared by the export (sounds.json), the player page and the preview video."""

# clip -> [(frame, sound, chance)]: played when that frame comes up (frames count from 0)
CLIP_EVENTS = {
    'ear_flick':  [(0, 'ear_flick', 1.0)],
    'sniff':      [(1, 'sniff', 1.0)],                 # two double-sniffs, on the two head dips
    'yawn':       [(1, 'yawn', 1.0)],                  # the mouth opens on frame 2
    'head_tilt':  [(1, 'hm', 0.5)],                    # half the time, so it stays a surprise
    'walk_loop':  [(0, 'step', 1.0), (8, 'step', 1.0)],   # a diagonal pair lands on frames 1 and 9 (16 fps)
    'stop_walk':  [(4, 'step', 1.0)],
    'pick_up':    [(0, 'yip', 1.0)],
    'regrab':     [(0, 'yip', 1.0)],
    'fall_start': [(0, 'whoosh', 1.0)],
    'land':       [(0, 'land', 1.0), (5, 'ear_flap', 1.0)],   # paws/thump/huff timed to frames 1-3, head shake on 6
}

# states without their own clip yet: what plays on entering (and while in) them
STATE_EVENTS = {
    'bark':        {'onEnter': 'bark'},
    'happy':       {'onEnter': 'happy_bark', 'then': 'pant'},
    'eating':      {'onEnter': 'bowl', 'repeat': 'crunch', 'everySec': [0.35, 0.6]},
    'ball_bow':    {'onEnter': 'growl', 'chance': 0.6},
    'ball_carry':  {'onEnter': 'squeak'},
    'ball_thrown': {'onLand': 'bounce'},
    'bored':       {'onEnter': 'sigh'},
    'tired':       {'onEnter': 'yawn'},
    'sleep':       {'loop': 'snore', 'defaultOn': False},
    'look_camera': {'onEnter': 'boof'},
    'dragged':     {'afterSec': 6, 'sound': 'whine', 'oncePerHold': True},
}

# minimum seconds between two plays of the same sound (grabbing him 5 times must not yip 5 times)
COOLDOWN = {'yip': 2.5, 'bark': 1.5, 'happy_bark': 1.5, 'boof': 3, 'whine': 10, 'hm': 6, 'sniff': 3, 'yawn': 8,
            'sigh': 8, 'growl': 4, 'squeak': 0.4, 'whoosh': 0.5, 'land': 0.5}

RULES = {
    'pitchJitter': 0.05,
    'variants': 'pick a random version, never the same one twice in a row',
    'defaultVolume': 0.5,
    'loopsSilent': 'idle, held, falling and walking loops make no sound of their own except paw steps',
    'muteWhen': ['a fullscreen app or game is in front (except the gaming-limit bark)', 'a call is running',
                 'quiet hours (user setting)'],
    'snore': 'off by default',
}

# label and where it is used, for the player's sound list and the README
LABELS = {
    'bark': ('Bark', 'reminder, gaming limit'), 'happy_bark': ('Happy bark', 'task done, petted'),
    'yip': ('Yip', 'picked up, caught mid-air'), 'boof': ('Boof', 'chat opens'), 'whine': ('Whine', 'held over 6 s'),
    'hm': ('Hm?', 'head tilt'), 'yawn': ('Yawn', 'yawn fidget, tired'), 'sigh': ('Sigh', 'bored'),
    'sniff': ('Sniff', 'sniff fidget'), 'pant': ('Panting', 'happy'), 'growl': ('Play growl', 'ball bow'),
    'snore': ('Snore', 'sleep (off by default)'),
    'step': ('Paw steps', 'walking'), 'land': ('Landing', 'lands after a drop'), 'whoosh': ('Whoosh', 'let go'),
    'ear_flap': ('Head shake', 'after landing'), 'ear_flick': ('Ear flick', 'ear flick fidget'),
    'bowl': ('Bowl', 'fed'), 'crunch': ('Crunch', 'eating'), 'squeak': ('Squeaky ball', 'fetch'),
    'bounce': ('Ball bounce', 'ball thrown'),
}
VOICE = ['bark', 'happy_bark', 'yip', 'boof', 'whine', 'hm', 'yawn', 'sigh', 'sniff', 'pant', 'growl', 'snore']
EFFECTS = ['step', 'land', 'whoosh', 'ear_flap', 'ear_flick', 'bowl', 'crunch', 'squeak', 'bounce']


def as_json(files):
    return {
        'format': 'WAV, 44.1 kHz, 16-bit, mono, already levelled against each other',
        'files': files,
        'clipEvents': {c: [dict(frame=f, sound=s, **({} if p == 1.0 else {'chance': p})) for f, s, p in ev]
                       for c, ev in CLIP_EVENTS.items()},
        'stateEvents': STATE_EVENTS,
        'cooldownSec': COOLDOWN,
        'rules': RULES,
        'labels': {k: {'label': v[0], 'usedFor': v[1]} for k, v in LABELS.items()},
    }

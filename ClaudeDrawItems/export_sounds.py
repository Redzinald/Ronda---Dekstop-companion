"""Put the sounds of sfx4.py in the app and set which sound plays on which frame.

    python ClaudeDrawItems/export_sounds.py

Run it last after any other export script: those write their clips' first cues, this one has the picked ones.
It writes the WAVs to src/App/Assets/Sounds/ and changes only these sounds and clips in sounds.json.

Cue fields besides frame, sound and chance:
    loudness         times the user's volume (1 if left out)
    everySec         this cue at most once in so many seconds; the same sound on other clips doesn't count
    quietEverySec    also plays once he has gone quiet (the first round is over), at most once in so many seconds"""
import os, json
import numpy as np
from scipy.io import wavfile
import sfx4

SOUNDS = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'src', 'App', 'Assets', 'Sounds')


def cue(frame, sound, **more):
    return dict(frame=frame, sound=sound, **more)


def steps(*frames, **more):
    return [cue(f, 'step', **more) for f in frames]


PETTING = [cue(20, 'grumble')]
CUES = {
    # idle: no "hm" and no ear flick any more (an empty list takes the clip out)
    'ear_flick': [], 'head_tilt': [], 'look_turn': [],
    'sniff': [cue(1, 'sniff', everySec=60)],
    'yawn': [cue(1, 'yawn', everySec=300)],
    # meals
    'bowl_lands': [cue(3, 'clunk')], 'bowl_put_down': [cue(23, 'clunk')], 'bowl_fill': [cue(8, 'pour')],
    'eat_loop': [cue(2, 'chew')], 'lick_bowl': [cue(0, 'lick'), cue(2, 'lick'), cue(4, 'lick')], 'push_loop': [cue(0, 'scrape')],
    'snack_sit': [cue(2, 'sniff')],
    'snack_crunch': [cue(10, 'biscuit'), cue(20, 'chew'), cue(32, 'chew', loudness=0.6), cue(48, 'gulp')],
    # petting: the loop's cue plays once, the grumble's cooldown is longer than three loops
    'pet_start': [], 'pat_start': [], 'pet_cursor_start': [], 'belly_start': [cue(10, 'land')],
    'pet_loop': PETTING, 'pat_loop': PETTING, 'belly_loop': PETTING, 'pet_cursor_loop': PETTING,
    # the ball squeaks when he catches it, not when you take it
    'ball_give': [], 'ball_give_up': [],
    # tricks
    'trick_paw': [cue(11, 'pat')], 'happy_spin': steps(3, 7, 11, 15, 19, 23, loudness=1.5),
    # the bone
    'bone_idea': [cue(4, 'sniff')],
    'bone_chew_loop': [cue(1, 'crunch', quietEverySec=20)] + [cue(f, 'crunch') for f in (5, 13, 17, 29)],
    'bone_taken': [cue(0, 'tooth')], 'bone_taken_lying': [cue(0, 'tooth')],
}
COOLDOWN = {'grumble': 10, 'scrape': 60}
LABELS = {
    'grumble': ('Grumble', 'petting'), 'sad_whine': ('Sad whine', 'low mood, comes to you'), 'chew': ('Chew', 'eating'),
    'biscuit': ('Biscuit snap', 'snack'), 'gulp': ('Gulp', 'snack'), 'lick': ('Lick', 'licks the bowl'),
    'clunk': ('Bowl clunk', 'the bowl is put down'), 'pour': ('Pouring', 'food into his bowl'),
    'scrape': ('Bowl scrape', 'starts pushing the bowl'), 'tooth': ('Bone click', 'you take the bone'),
    'paper': ('Paper', 'a present is opened'), 'pat': ('Paw pat', 'gives his paw'),
    'collect_fly': ('Collect: flight', 'a bone or clothes fly to the middle'), 'collect_bone': ('Collect: bone', '"Bone collected!" lands'),
    'collect_clothes': ('Collect: clothes', '"Clothing collected!" lands'),
}


def main():
    path = os.path.join(SOUNDS, 'sounds.json')
    doc = json.load(open(path, encoding='utf-8'))
    for name, versions in sfx4.SET.items():
        doc['files'][name] = [f'{name}_{i}.wav' for i in range(1, len(versions) + 1)]
        for file, (make, args) in zip(doc['files'][name], versions):
            wavfile.write(os.path.join(SOUNDS, file), sfx4.SR, (np.clip(make(*args), -1, 1) * 32767).astype(np.int16))
    for clip, cues in CUES.items():
        if cues:
            doc['clipEvents'][clip] = cues
        else:
            doc['clipEvents'].pop(clip, None)
    doc['cooldownSec'].update(COOLDOWN)
    doc['labels'].update({k: {'label': a, 'usedFor': b} for k, (a, b) in LABELS.items()})
    open(path, 'w', encoding='utf-8', newline='\n').write(json.dumps(doc, indent=2) + '\n')


if __name__ == '__main__':
    main()

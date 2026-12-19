using Core.Animation;
using Core.Sound;

namespace App.Services;

public class FrameSounds(ClipPlayer player, SoundChooser chooser, SoundPlayer sounds)
{
    public void Start()
    {
        player.FrameStarted += (clip, frame) => sounds.Play(chooser.ForFrame(clip, frame));
    }
}

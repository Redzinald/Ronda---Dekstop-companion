using Core.Animation;
using Core.Interfaces;
using Core.Sound;

namespace App.Services;

public class FrameSounds(ClipPlayer player, SoundChooser chooser, SoundLoader loader, ISoundOutput output)
{
    public void Start()
    {
        player.FrameStarted += (clip, frame) =>
        {
            SoundToPlay? sound = chooser.ForFrame(clip, frame);
            if (sound is not null)
            {
                output.Play(loader.BytesOf(sound.File), sound.Volume, sound.Pitch);
            }
        };
    }
}

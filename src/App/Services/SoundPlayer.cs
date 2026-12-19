using Core.Interfaces;
using Core.Sound;

namespace App.Services;

public class SoundPlayer(SoundLoader loader, ISoundOutput output)
{
    public void Play(SoundToPlay? sound)
    {
        if (sound is not null)
        {
            output.Play(loader.BytesOf(sound.File), sound.Volume, sound.Pitch);
        }
    }
}

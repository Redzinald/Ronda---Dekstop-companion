using Core.Animation;
using Core.Settings;

namespace Core.Sound;

public class SoundChooser(SoundCatalog sounds, RondaSettings settings, CurrentUserSettings user, TimeProvider time, Random random)
{
    private readonly Dictionary<string, int> _lastVersion = [];
    private readonly Dictionary<string, long> _lastPlayedAt = [];
    private long _heldSince;
    private bool _whinedThisHold;

    public SoundToPlay? ForFrame(string clip, int frame)
    {
        string? sound = SoundFor(clip, frame);
        if (sound is null || user.Value.IsMuted || IsCoolingDown(sound))
        {
            return null;
        }

        if (sound == SoundNames.Whine)
        {
            _whinedThisHold = true;
        }

        _lastPlayedAt[sound] = time.GetTimestamp();
        return new SoundToPlay(PickVersion(sound), settings.SoundVolume, PickPitch());
    }

    private string? SoundFor(string clip, int frame)
    {
        if ((clip is ClipNames.PickUp or ClipNames.Regrab) && frame == 0)
        {
            _heldSince = time.GetTimestamp();
            _whinedThisHold = false;
        }

        if ((clip is ClipNames.DraggedLoop or ClipNames.DraggedBlink) && !_whinedThisHold && time.GetElapsedTime(_heldSince) >= settings.WhineAfterHeld)
        {
            return SoundNames.Whine;
        }

        SoundCue? cue = sounds.CueAt(clip, frame);
        return cue is not null && random.NextDouble() < cue.Chance ? cue.Sound : null;
    }

    private bool IsCoolingDown(string sound)
    {
        return settings.SoundCooldowns.TryGetValue(sound, out TimeSpan cooldown)
            && _lastPlayedAt.TryGetValue(sound, out long playedAt)
            && time.GetElapsedTime(playedAt) < cooldown;
    }

    private string PickVersion(string sound)
    {
        IReadOnlyList<string> files = sounds.FilesOf(sound);
        bool skipLast = _lastVersion.TryGetValue(sound, out int last) && files.Count > 1;
        int version = random.Next(skipLast ? files.Count - 1 : files.Count);
        if (skipLast && version >= last)
        {
            version++;
        }

        _lastVersion[sound] = version;
        return files[version];
    }

    private double PickPitch()
    {
        return 1 + (((random.NextDouble() * 2) - 1) * settings.SoundPitchJitter);
    }
}

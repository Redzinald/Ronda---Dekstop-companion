using Core.Animation;
using Core.Interfaces;
using Core.Settings;

namespace Core.Sound;

public class SoundChooser(SoundCatalog sounds, RondaSettings settings, CurrentUserSettings user, QuietTimes quiet, IIdleMonitor idle, TimeProvider time, Random random)
{
    private static readonly string[] WaitingForYouPrefixes = [ClipNames.BoneClipPrefix, ClipNames.BowlClipPrefix, ClipNames.CarryClipPrefix, ClipNames.OfferClipPrefix];

    private readonly Dictionary<string, int> _lastVersion = [];
    private readonly Dictionary<string, long> _lastPlayedAt = [];
    private long _heldSince;
    private bool _whinedThisHold;

    public bool CanPlay => !user.Value.IsMuted && user.Value.Volume > 0;

    private double Volume => Math.Clamp(user.Value.Volume, 0, 100) / 100.0;

    public SoundToPlay? ForFrame(string clip, int frame)
    {
        string? sound = SoundFor(clip, frame);
        if (sound is null || !CanPlay || IsCoolingDown(sound) || IsPlayingAlone(clip) || quiet.IsQuiet)
        {
            return null;
        }

        if (sound == SoundNames.Whine)
        {
            _whinedThisHold = true;
        }

        _lastPlayedAt[sound] = time.GetTimestamp();
        return new SoundToPlay(PickVersion(sound), Volume * settings.SoundLoudness.GetValueOrDefault(sound, 1), PickPitch());
    }

    public SoundToPlay? TestBark()
    {
        return CanPlay ? new SoundToPlay(PickVersion(SoundNames.Bark), Volume, PickPitch()) : null;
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

    private bool IsPlayingAlone(string clip)
    {
        return WaitingForYouPrefixes.Any(prefix => clip.StartsWith(prefix, StringComparison.Ordinal)) && idle.IdleFor >= settings.BoredAfter;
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

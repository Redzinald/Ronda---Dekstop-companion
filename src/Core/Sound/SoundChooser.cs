using Core.Animation;
using Core.Duck;
using Core.Interfaces;
using Core.NoGravity;
using Core.Rulebook;
using Core.Settings;

namespace Core.Sound;

public class SoundChooser(SoundCatalog sounds, RondaSettings settings, CurrentUserSettings user, QuietTimes quiet, IIdleMonitor idle, TimeProvider time, Random random)
{
    private const int SadWhineFrame = 3;
    private const int PaperFrame = 1;

    private static readonly string[] WaitingForYouPrefixes = [ClipNames.BoneClipPrefix, ClipNames.RopeClipPrefix, ClipNames.BowlClipPrefix, ClipNames.CarryClipPrefix, ClipNames.OfferClipPrefix];

    private readonly Dictionary<string, int> _lastVersion = [];
    private readonly Dictionary<string, long> _lastPlayedAt = [];
    private readonly Dictionary<(string Clip, int Frame), long> _cueLastPlayedAt = [];
    private long _heldSince;
    private bool _whinedThisHold;

    public bool CanPlay => !user.Value.IsMuted && user.Value.Volume > 0;

    private double Volume => Math.Clamp(user.Value.Volume, 0, 100) / 100.0;

    public SoundToPlay? ForFrame(string clip, int frame, SoundMoment now)
    {
        SoundCue? cue = CueFor(clip, frame, now);
        if (cue is null || !CanPlay || IsCoolingDown(cue.Sound) || !IsDue(clip, cue, now) || IsPlayingAlone(clip) || quiet.IsQuiet)
        {
            return null;
        }

        if (cue.Sound == SoundNames.Whine)
        {
            _whinedThisHold = true;
        }

        _cueLastPlayedAt[(clip, cue.Frame)] = time.GetTimestamp();
        return Play(cue.Sound, clip == ClipNames.EatLoop ? cue.Loudness * now.BiteLoudness : cue.Loudness);
    }

    public SoundToPlay? ForBounce(double landingSpeed)
    {
        return landingSpeed >= settings.BallHeardFromSpeed && CanPlay && !IsCoolingDown(SoundNames.Bounce) && !quiet.IsQuiet
            ? Play(SoundNames.Bounce, Math.Min(landingSpeed / settings.BallLoudestAtSpeed, 1))
            : null;
    }

    public SoundToPlay? ForCollect(string sound, bool isShowHidden, double loudness = 1)
    {
        return !isShowHidden && CanPlay && !IsCoolingDown(sound) && !quiet.IsQuiet ? Play(sound, loudness) : null;
    }

    public SoundToPlay? ForDuck(DuckSqueak squeak)
    {
        if (!CanPlay || quiet.IsQuiet)
        {
            return null;
        }

        SoundToPlay sound = Play(squeak.Sound, squeak.Loudness);
        return squeak.Pitch is { } pitch ? sound with { Pitch = pitch } : sound;
    }

    public SoundToPlay? ForNoGravity(FloatSound floating)
    {
        if (!CanPlay || quiet.IsQuiet || (floating.Sound == SoundNames.Yip && IsCoolingDown(floating.Sound)))
        {
            return null;
        }

        SoundToPlay sound = Play(floating.Sound, floating.Loudness);
        return sound with { Pitch = sound.Pitch * floating.Pitch };
    }

    public SoundToPlay? ForBook(BookSound book)
    {
        if (!CanPlay || quiet.IsQuiet)
        {
            return null;
        }

        return book.Version is { } version
            ? new SoundToPlay(sounds.FilesOf(book.Sound)[version], VolumeOf(book.Sound, book.Loudness), Pitch: 1)
            : Play(book.Sound, book.Loudness);
    }

    public SoundToPlay? TestBark()
    {
        return CanPlay ? new SoundToPlay(PickVersion(SoundNames.Bark), Volume, PickPitch()) : null;
    }

    private static bool IsQuiet(string clip, SoundMoment now)
    {
        return clip is ClipNames.WalkLoop or ClipNames.StopWalk ? !now.StepsAreHeard : now.WaitsQuietly && IsWaitingForYou(clip);
    }

    private static bool IsWaitingForYou(string clip)
    {
        return WaitingForYouPrefixes.Any(prefix => clip.StartsWith(prefix, StringComparison.Ordinal));
    }

    private SoundToPlay Play(string sound, double loudness)
    {
        _lastPlayedAt[sound] = time.GetTimestamp();
        double pitch = sound == SoundNames.CollectFly ? 1 : PickPitch();
        return new SoundToPlay(PickVersion(sound), VolumeOf(sound, loudness), pitch);
    }

    private double VolumeOf(string sound, double loudness)
    {
        return Volume * settings.SoundLoudness.GetValueOrDefault(sound, 1) * loudness;
    }

    private SoundCue? CueFor(string clip, int frame, SoundMoment now)
    {
        if ((clip is ClipNames.PickUp or ClipNames.Regrab) && frame == 0)
        {
            _heldSince = time.GetTimestamp();
            _whinedThisHold = false;
        }

        if ((clip is ClipNames.DraggedLoop or ClipNames.DraggedBlink) && !_whinedThisHold && time.GetElapsedTime(_heldSince) >= settings.WhineAfterHeld)
        {
            return new SoundCue(frame, SoundNames.Whine);
        }

        if (clip == ClipNames.LookTurn && frame == SadWhineFrame && now.HasReachedYou)
        {
            return new SoundCue(frame, SoundNames.SadWhine, EverySec: settings.SadWhineEvery.TotalSeconds);
        }

        if (clip == ClipNames.BallGive && frame == PaperFrame && now.GivesPresent)
        {
            return new SoundCue(frame, SoundNames.Paper);
        }

        if (clip == ClipNames.BallDrop && now.PlaysWithTheRope)
        {
            return null;
        }

        SoundCue? cue = sounds.CueAt(clip, frame);
        return cue is not null && random.NextDouble() < cue.Chance ? cue : null;
    }

    private bool IsPlayingAlone(string clip)
    {
        return IsWaitingForYou(clip) && idle.IdleFor >= settings.BoredAfter;
    }

    private bool IsDue(string clip, SoundCue cue, SoundMoment now)
    {
        bool isQuiet = IsQuiet(clip, now);
        if (isQuiet && cue.QuietEverySec is null)
        {
            return false;
        }

        double every = Math.Max(cue.EverySec ?? 0, isQuiet ? cue.QuietEverySec ?? 0 : 0);
        return !_cueLastPlayedAt.TryGetValue((clip, cue.Frame), out long playedAt) || time.GetElapsedTime(playedAt).TotalSeconds >= every;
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

using Core.Animation;
using Core.Ground;
using Core.Hiding;
using Core.Interfaces;
using Core.Menu;
using Core.Pet;

namespace Core.Tricks;

public class TrickSign
{
    private static readonly string[] IdleWhileItRises = [ClipNames.IdleLoop, ClipNames.IdleLoop];

    private readonly Performing _performing;
    private readonly ClipPlayer _player;
    private readonly ClipCatalog _clips;
    private readonly SignShow _show;
    private readonly DayNightClock _clock;
    private readonly ISystemAnimations _animations;
    private SignMoment? _now;

    public TrickSign(Performing performing, ClipPlayer player, ClipCatalog clips, SignShow show, DayNightClock clock, ISystemAnimations animations, FullscreenHiding hiding)
    {
        _performing = performing;
        _player = player;
        _clips = clips;
        _show = show;
        _clock = clock;
        _animations = animations;

        player.Ticked += Advance;
        performing.Changed += () =>
        {
            if (performing.Lesson is null)
            {
                Vanish();
            }
        };
        hiding.Changed += () =>
        {
            if (hiding.IsHidden && performing.Lesson is not null)
            {
                performing.StopAtOnce();
            }
        };
    }

    public event Action? Changed;

    public event Action<SignSound>? Sounded;

    public ScreenStrip? Strip { get; private set; }

    public SignLook? Look => _now is null ? null : _show.LookAt(_now);

    public int Hop => _now is null ? 0 : _show.HopAt(_now);

    public void Step(Coordinates dog, SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        if (_now is null && _performing is { Doing: { } trick, Lesson: { } lesson } && IsNearTheEndOf(_performing.LastClipOf(trick)))
        {
            Begin(lesson, dog, workArea, window);
        }
    }

    private bool IsNearTheEndOf(string clip)
    {
        int lead = (int)Math.Round(_show.Lead / _clips.FrameDurationOf(clip));
        return _player.CurrentClip == clip && _player.CurrentFrame >= _clips.FramesOf(clip) - lead;
    }

    private void Begin(Lesson lesson, Coordinates dog, SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        int height = window.ToScreen(_show.HeightOf(lesson.IsLearned));
        int floor = dog.Y + window.ToScreen(SpriteFacts.StandingBottomRow);
        double middle = (window.CenterOf(dog).X - workArea.X) / window.Scale;
        int left = _show.LeftFor(middle, workArea.Width / window.Scale, lesson.IsLearned);
        Strip = new ScreenStrip(workArea.X, floor - height, workArea.Width, height, window.Scale);
        _now = new SignMoment(lesson.Trick, lesson.IsLearned, _clock.Now(), left, !_animations.AreOn, Frame: 0);
        _player.ReplaceNext(IdleWhileItRises, ClipNames.IdleLoop);
        Tell(_now);
    }

    private void Advance()
    {
        if (_now is null)
        {
            return;
        }

        _now = _now with { Frame = _now.Frame + 1 };
        if (_now.Frame >= _show.EndFrame)
        {
            Vanish();
            return;
        }

        if (_now.Frame == _show.ReactFrame(_now.IsLearned))
        {
            _player.Play(TrickClips.UnderTheSign(_now.IsLearned), ClipNames.IdleLoop);
            _player.PlayNext([TrickClips.AsTheSignDrops(_now.IsLearned)]);
        }

        Tell(_now);
    }

    private void Tell(SignMoment now)
    {
        foreach (SignSound sound in _show.SoundsAt(now.Frame, now.IsLearned))
        {
            Sounded?.Invoke(sound);
        }

        Changed?.Invoke();
    }

    private void Vanish()
    {
        if (_now is not null)
        {
            _now = null;
            Strip = null;
            Changed?.Invoke();
        }
    }
}

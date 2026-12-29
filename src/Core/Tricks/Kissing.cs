using Core.Animation;
using Core.Ground;
using Core.Hiding;
using Core.Interfaces;
using Core.Pet;
using Core.Settings;

namespace Core.Tricks;

public class Kissing(Performing performing, ClipPlayer player, ClipCatalog clips, Turning turning, FullscreenHiding hiding, IEscapeKey escape, RondaSettings settings)
{
    private readonly KissRunPlanner _runs = new(clips, settings);
    private readonly Stride _stride = new(clips);
    private bool _isExpected;
    private bool _hasSetOff;
    private KissRun? _run;

    public bool IsAtTheScreen => player.CurrentClip == ClipNames.KissShow;

    public Coordinates Step(Coordinates dog, SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        if (performing.Current != Trick.Kiss)
        {
            _isExpected = false;
            _hasSetOff = false;
            _run = null;
            return dog;
        }

        // Asked on the first step too, to forget an Esc pressed before this kiss.
        bool escaped = escape.WasPressed() && _isExpected;
        _isExpected = true;
        if (escaped || hiding.IsHidden)
        {
            performing.StopAtOnce();
            return dog;
        }

        if (!_hasSetOff && performing.Doing is not null)
        {
            SetOff(dog, workArea, window);
        }

        return _run is null ? dog : Run(_run, dog, window);
    }

    private void SetOff(Coordinates dog, SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        _hasSetOff = true;
        _run = _runs.PlanToTheMiddle(dog, workArea, window);
        if (_run is not null)
        {
            _stride.Begin(dog.X, _run.Facing);
        }

        string[] kiss = performing.IsFailing ? [ClipNames.FailKiss] : [ClipNames.KissShow, ClipNames.KissWag];
        player.ReplaceNext([.. player.LookBackFirst, .. _run?.Clips ?? [], ClipNames.KissTurn, .. kiss], ClipNames.IdleLoop);
    }

    private Coordinates Run(KissRun run, Coordinates dog, DogWindowDimensions window)
    {
        string clip = player.CurrentClip;
        if (clip == ClipNames.StartRun)
        {
            turning.Face(run.Facing);
        }

        _stride.Step(clip, player.CurrentFrame, clip == ClipNames.StopRun ? 1 : run.Stretch);
        return dog with { X = _stride.XAfter(_stride.Moved, window) };
    }
}

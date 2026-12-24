using Core.Animation;
using Core.Ground;
using Core.Menu;
using Core.Pet;
using Core.Settings;
using Core.Stats;
using Core.Wander;

namespace Core.Play;

public class ThrowWait(PetStateMachine pet, ClipPlayer player, ClipCatalog clips, Turning turning, Ball ball, Wandering wandering, PetMenu menu, Meters meters, TimeProvider time, RondaSettings settings)
{
    private int _waitedForGrab;
    private long _startedAt;
    private bool _gaveUp;

    private bool IsStillHeld => ball.IsHeld && ball.Grabs == _waitedForGrab;

    public void Step(Coordinates position, SpaceWithoutTaskbar workArea, IReadOnlyList<SpaceWithoutTaskbar> workAreas, DogWindowDimensions window)
    {
        if (pet.State == PetState.WaitingForThrow)
        {
            Wait(position, workArea, workAreas, window);
        }
        else if (CanStart())
        {
            Start(position, window);
        }
    }

    private bool CanStart()
    {
        return pet.State == PetState.Idle
            && !menu.IsOpen
            && !meters.IsTired
            && player.CurrentClip is ClipNames.IdleLoop or ClipNames.IdleBlink
            && ball.Grabs != _waitedForGrab
            && ball.HeldFor > settings.ClickMaxDuration;
    }

    private void Start(Coordinates position, DogWindowDimensions window)
    {
        _waitedForGrab = ball.Grabs;
        _startedAt = time.GetTimestamp();
        _gaveUp = false;
        turning.Face(ball.Center.X < window.CenterOf(position).X ? Facing.Left : Facing.Right);
        player.Play(ClipNames.WaitFeetStart, ClipNames.WaitBowLoop);
        player.PlayNext([.. Enumerable.Repeat(ClipNames.WaitFeetLoop, settings.BallWaitFeetLoops), ClipNames.WaitBowStart]);
        pet.Handle(PetEvent.ThrowWaitStarted);
    }

    private void Wait(Coordinates position, SpaceWithoutTaskbar workArea, IReadOnlyList<SpaceWithoutTaskbar> workAreas, DogWindowDimensions window)
    {
        string clip = player.CurrentClip;
        if (clip is ClipNames.WaitFeetEnd or ClipNames.WaitBowEnd)
        {
            if (player.CurrentFrame == clips.FramesOf(clip) - 1)
            {
                Finish(position, workArea, workAreas, window);
            }

            return;
        }

        string end = clip is ClipNames.WaitBowStart or ClipNames.WaitBowLoop ? ClipNames.WaitBowEnd : ClipNames.WaitFeetEnd;
        if (!IsStillHeld)
        {
            player.Play(end, ClipNames.IdleLoop);
            return;
        }

        KeepFacingTheBall(position, window);
        if (!_gaveUp && time.GetElapsedTime(_startedAt) >= settings.BallWaitGiveUpAfter)
        {
            _gaveUp = true;
            player.ReplaceNext([end], ClipNames.IdleLoop);
        }
    }

    private void KeepFacingTheBall(Coordinates position, DogWindowDimensions window)
    {
        int past = ball.Center.X - window.CenterOf(position).X;
        if (Math.Abs(past) > window.ToScreen(settings.BallWaitTurnPast))
        {
            turning.Face(past < 0 ? Facing.Left : Facing.Right);
        }
    }

    private void Finish(Coordinates position, SpaceWithoutTaskbar workArea, IReadOnlyList<SpaceWithoutTaskbar> workAreas, DogWindowDimensions window)
    {
        pet.Handle(PetEvent.ThrowWaitDone);
        if (_gaveUp && IsStillHeld)
        {
            wandering.WalkAwayFrom(ball.Center.X, position, workArea, workAreas, window);
        }
    }
}

using Core.Animation;
using Core.BoneFetch;
using Core.Duck;
using Core.Ground;
using Core.Pet;
using Core.Rope;
using Core.Settings;

namespace Core.DragAndDrop;

public class GrabAndDrop(PetStateMachine pet, Drag drag, Fall fall, ClipPlayer player, ClipCatalog clips, BoneSpot boneSpot, RopeSpot ropeSpot, DuckSpot duckSpot, TimeProvider time, RondaSettings settings)
{
    private Coordinates? _pressedAt;
    private long _pressedTime;
    private bool _pressedOnBone;

    public event Action? Clicked
    {
        add => Clicks.Single += value;
        remove => Clicks.Single -= value;
    }

    public event Action? BoneClicked;

    public event Action? RopePressed;

    public event Action? RopeReleased;

    public event Action<Coordinates>? DuckPressed;

    public event Action? DuckReleased;

    public Clicks Clicks { get; } = new(time, settings);

    public bool IsPressed => _pressedAt is not null;

    public bool IsHeld => pet.State == PetState.Dragged;

    public bool IsFalling => pet.State == PetState.Falling;

    public void Press(Coordinates cursor, Coordinates windowPosition, DogWindowDimensions window)
    {
        if (pet.IgnoresTouch)
        {
            return;
        }

        if (ropeSpot.IsOnRope(cursor, windowPosition, window))
        {
            RopePressed?.Invoke();
            return;
        }

        if (duckSpot.IsOnDuck(cursor, windowPosition, window))
        {
            DuckPressed?.Invoke(cursor);
            return;
        }

        _pressedAt = cursor;
        _pressedTime = time.GetTimestamp();
        Clicks.Press();
        _pressedOnBone = boneSpot.IsOnBone(cursor, windowPosition, window);
        if (IsFalling)
        {
            Lift(cursor, windowPosition, window);
        }
    }

    public Coordinates Hold(Coordinates cursor, Coordinates windowPosition, SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        if (!IsHeld)
        {
            if (pet.IgnoresTouch || !IsPulled(cursor, window))
            {
                return windowPosition;
            }

            Lift(cursor, windowPosition, window);
        }

        return drag.Follow(cursor, workArea, window, CurrentAnchor(), CurrentBottomRow());
    }

    public void Release(Coordinates windowPosition)
    {
        bool isClick = IsPressed && !IsHeld && !pet.IgnoresTouch && time.GetElapsedTime(_pressedTime) <= settings.ClickMaxDuration;
        _pressedAt = null;
        RopeReleased?.Invoke();
        DuckReleased?.Invoke();
        if (IsHeld)
        {
            Drop(windowPosition);
        }

        if (isClick && _pressedOnBone)
        {
            BoneClicked?.Invoke();
        }

        Clicks.Release(isClick && !_pressedOnBone);
    }

    public void Drop(Coordinates windowPosition)
    {
        pet.Handle(PetEvent.Dropped);
        if (!IsFalling)
        {
            return;
        }

        fall.Start(windowPosition);
        player.Play(ClipNames.FallStart, ClipNames.FallLoop);
    }

    public Coordinates FallStep(SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        Coordinates position = fall.Update(workArea, window, CurrentBottomRow());
        if (fall.IsFalling)
        {
            return position;
        }

        player.Play(ClipNames.Land, ClipNames.IdleLoop);
        pet.Handle(PetEvent.Landed);
        return position with { Y = GroundPlacement.TopTouchingGround(workArea, window) };
    }

    private bool IsPulled(Coordinates cursor, DogWindowDimensions window)
    {
        if (_pressedAt is null)
        {
            return false;
        }

        (int x, int y) = cursor - _pressedAt;
        return Math.Max(Math.Abs(x), Math.Abs(y)) >= window.ToScreen(settings.DragStartDistance);
    }

    private void Lift(Coordinates cursor, Coordinates windowPosition, DogWindowDimensions window)
    {
        Clicks.Forget();
        player.Play(IsFalling ? ClipNames.Regrab : ClipNames.PickUp, ClipNames.DraggedLoop);
        fall.Stop();
        drag.Grab(cursor, windowPosition, CurrentAnchor(), window);
        pet.Handle(PetEvent.DragStarted);
    }

    private SpritePoint CurrentAnchor()
    {
        return clips.AnchorOf(player.CurrentClip, player.CurrentFrame) ?? clips.AnchorOf(ClipNames.DraggedLoop, 0)!;
    }

    private int CurrentBottomRow()
    {
        return (clips.LowestRowOf(player.CurrentClip, player.CurrentFrame) + 1) ?? SpriteFacts.StandingBottomRow;
    }
}

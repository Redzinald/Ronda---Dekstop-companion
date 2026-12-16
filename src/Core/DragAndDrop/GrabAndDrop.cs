using Core.Animation;
using Core.Ground;
using Core.Pet;

namespace Core.DragAndDrop;

public class GrabAndDrop(PetStateMachine pet, Drag drag, Fall fall, ClipPlayer player, ClipCatalog clips)
{
    public bool IsHeld => pet.State == PetState.Dragged;

    public bool IsFalling => pet.State == PetState.Falling;

    public void Press(Coordinates cursor, Coordinates windowPosition, DogWindowDimensions window)
    {
        player.Play(IsFalling ? ClipNames.Regrab : ClipNames.PickUp, ClipNames.DraggedLoop);
        fall.Stop();
        drag.Grab(cursor, windowPosition, CurrentAnchor(), window);
        pet.Handle(PetEvent.DragStarted);
    }

    public Coordinates Hold(Coordinates cursor, SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        return drag.Follow(cursor, workArea, window, CurrentAnchor(), CurrentBottomRow());
    }

    public void Drop(Coordinates windowPosition)
    {
        fall.Start(windowPosition);
        player.Play(ClipNames.FallStart, ClipNames.FallLoop);
        pet.Handle(PetEvent.Dropped);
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

    private SpritePoint CurrentAnchor()
    {
        return clips.AnchorOf(player.CurrentClip, player.CurrentFrame) ?? clips.AnchorOf(ClipNames.DraggedLoop, 0)!;
    }

    private int CurrentBottomRow()
    {
        return (clips.LowestRowOf(player.CurrentClip, player.CurrentFrame) + 1) ?? SpriteFacts.StandingBottomRow;
    }
}

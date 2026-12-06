using Core.Animation;
using Core.Ground;

namespace Core.Pet;

public class GrabAndDrop(Drag drag, Fall fall, ClipPlayer player, ClipCatalog clips)
{
    public bool IsHeld => drag.IsActive;

    public bool IsFalling => fall.IsFalling;

    public void Press(Coordinates cursor, Coordinates windowPosition, DogWindowDimensions window)
    {
        player.Play(fall.IsFalling ? ClipNames.Regrab : ClipNames.PickUp, ClipNames.DraggedLoop);
        fall.Stop();
        drag.Grab(cursor, windowPosition, CurrentAnchor(), window);
    }

    public Coordinates Hold(Coordinates cursor, SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        return drag.Follow(cursor, workArea, window, CurrentAnchor(), CurrentBottomRow());
    }

    public void Release(Coordinates windowPosition)
    {
        drag.Release();
        Drop(windowPosition);
    }

    public void Drop(Coordinates windowPosition)
    {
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
        return position with { Y = GroundPlacement.TopTouchingGround(workArea, window) };
    }

    private SpritePoint CurrentAnchor()
    {
        return clips.AnchorOf(player.CurrentClip, player.CurrentFrame) ?? clips.AnchorOf(ClipNames.DraggedLoop, 0)!;
    }

    private int CurrentBottomRow()
    {
        int? lowestRow = clips.LowestRowOf(player.CurrentClip, player.CurrentFrame);
        return lowestRow is null ? SpriteFacts.StandingBottomRow : lowestRow.Value + 1;
    }
}

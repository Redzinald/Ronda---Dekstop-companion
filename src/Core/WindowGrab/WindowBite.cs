using Core.Animation;
using Core.Pet;

namespace Core.WindowGrab;

public record WindowBite(Facing Facing, bool WalksOff, bool IsOnTheSide)
{
    public double EdgePastTeeth => Facing.Sign() * (WalksOff ? SpriteFacts.WindowPastTeethWalkingOff : -SpriteFacts.WindowPastTeethBackwards);

    private bool HoldsLeftEdge => WalksOff == (Facing == Facing.Left);

    public int EdgeOf(AppWindow window)
    {
        return HoldsLeftEdge ? window.Left : window.Right;
    }

    public Coordinates TopLeftOf(AppWindow bitten, SpritePoint teeth, Coordinates dog, DogWindowDimensions size)
    {
        int edge = dog.X + size.ToScreen(Facing.InFrame(teeth.X) + EdgePastTeeth);
        int top = IsOnTheSide ? bitten.Top : dog.Y + size.ToScreen(teeth.Y) - bitten.Height;
        return new Coordinates(HoldsLeftEdge ? edge : edge - bitten.Width, top);
    }
}

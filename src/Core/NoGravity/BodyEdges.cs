namespace Core.NoGravity;

public readonly record struct BodyEdges(double Left, double Top, double Right, double Bottom, double TouchLeftY, double TouchTopX, double TouchRightY, double TouchBottomX)
{
    public BodyEdges QuarterTurned()
    {
        return new BodyEdges(-Bottom, Left, -Top, Right, TouchBottomX, -TouchLeftY, TouchTopX, -TouchRightY);
    }

    public BodyEdges Mirrored()
    {
        return new BodyEdges(-Right, Top, -Left, Bottom, TouchRightY, -TouchTopX, TouchLeftY, -TouchBottomX);
    }

    public (double X, double Y) TouchPointOn(Wall wall)
    {
        return (
            wall.X < 0 ? Left : wall.X > 0 ? Right : wall.Y < 0 ? TouchTopX : TouchBottomX,
            wall.Y < 0 ? Top : wall.Y > 0 ? Bottom : wall.X < 0 ? TouchLeftY : TouchRightY);
    }
}

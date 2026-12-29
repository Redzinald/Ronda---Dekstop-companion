using Core.Ground;

namespace Core.NoGravity;

public class FloatingBody(FloatClipCatalog clips)
{
    private static readonly Wall[] Walls = [Wall.Left, Wall.Right, Wall.Top, Wall.Bottom];

    public FloatRoom Room { get; private set; } = new(new SpaceWithoutTaskbar(0, 0, 0, 0), 1);

    public double X { get; set; }

    public double Y { get; set; }

    public double SpeedX { get; set; }

    public double SpeedY { get; set; }

    public double Angle { get; set; }

    public double Spin { get; set; }

    public bool FacesRight { get; set; }

    public FloatPose Pose { get; private set; }

    public double Speed => Math.Sqrt((SpeedX * SpeedX) + (SpeedY * SpeedY));

    public void MoveTo(FloatRoom room)
    {
        X = room.XOf(Room.ScreenXOf(X));
        Y = room.YOf(Room.ScreenYOf(Y));
        Room = room;
    }

    public void StartIn(FloatRoom room, double x, double y, bool facesRight)
    {
        Room = room;
        X = x;
        Y = y;
        FacesRight = facesRight;
        Angle = 0;
        Stop();
    }

    public void Stop()
    {
        SpeedX = 0;
        SpeedY = 0;
        Spin = 0;
    }

    public void Move(double seconds)
    {
        X += SpeedX * seconds;
        Y += SpeedY * seconds;
    }

    public BodyEdges EdgesIn(string clip, int frame)
    {
        return clips.EdgesOf(clips.PoseAt(clip, frame, Angle, FacesRight));
    }

    public void Show(string clip, int frame)
    {
        KeepInside(EdgesIn(clip, frame));
        Pose = clips.PoseAt(clip, frame, Angle, FacesRight);
    }

    public void KeepInside(BodyEdges edges)
    {
        X = Math.Max(-edges.Left, Math.Min(Room.Width - edges.Right, X));
        Y = Math.Max(-edges.Top, Math.Min(Room.Height - edges.Bottom, Y));
    }

    public double GapTo(Wall wall, BodyEdges edges)
    {
        return wall.X < 0 ? X + edges.Left
            : wall.X > 0 ? Room.Width - X - edges.Right
            : wall.Y < 0 ? Y + edges.Top
            : Room.Height - Y - edges.Bottom;
    }

    public void PressAgainst(Wall wall, BodyEdges edges, double most)
    {
        double step = Math.Clamp(GapTo(wall, edges), -most, most);
        X += wall.X * step;
        Y += wall.Y * step;
    }

    public WallAhead? NextWall(BodyEdges edges)
    {
        WallAhead? next = null;
        foreach (Wall wall in Walls)
        {
            double speed = wall.SpeedInto(SpeedX, SpeedY);
            if (speed > 0 && GapTo(wall, edges) / speed is var away && (next is null || away < next.Value.In))
            {
                next = new WallAhead(wall, away);
            }
        }

        return next;
    }
}

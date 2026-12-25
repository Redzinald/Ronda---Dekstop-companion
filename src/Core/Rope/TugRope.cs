using Core.Animation;
using Core.Ground;
using Core.Interfaces;
using Core.Pet;
using Core.Settings;

namespace Core.Rope;

public class TugRope(RopeSpot spot, Turning turning, IMouseCursor mouse, RondaSettings settings)
{
    private readonly RopeLine _line = new(settings.RopeLength);
    private Coordinates _cursor = new(0, 0);
    private Coordinates _dog = new(0, 0);
    private DogWindowDimensions _window = new(0, 0);
    private TimeSpan _onFloorFor;
    private Facing _drawnFacing;
    private IReadOnlyCollection<SpaceWithoutTaskbar> _monitors = [];
    private SpaceWithoutTaskbar _ropeMonitor = new(0, 0, 0, 0);

    public event Action? CameOut;

    public event Action? CarriedAlong;

    public bool IsOut { get; private set; }

    public bool IsInHand { get; private set; }

    public bool IsInHisMouth { get; private set; }

    public RopeSpace Space { get; private set; } = new(0, 1);

    public SpaceWithoutTaskbar Home { get; private set; } = new(0, 0, 0, 0);

    public Coordinates Cursor => _cursor = mouse.GetPosition() ?? _cursor;

    public SpritePoint Hand => Space.ToSprite(Cursor);

    public SpritePoint? Mouth => spot.MouthAt(_dog, _window) is { } mouth ? Space.ToSprite(mouth) : null;

    public bool IsHandBehindHim => turning.Facing.Sign() * (_window.CenterOf(_dog).X - Cursor.X) / _window.Scale > settings.RopeTurnsPast;

    public IReadOnlyList<Coordinates> OnScreen => [.. _line.Points.Select(Space.ToScreen)];

    public int MiddleX => Space.ToScreen(new SpritePoint(_line.MiddleX, 0)).X;

    public Coordinates TopLeft
    {
        get
        {
            // Moves with whoever has the rope: a window moves before its new picture shows, and that end would come loose.
            const double Half = SpriteFacts.RopePictureSize / 2.0;
            const double FromHisFrame = (SpriteFacts.FrameSize / 2.0) - Half;
            if (IsInHisMouth)
            {
                return _dog + new Coordinates(_window.ToScreen(FromHisFrame), _window.ToScreen(FromHisFrame));
            }

            Coordinates middle = IsInHand ? Cursor : Space.ToScreen(new SpritePoint(_line.MiddleX, _line.MiddleRow));
            return middle - new Coordinates(_window.ToScreen(Half), _window.ToScreen(Half));
        }
    }

    public bool LiesStill => IsOut && !IsInHand && !IsInHisMouth && _onFloorFor >= settings.RopeLiesFor;

    public bool LiesOn(SpaceWithoutTaskbar monitor)
    {
        return MiddleX >= monitor.X && MiddleX < monitor.Right;
    }

    public void SeeMonitors(IReadOnlyCollection<SpaceWithoutTaskbar> monitors)
    {
        _monitors = monitors;
    }

    public void Place(Coordinates dog, SpaceWithoutTaskbar home, DogWindowDimensions window)
    {
        _dog = dog;
        _window = window;
        Home = home;
        RopeSpace before = Space;
        Space = new RopeSpace(GroundPlacement.TopTouchingGround(home, window), window.Scale);
        if (IsOut && Space.StandingTop != before.StandingTop && Space.Scale == before.Scale)
        {
            _line.MoveRows((before.StandingTop - Space.StandingTop) / Space.Scale);
        }
    }

    public void MoveWithHim(Coordinates dog)
    {
        _dog = dog;

        // Turned in the air his mouth stays where it was, so the rope already drawn is still right.
        if (IsOut && IsInHisMouth && turning.Facing == _drawnFacing)
        {
            CarriedAlong?.Invoke();
        }
    }

    public void Throw(Facing toward)
    {
        double paws = (_dog.X / _window.Scale) + toward.InFrame(SpriteFacts.BallStartLeft + (SpriteFacts.BallSize / 2.0));
        _ropeMonitor = Home;
        IsOut = true;
        IsInHand = false;
        IsInHisMouth = false;
        _onFloorFor = TimeSpan.Zero;
        _line.Throw(paws, toward.Sign() * settings.RopeThrowDistance, settings.RopeThrowHeight);
        CameOut?.Invoke();
    }

    public void FallFromHisMouth(SpritePoint mouth)
    {
        _ropeMonitor = Home;
        IsOut = true;
        IsInHand = false;
        IsInHisMouth = false;
        _onFloorFor = TimeSpan.Zero;
        _line.HangByTheMiddle(mouth);
        _line.Loosen();
        CameOut?.Invoke();
    }

    public void TakeOffTheFloor()
    {
        IsInHand = true;
        _onFloorFor = TimeSpan.Zero;
    }

    public void HangFromHisMouth()
    {
        if (Mouth is not { } mouth)
        {
            return;
        }

        IsOut = true;
        IsInHand = false;
        IsInHisMouth = true;
        _line.HangByTheMiddle(mouth);
        CameOut?.Invoke();
    }

    public void TakeOut()
    {
        _ropeMonitor = Home;
        IsOut = true;
        IsInHand = true;
        IsInHisMouth = true;
        _line.Lay(Mouth ?? Hand, Hand);
        CameOut?.Invoke();
    }

    public void SlipFromHisMouth()
    {
        IsInHisMouth = false;
    }

    public void LetGo()
    {
        IsInHand = false;
        _onFloorFor = TimeSpan.Zero;
        if (!IsInHisMouth)
        {
            _line.Loosen();
        }
    }

    public void PutAway()
    {
        IsOut = false;
        IsInHand = false;
        IsInHisMouth = false;
    }

    public RopeLook? Follow(TimeSpan passed)
    {
        if (!IsOut || (IsInHisMouth && spot.IsInTheStrip))
        {
            return null;
        }

        _line.Walls = WallsNow();
        _line.Advance(passed, IsInHisMouth ? Mouth : null, IsInHand ? Hand : null);
        _onFloorFor = _line.TouchesFloor ? _onFloorFor + passed : TimeSpan.Zero;
        _drawnFacing = turning.Facing;
        Coordinates topLeft = TopLeft;
        SpritePoint origin = Space.ToSprite(topLeft);
        return new RopeLook([.. _line.Points.Select(each => new SpritePoint(each.X - origin.X, each.Y - origin.Y))], !IsInHisMouth || _line.IsHeldByTheMiddle, IsInHand, turning.Facing, topLeft);
    }

    private RopeWalls? WallsNow()
    {
        if (IsInHand)
        {
            Coordinates cursor = Cursor;
            _ropeMonitor = _monitors.FirstOrDefault(each => cursor.X >= each.X && cursor.X < each.Right && cursor.Y >= each.Y && cursor.Y < each.Bottom) ?? _ropeMonitor;
        }

        if (IsInHisMouth)
        {
            return null;
        }

        double top = IsInHand ? double.NegativeInfinity : Space.ToSprite(new Coordinates(0, _ropeMonitor.Y)).Y;
        return new RopeWalls(Wall(Facing.Left, _ropeMonitor.X), Wall(Facing.Right, _ropeMonitor.Right), top);
    }

    private double Wall(Facing side, int edge)
    {
        // Only from your hand: he can't fetch it off another monitor.
        bool isOpen = IsInHand && MonitorBeyond.Edge(_ropeMonitor, side, _monitors) is not null;
        return isOpen ? side.Sign() * double.PositiveInfinity : edge / Space.Scale;
    }
}

using Core.Animation;
using Core.Ground;
using Core.Interfaces;
using Core.Pet;
using Core.Settings;

namespace Core.WindowGrab;

public class WindowInTeeth(IAppWindows windows, ClipCatalog clips, RondaSettings settings)
{
    private readonly Queue<Coordinates> _lastPlaces = [];
    private AppWindow _window = new(0, 0, 0, 0, 0);
    private WindowBite _bite = new(Facing.Left, false, false);
    private SpaceWithoutTaskbar _home = new(0, 0, 0, 0);
    private Coordinates _place = new(0, 0);
    private (double X, double Y)? _gap;

    public bool IsTaken => windows.Find(_window.Id) is not { IsForeground: false, IsMaximized: false } now
        || !IsNear(now.Width, _window.Width)
        || !IsNear(now.Height, _window.Height)
        || !_lastPlaces.Any(place => IsNear(place.X, now.Left) && IsNear(place.Y, now.Top));

    public void Aim(AppWindow window, WindowBite bite, SpaceWithoutTaskbar home)
    {
        _window = window;
        _bite = bite;
        _home = home;
        _place = window.TopLeft;
        _gap = null;
        _lastPlaces.Clear();
        _lastPlaces.Enqueue(_place);
    }

    public bool TryFollow(string clip, int frame, Coordinates dog, DogWindowDimensions size)
    {
        if (clips.TeethPointOf(clip, frame) is not { } teeth)
        {
            return true;
        }

        Coordinates target = _bite.TopLeftOf(_window, teeth, dog, size);
        double kept = Math.Pow(settings.WindowGapKeptPerFrame, clips.FrameDurationOf(clip) / settings.PaceFrame);
        _gap = _gap is { } gap
            ? (gap.X * kept, gap.Y * kept)
            : (_place.X - target.X, _place.Y - target.Y);
        Coordinates next = new(
            Math.Clamp(target.X + (int)Math.Round(_gap.Value.X), _home.X, _home.Right - _window.Width),
            Math.Clamp(target.Y + (int)Math.Round(_gap.Value.Y), _home.Y, _home.Bottom - _window.Height));
        if (next == _place)
        {
            return true;
        }

        _place = next;
        _lastPlaces.Enqueue(next);
        if (_lastPlaces.Count > settings.WindowMayLagMoves)
        {
            _ = _lastPlaces.Dequeue();
        }

        return windows.MoveTo(_window.Id, next);
    }

    private bool IsNear(int one, int other)
    {
        return Math.Abs(one - other) <= settings.WindowTakenPast;
    }
}

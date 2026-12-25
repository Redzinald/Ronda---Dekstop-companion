using Core.Animation;
using Core.Interfaces;
using Core.Pet;
using Core.Settings;

namespace Core.Tricks;

public class HighFive
{
    private static readonly SpritePoint Pads = new(4, 44);

    private readonly ClipPlayer _player;
    private readonly Turning _turning;
    private readonly IMouseCursor _cursor;
    private readonly TimeProvider _time;
    private readonly RondaSettings _settings;
    private bool _nextClapCounts;
    private bool _hasClapped;
    private long? _waitsSince;
    private Coordinates _dog = new(0, 0);
    private DogWindowDimensions _window = new(0, 0);

    public HighFive(ClipPlayer player, Turning turning, IMouseCursor cursor, TimeProvider time, RondaSettings settings)
    {
        _player = player;
        _turning = turning;
        _cursor = cursor;
        _time = time;
        _settings = settings;

        player.Ticked += WatchForAClap;
    }

    public HandSpot? HandSpot => IsWaitingForAClap
        ? new HandSpot(
            _turning.Facing.InFrame(Pads.X) - _settings.HighFiveHandWithin,
            Pads.Y - _settings.HighFiveHandWithin,
            2 * _settings.HighFiveHandWithin)
        : null;

    private bool IsWaitingForAClap => _player.CurrentClip == ClipNames.HighFiveLoop;

    public void Step(Coordinates dog, DogWindowDimensions window)
    {
        _dog = dog;
        _window = window;
        if (_player.CurrentClip == ClipNames.HighFiveStart && _player.CurrentFrame == 0)
        {
            Begin();
        }
    }

    public bool CatchesMouse(Coordinates mouse, Coordinates dog, DogWindowDimensions window)
    {
        return IsWaitingForAClap && DistanceToPads(mouse, dog, window) <= _settings.HighFiveHandWithin;
    }

    private void Begin()
    {
        _nextClapCounts = true;
        _hasClapped = false;
        _waitsSince = null;
        if (_cursor.GetPosition() is { } cursor)
        {
            _turning.Face(cursor.X < _window.CenterOf(_dog).X ? Facing.Left : Facing.Right);
        }
    }

    private void WatchForAClap()
    {
        if (!IsWaitingForAClap && _player.CurrentClip != ClipNames.HighFiveHit)
        {
            return;
        }

        double distance = _cursor.GetPosition() is { } cursor ? DistanceToPads(cursor, _dog, _window) : double.PositiveInfinity;
        _nextClapCounts |= distance >= _settings.HighFiveAway;
        if (!IsWaitingForAClap)
        {
            return;
        }

        _waitsSince ??= _time.GetTimestamp();
        if (_nextClapCounts && distance <= _settings.HighFiveReach)
        {
            Clap();
        }
        else if (_time.GetElapsedTime(_waitsSince.Value) >= (_hasClapped ? _settings.HighFiveAgainFor : _settings.HighFiveWaitFor))
        {
            _player.ReplaceNext([ClipNames.HighFiveEnd], ClipNames.IdleLoop);
        }
    }

    private void Clap()
    {
        _nextClapCounts = false;
        _hasClapped = true;
        _waitsSince = null;
        _player.Play(ClipNames.HighFiveHit, ClipNames.HighFiveLoop);
    }

    private double DistanceToPads(Coordinates mouse, Coordinates dog, DogWindowDimensions window)
    {
        (int x, int y) = mouse - dog;
        return double.Hypot(_turning.Facing.InFrame(x / window.Scale) - Pads.X, (y / window.Scale) - Pads.Y);
    }
}

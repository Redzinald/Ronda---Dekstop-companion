using Core.Pet;
using Core.Play;
using Core.Settings;

using Microsoft.Extensions.Time.Testing;

namespace Tests.Play;

public class FlingTests
{
    private static readonly TimeSpan Frame = TimeSpan.FromMilliseconds(10);

    private readonly FakeTimeProvider _time = new();
    private readonly Fling _fling;

    public FlingTests()
    {
        _fling = new Fling(_time, new RondaSettings().BallFlingMeasuredOver);
    }

    [Fact]
    public void HasNoSpeedRightAfterTheGrab()
    {
        _fling.Start(new Coordinates(100, 100));

        Assert.Equal((0d, 0d), _fling.SpeedPerSecond());
    }

    [Fact]
    public void MeasuresHowFastItWasMoving()
    {
        _fling.Start(new Coordinates(100, 100));
        for (int frame = 1; frame <= 5; frame++)
        {
            _time.Advance(Frame);
            _fling.Add(new Coordinates(100 + (10 * frame), 100 - (5 * frame)));
        }

        (double x, double y) = _fling.SpeedPerSecond();
        Assert.Equal(1000, x, 6);
        Assert.Equal(-500, y, 6);
    }

    [Fact]
    public void ForgetsMovesThatStoppedBeforeTheLetGo()
    {
        _fling.Start(new Coordinates(100, 100));
        _time.Advance(Frame);
        _fling.Add(new Coordinates(300, 100));
        for (int frame = 0; frame < 10; frame++)
        {
            _time.Advance(Frame);
            _fling.Add(new Coordinates(300, 100));
        }

        Assert.Equal((0d, 0d), _fling.SpeedPerSecond());
    }
}

using Core.Animation;
using Core.Ground;
using Core.Pet;
using Core.Settings;

using Microsoft.Extensions.Time.Testing;

using static Tests.Ground.FullHdMonitor;
using static Tests.Pet.DogAtTwoTimes;

namespace Tests.Ground;

public class FallTests
{
    private const int Ground = 1032 - 186;
    private static readonly RondaSettings TestSettings = new() { Gravity = 2000 };

    private readonly FakeTimeProvider _time = new();

    [Fact]
    public void IsNotFallingUntilDropped()
    {
        Fall fall = new(_time, TestSettings);

        Assert.False(fall.IsFalling);
    }

    [Fact]
    public void KeepsThePushHeCameWithButStaysOnHisMonitor()
    {
        Fall fall = new(_time, TestSettings);
        fall.Start(new Coordinates(1600, 100), sidewaysSpeed: 600, downSpeed: -900);

        _time.Advance(TimeSpan.FromSeconds(0.1));
        Coordinates pushed = fall.Update(WorkArea, Window, SpriteFacts.StandingBottomRow);
        _time.Advance(TimeSpan.FromSeconds(0.9));
        Coordinates later = fall.Update(WorkArea, Window, SpriteFacts.StandingBottomRow);

        Assert.True(pushed.X > 1600);
        Assert.Equal(WorkArea.Y, pushed.Y);
        Assert.Equal(WorkArea.Right - Window.Width, later.X);
    }

    [Fact]
    public void StartsWhereHeWasDropped()
    {
        Fall fall = new(_time, TestSettings);
        fall.Start(new Coordinates(500, 100));

        Coordinates position = fall.Update(WorkArea, Window, SpriteFacts.StandingBottomRow);

        Assert.Equal(new Coordinates(500, 100), position);
        Assert.True(fall.IsFalling);
    }

    [Fact]
    public void FallsStraightDownFasterAndFaster()
    {
        Fall fall = new(_time, TestSettings);
        fall.Start(new Coordinates(500, 100));

        _time.Advance(TimeSpan.FromMilliseconds(100));
        Coordinates afterTenthOfASecond = fall.Update(WorkArea, Window, SpriteFacts.StandingBottomRow);
        _time.Advance(TimeSpan.FromMilliseconds(100));
        Coordinates afterTwoTenths = fall.Update(WorkArea, Window, SpriteFacts.StandingBottomRow);

        Assert.Equal(new Coordinates(500, 120), afterTenthOfASecond);
        Assert.Equal(new Coordinates(500, 180), afterTwoTenths);
    }

    [Fact]
    public void LandsWithHisPawsOnTheGround()
    {
        Fall fall = new(_time, TestSettings);
        fall.Start(new Coordinates(500, 100));

        _time.Advance(TimeSpan.FromSeconds(2));
        Coordinates position = fall.Update(WorkArea, Window, SpriteFacts.StandingBottomRow);

        Assert.Equal(new Coordinates(500, Ground), position);
        Assert.False(fall.IsFalling);
    }

    [Fact]
    public void LandsWhenTheGivenRowReachesTheGround()
    {
        Fall fall = new(_time, TestSettings);
        fall.Start(new Coordinates(500, 100));

        _time.Advance(TimeSpan.FromSeconds(2));
        Coordinates position = fall.Update(WorkArea, Window, bottomRow: 92);

        Assert.Equal(new Coordinates(500, 1032 - 184), position);
        Assert.False(fall.IsFalling);
    }

    [Fact]
    public void LandsStraightAwayWhenDroppedOnTheGround()
    {
        Fall fall = new(_time, TestSettings);
        fall.Start(new Coordinates(500, Ground));

        Coordinates position = fall.Update(WorkArea, Window, SpriteFacts.StandingBottomRow);

        Assert.Equal(new Coordinates(500, Ground), position);
        Assert.False(fall.IsFalling);
    }

    [Fact]
    public void FallsTheSameAtAnyDisplayScaling()
    {
        Fall fall = new(_time, TestSettings);
        fall.Start(new Coordinates(0, 100));

        _time.Advance(TimeSpan.FromMilliseconds(100));
        Coordinates position = fall.Update(new SpaceWithoutTaskbar(0, 0, 3840, 2000), new DogWindowDimensions(288, 288), SpriteFacts.StandingBottomRow);

        Assert.Equal(new Coordinates(0, 130), position);
    }

    [Fact]
    public void UsesTheGravityFromSettings()
    {
        Fall fall = new(_time, new RondaSettings { Gravity = 1000 });
        fall.Start(new Coordinates(500, 100));

        _time.Advance(TimeSpan.FromMilliseconds(100));
        Coordinates position = fall.Update(WorkArea, Window, SpriteFacts.StandingBottomRow);

        Assert.Equal(new Coordinates(500, 110), position);
    }

    [Fact]
    public void StopsWhenCaughtMidFall()
    {
        Fall fall = new(_time, TestSettings);
        fall.Start(new Coordinates(500, 100));

        fall.Stop();

        Assert.False(fall.IsFalling);
    }

    [Fact]
    public void LandsEvenAfterALongPause()
    {
        Fall fall = new(_time, TestSettings);
        fall.Start(new Coordinates(500, 100));

        _time.Advance(TimeSpan.FromHours(1));
        Coordinates position = fall.Update(WorkArea, Window, SpriteFacts.StandingBottomRow);

        Assert.Equal(new Coordinates(500, Ground), position);
        Assert.False(fall.IsFalling);
    }
}

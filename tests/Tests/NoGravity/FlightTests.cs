using Core.Chance;
using Core.Ground;
using Core.NoGravity;
using Core.Settings;

namespace Tests.NoGravity;

public class FlightTests
{
    private const double Step = 1.0 / 120;
    private const double Quarter = Math.PI / 2;
    private const double Tiny = 1e-6;

    private static readonly FloatRoom Room = new(new SpaceWithoutTaskbar(0, 0, 1920, 1032), 2);

    private readonly RondaSettings _settings = new() { NoGravitySeesItComing = 0 };

    [Fact]
    public void NeverLeavesTheWorkAreaInLongRandomThrows()
    {
        for (int seed = 0; seed < 60; seed++)
        {
            Random random = new(seed);
            (FloatingBody body, Flight flight) = Launch(seed, new RondaSettings());
            for (int thrown = 0; thrown < 5; thrown++)
            {
                double way = random.Between(0, Math.Tau);
                body.SpeedX = Math.Cos(way) * _settings.NoGravityMaxThrow;
                body.SpeedY = Math.Sin(way) * _settings.NoGravityMaxThrow;
                body.Spin = random.Between(-_settings.NoGravityMaxSpin, _settings.NoGravityMaxSpin);
                flight.Start(looksFast: true);
                for (int step = 0; step < 20 * 120; step++)
                {
                    flight.Step(Step);
                    AssertInside(body);
                }
            }
        }
    }

    [Theory]
    [InlineData(0, false, BodyPart.Nose)]
    [InlineData(0, true, BodyPart.Bum)]
    [InlineData(1, false, BodyPart.Back)]
    [InlineData(-1, false, BodyPart.Paws)]
    [InlineData(1, true, BodyPart.Back)]
    [InlineData(-1, true, BodyPart.Paws)]
    [InlineData(2, false, BodyPart.Bum)]
    public void TheSideThatHitsTheLeftWallPicksTheBounce(int quarterTurns, bool facesRight, BodyPart expected)
    {
        (FloatingBody body, Flight flight) = Launch(seed: 1, _settings);
        body.FacesRight = facesRight;
        body.Angle = quarterTurns * -Quarter;
        body.SpeedX = -300;

        Assert.Equal(expected, FlyUntilHit(flight).Part);
    }

    [Theory]
    [InlineData(45)]
    [InlineData(100)]
    [InlineData(400)]
    public void PawsPushOffAtLeastAt120(double speed)
    {
        (FloatingBody body, Flight flight) = Launch(seed: 1, _settings);
        body.Y = Room.Height - 60;
        body.SpeedY = speed;
        WallBounce bounce = FlyUntilHit(flight);
        Assert.Equal(BodyPart.Paws, bounce.Part);

        while (!bounce.HasLeft)
        {
            flight.Step(Step);
        }

        Assert.True(-bounce.LeaveSpeedY >= 120 - Tiny);
        Assert.InRange(-body.SpeedY, 119.9, Math.Max(120, speed));
    }

    [Fact]
    public void OnlyTouchesTheWallWhenHeIsSlow()
    {
        (FloatingBody body, Flight flight) = Launch(seed: 1, _settings);
        body.Y = Room.Height - 45;
        body.SpeedY = 30;

        for (int step = 0; step < 240; step++)
        {
            flight.Step(Step);
            Assert.Null(flight.Bounce);
        }

        Assert.True(body.SpeedY < 0);
    }

    [Fact]
    public void PaddlesHimselfUprightOnceHeIsSlow()
    {
        (FloatingBody body, Flight flight) = Launch(seed: 1, _settings);
        body.Angle = 2.5;

        for (int step = 0; step < 10 * 120; step++)
        {
            flight.Step(Step);
        }

        Assert.InRange(Angles.Wrap(body.Angle), -0.3, 0.3);
    }

    private static (FloatingBody Body, Flight Flight) Launch(int seed, RondaSettings settings)
    {
        Random random = new(seed);
        FloatingBody body = new(FloatFile.Clips);
        body.StartIn(Room, Room.Width / 2, Room.Height / 2, facesRight: false);
        Flight flight = new(body, FloatFile.Clips, new FloatEffects(random), settings, random);
        flight.Start();
        return (body, flight);
    }

    private static WallBounce FlyUntilHit(Flight flight)
    {
        for (int step = 0; step < 30 * 120; step++)
        {
            flight.Step(Step);
            if (flight.Bounce is { HasHit: true } bounce)
            {
                return bounce;
            }
        }

        throw new InvalidOperationException("he never hit a wall");
    }

    private static void AssertInside(FloatingBody body)
    {
        BodyEdges edges = FloatFile.Clips.EdgesOf(body.Pose);
        Assert.True(body.X + edges.Left >= -Tiny && body.X + edges.Right <= Room.Width + Tiny, $"x {body.X}");
        Assert.True(body.Y + edges.Top >= -Tiny && body.Y + edges.Bottom <= Room.Height + Tiny, $"y {body.Y}");
    }
}

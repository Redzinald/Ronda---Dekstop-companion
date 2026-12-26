using Core.Animation;
using Core.Duck;
using Core.Pet;
using Core.Rope;
using Core.Settings;
using Core.Sound;

using Microsoft.Extensions.Time.Testing;

using Tests.Attention;

namespace Tests.Duck;

public class SqueakyDuckTests
{
    private static readonly RopeSpace Space = new(846, 2);
    private static readonly DuckWalls Walls = new(0, 960, -423, 93);

    private readonly FakeTimeProvider _time = new();
    private readonly RondaSettings _settings = new();
    private readonly FakeMouseCursor _cursor = new(500);
    private readonly List<DuckSqueak> _squeaks = [];

    [Fact]
    public void SqueaksOnEveryHitWithTheFloorTheWallsAndTheTop()
    {
        DuckFlight flight = new(RoundDuck.Shape, _settings);
        List<DuckHit> hits = [];
        flight.Put(100, 40, 0, Facing.Left, Walls);
        flight.Launch(-900, -900, 0, [new DuckKick(0, 0, 0)]);
        while (!flight.IsAtRest)
        {
            flight.Step(Walls, hits.Add);
        }

        Assert.Contains(hits, hit => hit.Side == DuckSide.Left);
        Assert.Contains(hits, hit => hit.Side == DuckSide.Floor);

        SqueakyDuck duck = Throw(100, -900, -900, _settings with { DuckBounceVaries = 0, DuckKickSideways = 0, DuckKickSpin = 0, DuckFlingSpin = 0 });
        Settle(duck);
        Assert.Equal(hits.Count, _squeaks.Count);
    }

    [Fact]
    public void BouncesOffTheTopOfTheScreen()
    {
        DuckFlight flight = new(RoundDuck.Shape, _settings);
        List<DuckHit> hits = [];
        flight.Put(400, -300, 0, Facing.Right, Walls);
        flight.Launch(0, -900, 0, [new DuckKick(0, 0, 0)]);
        while (!flight.IsAtRest)
        {
            flight.Step(Walls, hits.Add);
        }

        Assert.Equal(DuckSide.Ceiling, hits[0].Side);
    }

    [Fact]
    public void AHarderHitIsLouderAndLower()
    {
        SqueakyDuck duck = Throw(400, 0, -640, _settings with { DuckPitchMin = 1, DuckPitchMax = 1 });
        Settle(duck);

        DuckSqueak first = _squeaks[0];
        DuckSqueak last = _squeaks[^1];
        Assert.Equal(SoundNames.DuckSqueakLong, first.Sound);
        Assert.Equal(SoundNames.DuckSqueakSmall, last.Sound);
        Assert.True(first.Loudness > last.Loudness);
        Assert.True(first.Pitch < last.Pitch);
    }

    [Fact]
    public void ComesToRestUprightWithinReachWhereItSaidItWould()
    {
        Random random = new(7);
        for (int each = 0; each < 300; each++)
        {
            SqueakyDuck duck = Throw(random.Next(0, 960), random.Next(-950, 950), random.Next(-950, 950), _settings, each);
            double foreseen = duck.StopsAtX;
            Settle(duck);

            Assert.Equal(foreseen, duck.X, 6);
            Assert.InRange(duck.X, _settings.DuckEdgeMargin, 960 - _settings.DuckEdgeMargin);
            Assert.Equal((0, 0), (duck.Look.Column, duck.Look.Row));
        }
    }

    [Fact]
    public void TheSquashedPictureKeepsItsEdgeOnTheFloor()
    {
        SqueakyDuck duck = Throw(400, 0, 0, _settings);
        while (_squeaks.Count == 0)
        {
            Refresh(duck);
        }

        DuckLook look = duck.Look;
        Assert.InRange(look.Row, 1, SpriteFacts.DuckSquashLevels);
        double bottom = Space.ToSprite(look.TopLeft).Y + (SpriteFacts.DuckPictureSize / 2.0) + RoundDuck.Shape.ReachOf(look.Column * 10, look.Facing, look.Row).Down;
        Assert.InRange(bottom, 90, 93.5);
    }

    [Fact]
    public void APressSqueezesItAndLettingGoFillsItUp()
    {
        SqueakyDuck duck = Resting();

        Press(duck);
        Refresh(duck);
        Assert.Equal(SpriteFacts.DuckSquashLevels, duck.Look.Row);
        duck.Release();
        Settle(duck);

        Assert.Equal([SoundNames.DuckSqueeze, SoundNames.DuckLetGo], _squeaks.Select(squeak => squeak.Sound));
        Assert.Equal(0, duck.Look.Row);
        Assert.True(duck.IsAtRest);
    }

    [Theory]
    [InlineData(200, 50)]
    [InlineData(-200, -50)]
    [InlineData(700, 95)]
    public void FliesAtTheSpeedOfYourHandButNeverTooFast(int dragged, double movedInATenthOfASecond)
    {
        SqueakyDuck duck = Resting();
        Press(duck);
        Drag(duck, 0, -200, 10);
        Drag(duck, dragged, 0, 20);
        Assert.Equal(DuckPlace.InYourHand, duck.Place);
        duck.Release();
        double released = duck.X;
        for (int each = 0; each < 10; each++)
        {
            Refresh(duck);
        }

        Assert.InRange(duck.X - released, movedInATenthOfASecond - 1, movedInATenthOfASecond + 1);
    }

    [Fact]
    public void FallsStraightDownWhenYouHeldItStill()
    {
        SqueakyDuck duck = Resting();
        Press(duck);
        Drag(duck, 100, -200, 10);
        for (int each = 0; each < 12; each++)
        {
            Refresh(duck);
        }

        duck.Release();
        double released = duck.X;
        Refresh(duck);

        Assert.Equal(released, duck.X, 6);
    }

    [Fact]
    public void ShakingItSqueaks()
    {
        SqueakyDuck duck = Resting();
        Press(duck);
        Drag(duck, 100, 0, 10);
        _squeaks.Clear();
        for (int each = 0; each < 4; each++)
        {
            Drag(duck, each % 2 == 0 ? -80 : 80, 0, 25);
        }

        Assert.Equal(4, _squeaks.Count);
        Assert.All(_squeaks, squeak => Assert.Equal((SoundNames.DuckSqueak, 0.7), (squeak.Sound, squeak.Loudness)));
    }

    [Fact]
    public void StaysOnHisMonitorInYourHand()
    {
        SqueakyDuck duck = Resting();
        Press(duck);

        Drag(duck, 5000, 2000, 10);

        Assert.InRange(duck.X, 0, 960);
        Assert.InRange(duck.Y, -423, 93);
    }

    private SqueakyDuck Resting()
    {
        SqueakyDuck duck = Throw(400, 0, 0, _settings);
        Settle(duck);
        _squeaks.Clear();
        return duck;
    }

    private SqueakyDuck Throw(double x, double speedX, double speedY, RondaSettings settings, int seed = 1)
    {
        SqueakyDuck duck = new(RoundDuck.Shape, _cursor, _time, settings, new Random(seed));
        _squeaks.Clear();
        duck.Squeaked += _squeaks.Add;
        duck.SetRoom(Space, Walls);
        duck.Throw(new SpritePoint(x, 40), 0, Facing.Left, speedX, speedY);
        return duck;
    }

    private void Settle(SqueakyDuck duck)
    {
        int refreshes = 0;
        do
        {
            _time.Advance(TimeSpan.FromMilliseconds(10));
            Assert.True(refreshes++ < 2000, "it never came to rest");
        }
        while (duck.Follow());

        Assert.True(duck.IsAtRest);
    }

    private void Press(SqueakyDuck duck)
    {
        _cursor.X = duck.Center.X;
        _cursor.Y = duck.Center.Y;
        Assert.True(duck.CatchesMouse(duck.Center));
        duck.Press(duck.Center);
    }

    private void Drag(SqueakyDuck duck, int x, int y, int refreshes)
    {
        (int fromX, int fromY) = (_cursor.X, _cursor.Y);
        for (int each = 1; each <= refreshes; each++)
        {
            _cursor.X = fromX + (x * each / refreshes);
            _cursor.Y = fromY + (y * each / refreshes);
            Refresh(duck);
        }
    }

    private void Refresh(SqueakyDuck duck)
    {
        _time.Advance(TimeSpan.FromMilliseconds(10));
        _ = duck.Follow();
    }
}

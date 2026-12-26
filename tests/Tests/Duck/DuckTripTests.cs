using Core.Animation;
using Core.Duck;
using Core.Ground;
using Core.Pet;
using Core.Settings;

using Tests.BoneFetch;
using Tests.Play;
using Tests.Settings;

namespace Tests.Duck;

public class DuckTripTests
{
    private static readonly string[] Games = [ClipNames.DuckPull, ClipNames.DuckRoll, ClipNames.DuckDig, ClipNames.DuckSitOn];

    private static readonly RondaSettings Endless = CalmSettings.NoBlinksOrFidgets with { DuckPutAwayAfter = TimeSpan.FromHours(1) };

    [Theory]
    [InlineData(300, Facing.Right)]
    [InlineData(1500, Facing.Left)]
    public void ThrowsItToTheSideWithMoreRoomMeetsItAndCatchesIt(int dogX, Facing toward)
    {
        BoneScene scene = Play(dogX);
        double thrownFrom = scene.Duck.X;
        Assert.Equal(toward, scene.Turning.Facing);
        Assert.Equal(PetState.PlayingWithDuck, scene.Pet.State);
        Assert.Equal(toward.Sign(), Math.Sign(scene.Duck.StopsAtX - thrownFrom));

        scene.RunUntil(() => scene.Duck.IsInHisMouth);

        AssertInOrder(scene.Started, ClipNames.DuckStalkStart, ClipNames.DuckSniffStart, ClipNames.DuckSniffLoop, ClipNames.DuckNudge, ClipNames.DuckSpook, ClipNames.DuckWiggle, ClipNames.DuckDive);
        Assert.Equal((ClipNames.DuckDive, 14), (scene.Player.CurrentClip, scene.Player.CurrentFrame));
    }

    [Fact]
    public void AlwaysReachesItWhereverItStopsAndNeverLeavesHisMonitor()
    {
        for (int seed = 0; seed < 25; seed++)
        {
            SpaceWithoutTaskbar home = seed % 2 == 0 ? BoneScene.Main : new SpaceWithoutTaskbar(0, 0, 700, 1032);
            BoneScene scene = new(dogX: seed * 20, home: home, seed: seed, settings: Endless);
            scene.DuckTrip.Request();
            int catches = 0;
            bool hadIt = false;
            for (int tick = 0; tick < 32 * 180; tick++)
            {
                scene.Run(scene.Settings.TickInterval);
                Assert.InRange(scene.Position.X, home.X, home.Right - BoneScene.Width);
                catches += scene.Duck.IsInHisMouth && !hadIt ? 1 : 0;
                hadIt = scene.Duck.IsInHisMouth;
            }

            Assert.True(catches >= 4, $"seed {seed}: {catches} catches");
            Assert.DoesNotContain(ClipNames.IdleLoop, scene.Started.Skip(scene.Started.IndexOf(ClipNames.DuckStalkStart)));
        }
    }

    [Fact]
    public void BringsItToTheCursorAndOffersIt()
    {
        BoneScene scene = Play(300);
        scene.Cursor.X = 1500;
        scene.Cursor.Y = 950;

        scene.RunUntil(ClipNames.DuckOfferLoop);
        Assert.InRange(Math.Abs(InHisMouth(scene).X - 1500), 0, 48 * 2);

        scene.Cursor.Y = 300;
        scene.RunUntil(ClipNames.DuckOfferUpLoop);
    }

    [Theory]
    [InlineData(950, ClipNames.DuckOfferStart)]
    [InlineData(300, ClipNames.DuckOfferUpStart)]
    public void PlaysAGameWhenYouDontTakeItForFiveSeconds(int cursorY, string offering)
    {
        BoneScene scene = Play(500, Endless with { DuckBringChance = 1 });
        scene.Cursor.Y = cursorY;
        scene.RunUntil(offering);
        scene.Started.Clear();

        TimeSpan waited = scene.RunUntil(() => scene.Player.CurrentClip is ClipNames.DuckOfferEnd or ClipNames.DuckOfferUpEnd);
        Assert.InRange(waited.TotalSeconds, 4.9, 5.6);

        scene.RunUntil(() => scene.Started.Any(clip => Games.Contains(clip) || clip == ClipNames.DuckPutDown));
        Assert.DoesNotContain(ClipNames.DuckTrotStart, scene.Started);
    }

    [Fact]
    public void NeverPlaysTheSameGameTwiceInARow()
    {
        BoneScene scene = Play(500);
        scene.Run(TimeSpan.FromMinutes(5));

        List<string> games = [.. scene.Started.Where(Games.Contains)];

        Assert.True(games.Count >= 8);
        Assert.Equal(4, games.Take(4).Distinct().Count());
        Assert.All(games.Zip(games.Skip(1)), pair => Assert.NotEqual(pair.First, pair.Second));
    }

    [Fact]
    public void PlaysOrBringsItAtRandomOnceHeHasIt()
    {
        BoneScene scene = Play(500);
        scene.Run(TimeSpan.FromMinutes(10));

        List<string> choices = [.. scene.Started.Where(clip => Games.Contains(clip) || clip is ClipNames.DuckOfferStart or ClipNames.DuckOfferUpStart)];
        int gamesInARow = choices.Zip(choices.Skip(1)).Count(pair => Games.Contains(pair.First) && Games.Contains(pair.Second));

        Assert.True(gamesInARow >= 3, "he always brings it between games");
        Assert.True(choices.Count(clip => !Games.Contains(clip)) >= 3, "he never brings it");
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    public void TheChanceDecidesWhetherHeBringsIt(double chance, bool brings)
    {
        BoneScene scene = Play(500, Endless with { DuckBringChance = chance });
        scene.RunUntil(() => scene.Duck.IsInHisMouth);
        scene.RunUntil(() => scene.Started.Any(Games.Contains));

        Assert.Equal(brings, scene.Started.Contains(ClipNames.DuckOfferUpLoop));
    }

    [Theory]
    [InlineData(ClipNames.DuckDig, 54, 100)]
    [InlineData(ClipNames.DuckDig, 54, 1500)]
    [InlineData(ClipNames.DuckSitOn, 280, 100)]
    [InlineData(ClipNames.DuckSitOn, 280, 1500)]
    public void TheDuckShootsOutBehindHimAndHeHuntsItAgain(string game, int frame, int cursorX)
    {
        BoneScene scene = Play(500);
        scene.Cursor.X = cursorX;
        scene.RunUntil(game);
        scene.RunUntil(() => scene.Duck.IsShown);

        Assert.Equal((game, frame), (scene.Player.CurrentClip, scene.Player.CurrentFrame));
        double from = scene.Duck.X;
        Facing facing = scene.Turning.Facing;
        scene.Run(scene.Settings.TickInterval * 3);
        Assert.Equal(-facing.Sign(), Math.Sign(scene.Duck.X - from));

        scene.Started.Clear();
        scene.RunUntil(() => scene.Duck.IsInHisMouth);
        Assert.DoesNotContain(ClipNames.DuckSniffStart, scene.Started);
    }

    [Fact]
    public void BreaksOffTheHuntWhenYouThrowItAndHuntsItThere()
    {
        BoneScene scene = Play(500);
        scene.RunUntil(ClipNames.DuckWiggle);

        PressTheLooseDuck(scene);
        scene.RunUntil(ClipNames.DuckSitLoop);
        ThrowIt(scene, -300);
        scene.RunUntil(ClipNames.DuckSitUp);
        scene.RunUntil(() => scene.Duck.IsInHisMouth);

        Assert.Equal(PetState.PlayingWithDuck, scene.Pet.State);
    }

    [Fact]
    public void LandsWithoutItWhenYouTakeItFromUnderHisDive()
    {
        BoneScene scene = Play(500);
        scene.RunUntil(() => scene.Player.CurrentClip == ClipNames.DuckDive && scene.Player.CurrentFrame == 8);

        PressTheLooseDuck(scene);
        scene.Cursor.Y -= 200;
        scene.RunUntil(ClipNames.Land);

        Assert.False(scene.Duck.IsInHisMouth);
        Assert.Equal(FetchScene.StandingTop, scene.Position.Y);
        scene.RunUntil(ClipNames.DuckSitLoop);
    }

    [Fact]
    public void SitsWhileYouHoldItAndTipsHisHeadAtASqueak()
    {
        BoneScene scene = Play(500);
        scene.RunUntil(() => scene.Duck.IsAtRest);
        PressTheLooseDuck(scene);

        scene.RunUntil(ClipNames.DuckTilt);
        List<int> tilts = [];
        while (scene.Player.CurrentClip == ClipNames.DuckTilt)
        {
            tilts.Add(scene.Player.CurrentFrame);
            scene.Run(scene.Settings.TickInterval);
        }

        Assert.True(tilts.Max() >= 11 || tilts.Min() <= 1);
        scene.Run(TimeSpan.FromSeconds(30));
        Assert.Equal(ClipNames.DuckSitLoop, scene.Player.CurrentClip);

        scene.Duck.Release();
        scene.RunUntil(ClipNames.DuckSitUp);
    }

    [Theory]
    [InlineData(950, ClipNames.DuckOfferLoop, ClipNames.DuckGive, 1500)]
    [InlineData(300, ClipNames.DuckOfferUpLoop, ClipNames.DuckGiveUp, 100)]
    public void YouCanTakeItFromHisMouth(int cursorY, string offering, string giving, int cursorX)
    {
        BoneScene scene = Play(500);
        scene.Cursor.X = cursorX;
        scene.Cursor.Y = cursorY;
        scene.RunUntil(offering);
        PressTheDuckInHisMouth(scene);
        Assert.False(scene.GrabAndDrop.IsPressed);

        scene.Cursor.Y -= 60;
        _ = scene.Duck.Follow();

        Assert.Equal(DuckPlace.InYourHand, scene.Duck.Place);
        Assert.Equal((giving, 1), (scene.Player.CurrentClip, scene.Player.CurrentFrame));
        scene.RunUntil(ClipNames.DuckSitLoop);

        scene.GrabAndDrop.Release(scene.Position);
        Assert.Equal(DuckPlace.Loose, scene.Duck.Place);
        scene.RunUntil(() => scene.Duck.IsInHisMouth);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(3, 3)]
    [InlineData(12, 8)]
    public void ChompsOncePerSqueezeInHisMouthButAtMostEightTimes(int squeezes, int chomps)
    {
        BoneScene scene = Play(500);
        scene.RunUntil(ClipNames.DuckOfferUpLoop);
        scene.Started.Clear();
        for (int each = 0; each < squeezes; each++)
        {
            PressTheDuckInHisMouth(scene);
            scene.Run(TimeSpan.FromSeconds(0.1));
            scene.GrabAndDrop.Release(scene.Position);
            scene.Run(TimeSpan.FromSeconds(0.1));
        }

        scene.RunUntil(ClipNames.DuckProud);

        Assert.Equal(chomps, scene.Started.Count(clip => clip == ClipNames.DuckChomp));
        Assert.Contains(ClipNames.DuckWow, scene.Started);
    }

    [Fact]
    public void ItDisappearsAfterThirtySecondsWithoutYouOnceHisClipEnds()
    {
        BoneScene scene = Play(500, CalmSettings.NoBlinksOrFidgets);
        TimeSpan played = TimeSpan.Zero;
        (string clip, int frame) = (string.Empty, 0);
        while (scene.DuckTrip.IsOn)
        {
            (clip, frame) = (scene.Player.CurrentClip, scene.Player.CurrentFrame);
            scene.Run(scene.Settings.TickInterval);
            played += scene.Settings.TickInterval;
        }

        Assert.InRange(played.TotalSeconds, 29.9, 42);
        Assert.True(FetchScene.Clips.IsLastFrame(clip, frame), $"cut {clip} on frame {frame}");
        Assert.Equal((PetState.Idle, DuckPlace.Away), (scene.Pet.State, scene.Duck.Place));
        Assert.Equal(ClipNames.IdleLoop, scene.Player.CurrentClip);
    }

    [Fact]
    public void YourTouchStartsTheThirtySecondsOver()
    {
        BoneScene scene = Play(500, CalmSettings.NoBlinksOrFidgets);
        scene.RunUntil(() => scene.Duck.IsAtRest);
        PressTheLooseDuck(scene);
        scene.Run(TimeSpan.FromSeconds(40));
        Assert.True(scene.DuckTrip.IsOn);

        scene.Duck.Release();
        scene.Run(TimeSpan.FromSeconds(29));
        Assert.True(scene.DuckTrip.IsOn);

        scene.RunUntil(PetState.Idle);
        Assert.False(scene.Duck.IsShown);
    }

    [Fact]
    public void DropsItWhenPickedUpAndHuntsItAfterLanding()
    {
        BoneScene scene = Play(500);
        scene.RunUntil(ClipNames.DuckOfferUpLoop);

        scene.PickUpAndDrop();
        Assert.Equal(DuckPlace.Loose, scene.Duck.Place);

        scene.RunUntil(PetState.PlayingWithDuck);
        scene.RunUntil(() => scene.Duck.IsInHisMouth);
    }

    [Fact]
    public void AskingAgainWhileItIsOutDoesNothing()
    {
        BoneScene scene = Play(500, CalmSettings.NoBlinksOrFidgets);
        scene.DuckTrip.Request();

        scene.RunUntil(PetState.Idle);
        scene.Run(TimeSpan.FromSeconds(10));

        Assert.False(scene.DuckTrip.IsOn);
    }

    [Fact]
    public void ThrowsNothingWhenHeIsTooHungryToPlay()
    {
        BoneScene scene = new(isHungry: true);
        scene.DuckTrip.Request();

        scene.NextFrame();
        scene.Hunger.SetLastMeal(scene.Time.GetUtcNow());
        scene.Run(TimeSpan.FromSeconds(10));

        Assert.False(scene.DuckTrip.IsOn);
    }

    private static BoneScene Play(int dogX, RondaSettings? settings = null)
    {
        BoneScene scene = new(dogX, settings: settings ?? Endless);
        scene.DuckTrip.Request();
        scene.RunUntil(() => scene.Duck.IsShown);
        return scene;
    }

    private static Coordinates InHisMouth(BoneScene scene)
    {
        return Assert.IsType<Coordinates>(scene.DuckSpot.DuckAt(scene.Position, FetchScene.Window));
    }

    private static void PressTheDuckInHisMouth(BoneScene scene)
    {
        Coordinates duck = InHisMouth(scene);
        scene.Cursor.X = duck.X;
        scene.Cursor.Y = duck.Y;
        scene.GrabAndDrop.Press(duck, scene.Position, FetchScene.Window);
        Assert.True(scene.Duck.IsPressed);
    }

    private static void PressTheLooseDuck(BoneScene scene)
    {
        Coordinates duck = scene.Duck.Center;
        scene.Cursor.X = duck.X;
        scene.Cursor.Y = duck.Y;
        scene.Duck.Press(duck);
        Assert.True(scene.Duck.IsPressed);
    }

    private static void ThrowIt(BoneScene scene, int by)
    {
        for (int each = 0; each < 10; each++)
        {
            scene.Cursor.X += by / 10;
            scene.Cursor.Y -= 20;
            scene.Run(scene.Settings.TickInterval);
        }

        scene.Duck.Release();
        Assert.False(scene.Duck.IsAtRest);
    }

    private static void AssertInOrder(IReadOnlyList<string> started, params string[] clips)
    {
        int at = 0;
        foreach (string clip in clips)
        {
            at = started.ToList().IndexOf(clip, at);
            Assert.True(at >= 0, $"no {clip} in {string.Join(", ", started)}");
        }
    }
}

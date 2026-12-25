using Core.Animation;
using Core.Feeding;
using Core.Pet;
using Core.Settings;
using Core.Tricks;

using Tests.BoneFetch;
using Tests.Hiding;
using Tests.Play;

namespace Tests.BowlFetch;

public class BowlTripTests
{
    private static readonly TimeSpan AWhile = TimeSpan.FromSeconds(30);

    [Theory]
    [InlineData(500, false, Facing.Left)]
    [InlineData(1500, false, Facing.Right)]
    [InlineData(500, true, Facing.Right)]
    public void WalksOffTheNearerFreeEdgeAndComesBackWithTheBowl(int dogX, bool monitorLeft, Facing expected)
    {
        BoneScene scene = Hungry(dogX, others: monitorLeft ? [BoneScene.LeftMonitor] : []);

        scene.RunUntil(ClipNames.WalkLoop);
        Assert.Equal(expected, scene.Turning.Facing);
        Assert.Equal(PetState.FetchingBowl, scene.Pet.State);
        Assert.Null(scene.Feeding.Bowl);

        scene.RunUntil(PetState.WithBowl);
        Assert.Equal(expected == Facing.Left ? -BoneScene.Width : 1920, scene.Position.X, 16.0);
        Assert.NotEqual(expected, scene.Turning.Facing);
        Assert.NotNull(scene.Feeding.Bowl);
        string[] way = [ClipNames.BowlHungry, ClipNames.StartWalk, ClipNames.WalkLoop];
        Assert.Equal(way, scene.Started.SkipWhile(clip => clip != ClipNames.BowlHungry).Take(3));
    }

    [Fact]
    public void IsGoneForAMomentAtTheEdge()
    {
        BoneScene scene = Hungry(dogX: 100);
        scene.RunUntil(() => scene.Position.X == -BoneScene.Width);

        TimeSpan gone = scene.RunUntil(PetState.WithBowl);

        Assert.InRange(gone, scene.Settings.BoneGoneMin, scene.Settings.BoneGoneMax + TimeSpan.FromSeconds(0.2));
    }

    [Fact]
    public void StaysWhileFeedIsStillLocked()
    {
        BoneScene scene = Hungry();
        scene.Hunger.SetLastMeal(scene.Time.GetUtcNow());
        scene.Hunger.UseFood(100);
        Assert.True(scene.Hunger.IsHungry);

        scene.Run(AWhile);

        Assert.DoesNotContain(ClipNames.BowlHungry, scene.Started);
    }

    [Theory]
    [InlineData("menu")]
    [InlineData("tired")]
    [InlineData("away")]
    [InlineData("does not walk around")]
    [InlineData("hidden")]
    [InlineData("no free edge")]
    public void StaysWhen(string reason)
    {
        BoneScene scene = Hungry(others: reason == "no free edge" ? [BoneScene.LeftMonitor, BoneScene.RightMonitor] : []);
        switch (reason)
        {
            case "menu":
                scene.Menu.Open();
                break;
            case "tired":
                scene.Meters.SetForDebugging(energy: 19, mood: 80);
                break;
            case "away":
                scene.Time.Advance(scene.Settings.PcInUseWithin);
                break;
            case "does not walk around":
                scene.User.Change(scene.User.Value with { WalksAround = false });
                break;
            case "hidden":
                scene.Foreground.PlayFullscreen(FakeForegroundApp.MainMonitor);
                scene.Hiding.Check(FetchScene.Window.CenterOf(scene.Position));
                break;
        }

        scene.Run(AWhile, userIsActive: reason != "away");

        Assert.DoesNotContain(ClipNames.BowlHungry, scene.Started);
    }

    [Fact]
    public void GoesBeforeHeComesToYouWithALowMood()
    {
        BoneScene scene = Hungry();
        scene.Meters.SetForDebugging(energy: 100, mood: 5);

        scene.NextFrame();

        Assert.Equal(PetState.FetchingBowl, scene.Pet.State);
    }

    [Fact]
    public void TurnsBackFromLookingAtYouFirst()
    {
        BoneScene scene = Hungry();
        scene.Player.Play(ClipNames.LookLoop, ClipNames.LookLoop);

        scene.RunUntil(ClipNames.BowlHungry);

        Assert.Equal(ClipNames.LookBack, scene.Started[^2]);
    }

    [Fact]
    public void GrabbedBeforeHeHasTheBowlHeStartsOver()
    {
        BoneScene scene = Hungry();
        scene.RunUntil(ClipNames.WalkLoop);

        scene.PickUpAndDrop();
        Assert.False(scene.Feeding.HasHisBowl);
        scene.RunUntil(ClipNames.BowlHungry);

        Assert.Equal(PetState.FetchingBowl, scene.Pet.State);
    }

    [Theory]
    [InlineData(1000)]
    [InlineData(300)]
    [InlineData(1800)]
    public void BringsItUnderYourCursorAndPutsItDown(int cursorX)
    {
        BoneScene scene = Hungry(cursorX: cursorX);

        scene.RunUntil(ClipNames.BowlPutDown);

        Assert.InRange(CenterX(scene), cursorX - 40, cursorX + 40);
        Assert.True(scene.Started.Count(clip => clip == ClipNames.BowlWalkLoop) >= scene.Settings.BowlWalkInLoopsMin);
    }

    [Fact]
    public void ComesInAllTheWayWhenYourCursorIsAtThatEdge()
    {
        BoneScene scene = Hungry(cursorX: 0);

        scene.RunUntil(ClipNames.BowlWalkStop);

        Assert.True(scene.Position.X >= 0);
        Assert.Equal(scene.Settings.BowlWalkInLoopsMin, scene.Started.Count(clip => clip == ClipNames.BowlWalkLoop));
    }

    [Fact]
    public void AsksOverAndOverWithTheBowlOnTheFloor()
    {
        BoneScene scene = Asking();
        int started = scene.Started.Count;

        scene.Run(TimeSpan.FromMinutes(5));

        string[] asked = [.. scene.Started.Skip(started)];
        Assert.All(asked, clip => Assert.True(clip is ClipNames.BowlAskLook or ClipNames.BowlAskPaw, clip));
        Assert.InRange(asked.Count(clip => clip == ClipNames.BowlAskPaw) / (double)asked.Length, 0.2, 0.5);
    }

    [Fact]
    public void ShowsTheEmptyBowlOnTheFloorInFrontOfHim()
    {
        BoneScene scene = Asking();

        scene.RunUntil(ClipNames.BowlAskLook);

        BowlLook bowl = Assert.IsType<BowlLook>(scene.Feeding.Bowl);
        Assert.Equal(new BowlLook(5, 76 + 3, 0, 32), bowl);
        Assert.Equal(96 - 5 - 25, bowl.LeftInFrame(Facing.Right));
    }

    [Theory]
    [InlineData(300)]
    [InlineData(1600)]
    public void PicksItUpAndFollowsYourCursor(int cursorX)
    {
        BoneScene scene = Asking(cursorX: 1000);
        int started = scene.Started.Count;

        scene.Cursor.X = cursorX;
        scene.RunUntil(ClipNames.BowlPutDown);

        string[] after = [.. scene.Started.Skip(started).SkipWhile(clip => clip is ClipNames.BowlAskLook or ClipNames.BowlAskPaw)];
        string[] way = [ClipNames.BowlPickUp, ClipNames.BowlWalkStart, ClipNames.BowlWalkLoop];
        Assert.Equal(way, after.Take(3));
        Assert.Equal(ClipNames.BowlWalkStop, after[^2]);
        Assert.InRange(CenterX(scene), cursorX - 40, cursorX + 40);
        Assert.Equal(cursorX < 1000 ? Facing.Left : Facing.Right, scene.Turning.Facing);
    }

    [Fact]
    public void ASmallMoveDoesNotMakeHimPickItUp()
    {
        BoneScene scene = Asking();
        int started = scene.Started.Count;

        scene.Cursor.X = CenterX(scene) + 90;
        scene.Run(AWhile);

        Assert.DoesNotContain(ClipNames.BowlPickUp, scene.Started.Skip(started));
    }

    [Fact]
    public void TurnsRoundAfterACursorThatPassedHim()
    {
        BoneScene scene = Hungry(cursorX: 1500);
        scene.RunUntil(() => scene.Pet.State == PetState.WithBowl && CenterX(scene) > 900);

        scene.Cursor.X = 400;
        scene.RunUntil(ClipNames.BowlPutDown);

        Assert.InRange(CenterX(scene), 360, 440);
        Assert.Equal(Facing.Left, scene.Turning.Facing);
        Assert.DoesNotContain(ClipNames.BowlPickUp, scene.Started);
    }

    [Theory]
    [InlineData(-900)]
    [InlineData(2800)]
    public void WaitsAtTheEdgeNearestToACursorOnAnotherMonitor(int cursorX)
    {
        BoneScene scene = Hungry(cursorX: cursorX);

        scene.RunUntil(ClipNames.BowlPutDown);

        int edge = cursorX < 0 ? 0 : 1920 - BoneScene.Width;
        Assert.InRange(scene.Position.X, Math.Max(0, edge - 88), Math.Min(1920 - BoneScene.Width, edge + 88));
    }

    [Fact]
    public void FeedFillsTheBowlHeBroughtAndEndsWithThePush()
    {
        BoneScene scene = Asking(cursorX: 1200);
        Facing facing = scene.Turning.Facing;
        int started = scene.Started.Count;
        int x = scene.Position.X;

        scene.Feeding.Serve();
        while (scene.Player.CurrentClip != ClipNames.EatStart)
        {
            Assert.NotNull(scene.Feeding.Bowl);
            scene.Run(scene.Settings.TickInterval);
        }

        Assert.Equal(x, scene.Position.X);
        scene.RunUntil(PetState.Pushing);
        scene.RunUntil(PetState.Idle);

        string[] meal = [.. scene.Started.Skip(started)];
        Assert.Equal(ClipNames.BowlFill, meal[0]);
        Assert.Equal(ClipNames.EatStart, meal[1]);
        Assert.Equal(ClipNames.PushEnd, meal[^1]);
        Assert.DoesNotContain(ClipNames.BowlLands, meal);
        Assert.Equal(facing, scene.Turning.Facing);
        Assert.False(scene.Hunger.IsHungry);

        scene.Run(AWhile);
        Assert.False(scene.Feeding.HasHisBowl);
        Assert.Single(scene.Started, ClipNames.BowlHungry);
    }

    [Fact]
    public void FeedWaitsUntilHeHasPutTheBowlDown()
    {
        BoneScene scene = Hungry(cursorX: 1700);
        scene.RunUntil(() => scene.Pet.State == PetState.WithBowl && scene.Position.X > 200);

        scene.Feeding.Serve();
        scene.RunUntil(PetState.Feeding);

        Assert.Equal(ClipNames.BowlPutDown, scene.Player.CurrentClip);
        Assert.True(CenterX(scene) < 700);
    }

    [Fact]
    public void GrabbedWithTheBowlHePutsItDownAgainAfterLanding()
    {
        BoneScene scene = Asking();

        scene.PickUpAndDrop();
        Assert.Null(scene.Feeding.Bowl);
        scene.RunUntil(PetState.WithBowl);
        scene.RunUntil(() => scene.Player.CurrentClip != ClipNames.Land);

        Assert.Equal(ClipNames.BowlPutDown, scene.Player.CurrentClip);
        Assert.Single(scene.Started, ClipNames.BowlHungry);
    }

    [Theory]
    [InlineData("pet", PetState.BeingPetted)]
    [InlineData("trick", PetState.DoingTrick)]
    [InlineData("rest", PetState.Resting)]
    public void DoesWhatYouAskWithoutTheBowlThenHasItAgain(string asked, PetState doing)
    {
        BoneScene scene = Asking();
        Ask(scene, asked);

        scene.RunUntil(doing);
        scene.RunUntil(() => scene.Player.CurrentClip is not (ClipNames.BowlAskLook or ClipNames.BowlAskPaw or ClipNames.BowlPutDown));
        Assert.Null(scene.Feeding.Bowl);
        if (doing == PetState.Resting)
        {
            scene.Run(TimeSpan.FromSeconds(20));
            scene.Menu.Open();
            scene.Menu.Close();
        }

        scene.RunUntil(PetState.WithBowl);
        scene.RunUntil(ClipNames.BowlAskLook);

        Assert.NotNull(scene.Feeding.Bowl);
        Assert.Single(scene.Started, ClipNames.BowlHungry);
    }

    [Fact]
    public void StaysPutAndOnlyLooksAtYouWhileTheMenuIsOpen()
    {
        BoneScene scene = Asking();
        scene.Menu.Open();
        scene.Run(TimeSpan.FromSeconds(6));
        int started = scene.Started.Count;

        scene.Cursor.X = 1800;
        scene.Run(TimeSpan.FromMinutes(1));

        Assert.All(scene.Started.Skip(started), clip => Assert.Equal(ClipNames.BowlAskLook, clip));
    }

    [Fact]
    public void StopsWalkingWhenTheMenuOpens()
    {
        BoneScene scene = Hungry(cursorX: 1700);
        scene.RunUntil(() => scene.Pet.State == PetState.WithBowl && scene.Position.X > 200);

        scene.Menu.Open();
        TimeSpan took = scene.RunUntil(ClipNames.BowlPutDown);

        Assert.True(took < TimeSpan.FromSeconds(1.5));
    }

    [Theory]
    [InlineData("tired")]
    [InlineData("fed")]
    public void TheBowlIsGoneWhenTheClipEnds(string reason)
    {
        BoneScene scene = Asking();
        string clip = scene.Player.CurrentClip;
        if (reason == "tired")
        {
            scene.Meters.SetForDebugging(energy: 19, mood: 80);
        }
        else
        {
            scene.Hunger.SetLastMeal(scene.Time.GetUtcNow());
        }

        Assert.NotNull(scene.Feeding.Bowl);
        scene.RunUntil(() => scene.Player.CurrentClip != clip);

        Assert.Equal(PetState.Idle, scene.Pet.State);
        Assert.Equal(ClipNames.IdleLoop, scene.Player.CurrentClip);
        Assert.Null(scene.Feeding.Bowl);
        Assert.False(scene.Feeding.HasHisBowl);
    }

    [Fact]
    public void RestedAndStillHungryHeFetchesItAgain()
    {
        BoneScene scene = Asking();
        scene.Meters.SetForDebugging(energy: 19, mood: 80);
        scene.RunUntil(PetState.Idle);

        scene.Meters.SetForDebugging(energy: 60, mood: 80);
        scene.RunUntil(PetState.WithBowl);

        Assert.Equal(2, scene.Started.Count(clip => clip == ClipNames.BowlHungry));
    }

    [Fact]
    public void DoesNotLieDownByHimself()
    {
        BoneScene scene = Asking();

        scene.Run(TimeSpan.FromMinutes(10), userIsActive: false);

        Assert.Equal(PetState.WithBowl, scene.Pet.State);
    }

    private static int CenterX(BoneScene scene)
    {
        return FetchScene.Window.CenterOf(scene.Position).X;
    }

    private static void Ask(BoneScene scene, string asked)
    {
        if (asked == "pet")
        {
            scene.Stroking.Request();
        }
        else if (asked == "rest")
        {
            scene.Resting.Request();
        }
        else
        {
            scene.Bones.Add(scene.Teaching.PriceOf(Trick.GivePaw));
            Assert.True(scene.Teaching.TryTeach(Trick.GivePaw));
        }
    }

    private static BoneScene Hungry(int dogX = 500, int cursorX = 1000, IReadOnlyList<Core.Ground.SpaceWithoutTaskbar>? others = null)
    {
        BoneScene scene = new(dogX, others: others, walksAround: true, isHungry: true);
        scene.Cursor.X = cursorX;
        return scene;
    }

    private static BoneScene Asking(int cursorX = 1000)
    {
        BoneScene scene = Hungry(cursorX: cursorX);
        scene.RunUntil(() => scene.Player.CurrentClip is ClipNames.BowlAskLook or ClipNames.BowlAskPaw && scene.Pet.State == PetState.WithBowl);
        return scene;
    }

    [Fact]
    public void WaitsQuietlyFromTheEndOfTheFirstPutDownUntilHeIsFed()
    {
        BoneScene scene = Hungry();
        scene.RunUntil(ClipNames.BowlPutDown);
        Assert.False(scene.BowlTrip.WaitsQuietly);

        scene.RunUntil(() => scene.Player.CurrentClip is ClipNames.BowlAskLook or ClipNames.BowlAskPaw);
        Assert.True(scene.BowlTrip.WaitsQuietly);
        scene.PickUpAndDrop();
        scene.RunUntil(PetState.WithBowl);
        Assert.True(scene.BowlTrip.WaitsQuietly);

        scene.Feeding.Serve();
        scene.RunUntil(ClipNames.BowlFill);
        Assert.False(scene.BowlTrip.WaitsQuietly);
    }
}

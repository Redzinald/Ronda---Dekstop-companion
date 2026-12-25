using Core.Animation;
using Core.Pet;

using Tests.Play;

namespace Tests.Attention;

public class ComingToYouTests
{
    private static readonly TimeSpan AWhile = TimeSpan.FromSeconds(40);

    [Theory]
    [InlineData(1500)]
    [InlineData(1010)]
    [InlineData(650)]
    [InlineData(120)]
    public void WalksUntilHeIsUnderYourCursorAndLooksAtYou(int cursorX)
    {
        ComingScene scene = new(cursorX);

        scene.RunUntil(() => scene.IsLooking);

        Assert.InRange(scene.CenterX, cursorX - 40, cursorX + 40);
        Assert.Equal(1, scene.Walks);
        Assert.Equal(PetState.Idle, scene.Pet.State);
    }

    [Fact]
    public void OnlyLooksIfHeIsAlreadyThere()
    {
        ComingScene scene = new(cursorX: 600);

        scene.RunUntil(() => scene.IsLooking);

        Assert.Equal(0, scene.Walks);
    }

    [Theory]
    [InlineData(1100, 1700)]
    [InlineData(1700, 1100)]
    [InlineData(1500, 200)]
    public void FollowsACursorThatMovesWhileHeWalks(int before, int after)
    {
        ComingScene scene = new(before);
        scene.RunUntil(() => scene.CenterX > 800);

        scene.Cursor.X = after;
        scene.RunUntil(() => scene.IsLooking);

        Assert.InRange(scene.CenterX, after - 40, after + 40);
    }

    [Fact]
    public void ASmallMoveDoesNotMakeHimGetGoing()
    {
        ComingScene scene = new(cursorX: 600);
        scene.RunUntil(() => scene.Player.CurrentClip == ClipNames.LookLoop);

        scene.Cursor.X = scene.CenterX + 90;
        scene.Run(TimeSpan.FromSeconds(10));

        Assert.Equal(0, scene.Walks);
        Assert.True(scene.IsLooking);
    }

    [Theory]
    [InlineData(-900, 0)]
    [InlineData(2500, 1920 - 192)]
    [InlineData(3, 0)]
    public void GoesToTheEdgeNearestToACursorOnAnotherMonitor(int cursorX, int edge)
    {
        ComingScene scene = new(cursorX);

        scene.RunUntil(() => scene.IsLooking);

        Assert.InRange(scene.LeftX, Math.Max(0, edge - 88), Math.Min(1920 - 192, edge + 88));
        Assert.Equal(1, scene.Walks);
    }

    [Theory]
    [InlineData(20, 100, true)]
    [InlineData(10, 19, true)]
    [InlineData(10, 100, false)]
    public void StaysWhereHeIsUnlessHeIsSadAndRestedAndMayWalk(double mood, double energy, bool walksAround)
    {
        ComingScene scene = new(cursorX: 1500, mood, energy, walksAround: walksAround);

        scene.Run(AWhile);

        Assert.Equal(0, scene.Walks + scene.Looks);
    }

    [Fact]
    public void StaysWhereHeIsWhileHidden()
    {
        ComingScene scene = new(cursorX: 1500);
        scene.Hide();

        scene.Run(AWhile);

        Assert.Equal(0, scene.Walks + scene.Looks);
    }

    [Fact]
    public void WaitsUntilYouUseThePc()
    {
        ComingScene scene = new(cursorX: 1500);
        scene.Menu.Open();
        scene.Run(TimeSpan.FromMinutes(4), userIsActive: false);
        scene.Menu.Close();
        scene.Run(AWhile, userIsActive: false);
        Assert.Equal(0, scene.Walks);

        scene.RunUntil(() => scene.Walks == 1);
    }

    [Fact]
    public void OpeningTheMenuStopsHim()
    {
        ComingScene scene = new(cursorX: 1700);
        scene.RunUntil(() => scene.CenterX > 700);

        scene.Menu.Open();
        scene.RunUntil(() => scene.Player.CurrentClip == ClipNames.LookLoop);
        Assert.InRange(scene.CenterX, 700, 900);
        scene.Run(AWhile);
        Assert.Equal(ClipNames.LookLoop, scene.Player.CurrentClip);

    }

    [Fact]
    public void OpeningTheMenuWhileHeLooksDoesNotMakeHimTurnTwice()
    {
        ComingScene scene = new(cursorX: 600);
        scene.RunUntil(() => scene.Player.CurrentClip == ClipNames.LookLoop);

        scene.Menu.Open();
        scene.Run(AWhile);

        Assert.True(scene.IsLooking);
        Assert.Equal(1, scene.Looks);
    }

    [Fact]
    public void ABallIsMoreImportant()
    {
        ComingScene scene = new(cursorX: 600);
        scene.RunUntil(() => scene.Player.CurrentClip == ClipNames.LookLoop);

        scene.Ball.Throw(new Coordinates(900, 900), Facing.Right, FetchScene.WorkArea, FetchScene.Window.Scale);

        Assert.InRange(scene.RunUntil(() => scene.Pet.State == PetState.Fetching), TimeSpan.Zero, TimeSpan.FromSeconds(3));
    }

    [Fact]
    public void KeepsFollowingYouForAsLongAsHisMoodIsLow()
    {
        ComingScene scene = new(cursorX: 600);
        for (int round = 0; round < 10; round++)
        {
            foreach (int cursorX in new[] { 900, 400, 1500 })
            {
                scene.Cursor.X = cursorX;
                scene.RunUntil(() => scene.IsLooking && Math.Abs(scene.CenterX - cursorX) <= 40);
                scene.Run(TimeSpan.FromMinutes(1));
                Assert.True(scene.IsLooking);
            }
        }

        Assert.Equal(30, scene.Walks);
    }

    [Theory]
    [InlineData(100, 20)]
    [InlineData(19, 10)]
    public void StopsOnceHeIsCheeredUpOrTired(double energy, double mood)
    {
        ComingScene scene = new(cursorX: 600);
        scene.RunUntil(() => scene.Player.CurrentClip == ClipNames.LookLoop);

        scene.Meters.SetForDebugging(energy, mood);
        scene.Cursor.X = 1500;
        scene.Run(AWhile);

        Assert.Equal(0, scene.Walks);
        Assert.False(scene.IsLooking);
    }

    [Fact]
    public void ComesBackAfterTheMenuCloses()
    {
        ComingScene scene = new(cursorX: 600);
        scene.RunUntil(() => scene.Player.CurrentClip == ClipNames.LookLoop);
        scene.Menu.Open();
        scene.Cursor.X = 1200;
        scene.Run(AWhile);
        Assert.Equal(0, scene.Walks);

        scene.Menu.Close();
        scene.RunUntil(() => scene.IsLooking && scene.Walks == 1);

        Assert.InRange(scene.CenterX, 1160, 1240);
    }

    [Fact]
    public void HisStepsAreHeardOnlyOnTheFirstWalkOfALowMood()
    {
        ComingScene scene = new(cursorX: 1500);
        Assert.True(IsHeardOnTheWalkTo(1500));
        Assert.False(IsHeardOnTheWalkTo(300));

        scene.Meters.SetForDebugging(energy: 100, mood: 80);
        scene.Run(TimeSpan.FromSeconds(3));
        scene.Meters.SetForDebugging(energy: 100, mood: 10);

        Assert.True(IsHeardOnTheWalkTo(1500));

        bool IsHeardOnTheWalkTo(int x)
        {
            scene.Cursor.X = x;
            scene.RunUntil(() => scene.Player.CurrentClip == ClipNames.StopWalk);
            bool isHeard = scene.StepsAreHeard;
            scene.RunUntil(() => scene.IsLooking);
            Assert.False(scene.StepsAreHeard);
            return isHeard;
        }
    }

    [Fact]
    public void HasReachedYouOnceHeTurnsToYouButNotWhenTheMenuOpens()
    {
        ComingScene scene = new(cursorX: 1500);
        scene.RunUntil(() => scene.Player.CurrentClip == ClipNames.WalkLoop);
        Assert.False(scene.HasReachedYou);
        scene.RunUntil(() => scene.Player.CurrentClip == ClipNames.LookTurn);
        Assert.True(scene.HasReachedYou);

        scene.Menu.Open();
        scene.Run(TimeSpan.FromSeconds(1));

        Assert.False(scene.HasReachedYou);
    }
}

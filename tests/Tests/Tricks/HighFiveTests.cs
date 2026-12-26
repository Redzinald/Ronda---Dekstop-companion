using Core.Animation;
using Core.Pet;
using Core.Tricks;

using Tests.BoneFetch;
using Tests.Play;

namespace Tests.Tricks;

public class HighFiveTests
{
    private static readonly SpritePoint Pads = new(4, 44);
    private static readonly SpritePoint JustAway = new(4, 44 - 17);
    private static readonly SpritePoint NotQuiteAway = new(4, 44 - 14);
    private static readonly SpritePoint FarAhead = new(-100, 44);

    private readonly BoneScene _scene = new();
    private readonly List<Trick> _finished = [];

    public HighFiveTests()
    {
        _scene.Performing.Finished += _finished.Add;
    }

    [Theory]
    [InlineData(200, Facing.Left)]
    [InlineData(900, Facing.Right)]
    public void TurnsToTheCursorAndHoldsHisPawsUp(int cursorX, Facing expected)
    {
        _scene.Cursor.X = cursorX;

        Ask();
        _scene.RunUntil(ClipNames.HighFiveStart);
        Assert.Equal(expected, _scene.Turning.Facing);

        _scene.RunUntil(ClipNames.HighFiveLoop);
        Assert.Equal(PetState.DoingTrick, _scene.Pet.State);
    }

    [Theory]
    [InlineData(200)]
    [InlineData(900)]
    public void ClapsAtOnceWhenTheCursorComesToHisPads(int cursorX)
    {
        HoldUpHisPaws(cursorX);
        _scene.RunUntil(() => _scene.Player.CurrentFrame == 5);

        PutCursorAt(Pads);
        _scene.Run(_scene.Settings.TickInterval);

        Assert.Equal(ClipNames.HighFiveHit, _scene.Player.CurrentClip);
        Assert.Equal(0, _scene.Player.CurrentFrame);
    }

    [Fact]
    public void ClapsRightAfterTheStartWhenTheCursorIsAlreadyThere()
    {
        _scene.Cursor.X = 200;
        Ask();
        _scene.RunUntil(ClipNames.HighFiveStart);

        PutCursorAt(Pads);
        _scene.RunUntil(ClipNames.HighFiveHit);

        Assert.InRange(_scene.Started.Count(clip => clip == ClipNames.HighFiveLoop), 0, 1);
        Assert.Equal(ClipNames.HighFiveStart, _scene.Started.Last(clip => clip is not (ClipNames.HighFiveLoop or ClipNames.HighFiveHit)));
    }

    [Theory]
    [InlineData(10, true)]
    [InlineData(12, false)]
    public void ClapsOnlyWithinReach(double away, bool claps)
    {
        HoldUpHisPaws();

        PutCursorAt(new SpritePoint(Pads.X, Pads.Y + away));
        _scene.Run(TimeSpan.FromSeconds(1));

        Assert.Equal(claps ? 1 : 0, Claps());
    }

    [Fact]
    public void ClapsAgainOnlyOnceTheCursorHasMovedAway()
    {
        HoldUpHisPaws();
        ClapAndHoldUpAgain();

        PutCursorAt(NotQuiteAway);
        _scene.Run(_scene.Settings.TickInterval);
        PutCursorAt(Pads);
        _scene.Run(_scene.Settings.TickInterval);
        Assert.Equal(1, Claps());

        PutCursorAt(JustAway);
        _scene.Run(_scene.Settings.TickInterval);
        PutCursorAt(Pads);
        _scene.Run(_scene.Settings.TickInterval);
        Assert.Equal(2, Claps());
    }

    [Fact]
    public void MovingAwayDuringTheClapCountsToo()
    {
        HoldUpHisPaws();
        PutCursorAt(Pads);
        _scene.RunUntil(ClipNames.HighFiveHit);
        PutCursorAt(JustAway);
        _scene.Run(_scene.Settings.TickInterval);
        PutCursorAt(Pads);

        _scene.RunUntil(() => Claps() == 2);

        Assert.DoesNotContain(ClipNames.HighFiveEnd, _scene.Started);
    }

    [Fact]
    public void EndsAfterOneMoreLoopWithoutAnotherClap()
    {
        HoldUpHisPaws();
        ClapAndHoldUpAgain();

        TimeSpan waited = _scene.RunUntil(ClipNames.HighFiveEnd);

        Assert.Equal(TimeSpan.FromSeconds(1.5), waited);
        Assert.Empty(_finished);
        _scene.RunUntil(() => _finished.Count == 1);
        Assert.Equal(ClipNames.HighFiveEnd, _scene.Player.CurrentClip);
        Assert.Equal(19, _scene.Player.CurrentFrame);
    }

    [Fact]
    public void GivesUpAfterTenSecondsAndStillCounts()
    {
        HoldUpHisPaws();

        TimeSpan waited = _scene.RunUntil(ClipNames.HighFiveEnd);
        Assert.InRange(waited, TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(11.5));

        _scene.RunUntil(() => _finished.Count == 1);
        Assert.Equal([Trick.HighFive], _finished);
        Assert.Equal(0, Claps());
    }

    [Fact]
    public void AGrabWhileHeWaitsCancelsItWithoutCounting()
    {
        HoldUpHisPaws();

        _scene.PickUpAndDrop();
        PutCursorAt(Pads);
        _scene.Run(TimeSpan.FromSeconds(12));

        Assert.Empty(_finished);
        Assert.Equal(0, Claps());
        Assert.True(_scene.Performing.CanAsk);
    }

    [Theory]
    [InlineData(200, -18, true)]
    [InlineData(200, -22, false)]
    [InlineData(900, -18, true)]
    public void CatchesTheMouseAroundHisPadsAlsoOutsideHisFrame(int cursorX, double x, bool catches)
    {
        HoldUpHisPaws(cursorX);

        Assert.Equal(catches, _scene.HighFive.CatchesMouse(OnScreen(new SpritePoint(x, Pads.Y)), _scene.Position, FetchScene.Window));
    }

    [Fact]
    public void CatchesTheMouseOnlyWhileHeWaitsForAClap()
    {
        Assert.Null(_scene.HighFive.HandSpot);
        HoldUpHisPaws();
        Assert.Equal(new HandSpot(-20, 20, 48), _scene.HighFive.HandSpot);

        PutCursorAt(Pads);
        _scene.RunUntil(ClipNames.HighFiveHit);

        Assert.Null(_scene.HighFive.HandSpot);
        Assert.False(_scene.HighFive.CatchesMouse(OnScreen(Pads), _scene.Position, FetchScene.Window));
    }

    private void Ask()
    {
        _scene.Bones.Add(_scene.Teaching.PriceOf(Trick.HighFive));
        Assert.True(_scene.Teaching.TryTeach(Trick.HighFive));
    }

    private void HoldUpHisPaws(int cursorX = 200)
    {
        _scene.Cursor.X = cursorX;
        Ask();
        _scene.RunUntil(ClipNames.HighFiveStart);
        PutCursorAt(FarAhead);
        _scene.RunUntil(ClipNames.HighFiveLoop);
    }

    private void ClapAndHoldUpAgain()
    {
        PutCursorAt(Pads);
        _scene.RunUntil(ClipNames.HighFiveHit);
        _scene.RunUntil(ClipNames.HighFiveLoop);
    }

    private int Claps()
    {
        return _scene.Started.Count(clip => clip == ClipNames.HighFiveHit);
    }

    private void PutCursorAt(SpritePoint inHisFrame)
    {
        Coordinates cursor = OnScreen(inHisFrame);
        _scene.Cursor.X = cursor.X;
        _scene.Cursor.Y = cursor.Y;
    }

    private Coordinates OnScreen(SpritePoint inHisFrame)
    {
        return _scene.Position + new Coordinates(
            FetchScene.Window.ToScreen(_scene.Turning.Facing.InFrame(inHisFrame.X)),
            FetchScene.Window.ToScreen(inHisFrame.Y));
    }
}

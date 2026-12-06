using Core.Animation;
using Core.Ground;
using Core.Pet;
using Core.Settings;

using Microsoft.Extensions.Time.Testing;

namespace Tests.Pet;

public class DragTests
{
    private static readonly SpaceWithoutTaskbar WorkArea = new(0, 0, 1920, 1032);
    private static readonly DogWindowDimensions Window = new(192, 192);
    private static readonly SpritePoint Scruff = new(47, 28);
    private const int HangingBottomRow = 95;
    private const int ScruffX = 47 * 2;
    private const int MirroredScruffX = (95 - 47) * 2;
    private const int ScruffY = 28 * 2;

    private readonly FakeTimeProvider _time = new();
    private readonly Turning _turning = new(new RondaSettings());
    private readonly Drag _drag;

    public DragTests()
    {
        _drag = new Drag(_turning, _time, new RondaSettings());
    }

    private Coordinates Follow(int cursorX, int cursorY)
    {
        return _drag.Follow(new Coordinates(cursorX, cursorY), WorkArea, Window, Scruff, HangingBottomRow);
    }

    private void GrabAt(int cursorX, int cursorY, int windowX, int windowY)
    {
        _drag.Grab(new Coordinates(cursorX, cursorY), new Coordinates(windowX, windowY), Scruff, Window);
    }

    [Fact]
    public void IsNotActiveUntilGrabbed()
    {
        Assert.False(_drag.IsActive);
    }

    [Fact]
    public void IsActiveAfterGrabAndNotAfterRelease()
    {
        GrabAt(500, 500, 400, 400);
        Assert.True(_drag.IsActive);

        _drag.Release();
        Assert.False(_drag.IsActive);
    }

    [Fact]
    public void DoesNotJumpWhenGrabbed()
    {
        GrabAt(500, 500, 400, 400);

        Assert.Equal(new Coordinates(400, 400), Follow(500, 500));
    }

    [Fact]
    public void IsPartWayIntoTheHandAfterTheFadeTime()
    {
        GrabAt(500, 500, 400, 400);

        _time.Advance(TimeSpan.FromMilliseconds(300));

        Assert.Equal(new Coordinates(404, 428), Follow(500, 500));
    }

    [Fact]
    public void EndsUpHangingFromHisScruff()
    {
        GrabAt(500, 500, 400, 400);

        _time.Advance(TimeSpan.FromSeconds(2));

        Assert.Equal(new Coordinates(500 - ScruffX, 500 - ScruffY), Follow(500, 500));
    }

    [Fact]
    public void KeepsHisScruffUnderTheCursor()
    {
        GrabAt(500, 500, 400, 400);
        _time.Advance(TimeSpan.FromSeconds(5));

        Assert.Equal(new Coordinates(300 - ScruffX, 350 - ScruffY), Follow(300, 350));
    }

    [Fact]
    public void TurnsWhileDragged()
    {
        GrabAt(500, 500, 400, 400);

        Follow(508, 500);

        Assert.Equal(Facing.Right, _turning.Facing);
    }

    [Fact]
    public void KeepsHisScruffUnderTheCursorWhenHeTurns()
    {
        GrabAt(500, 500, 400, 400);
        _time.Advance(TimeSpan.FromSeconds(5));

        Assert.Equal(new Coordinates(508 - MirroredScruffX, 500 - ScruffY), Follow(508, 500));
    }

    [Fact]
    public void HangsFromTheSameSpotAtAnyDisplayScaling()
    {
        DogWindowDimensions windowAt150Percent = new(288, 288);
        _drag.Grab(new Coordinates(500, 500), new Coordinates(400, 400), Scruff, windowAt150Percent);
        _time.Advance(TimeSpan.FromSeconds(5));

        Coordinates position = _drag.Follow(new Coordinates(500, 500), WorkArea, windowAt150Percent, Scruff, HangingBottomRow);

        Assert.Equal(new Coordinates(500 - (47 * 3), 500 - (28 * 3)), position);
    }

    [Fact]
    public void StopsWithTheGivenRowOnTheGround()
    {
        GrabAt(500, 500, 400, 400);
        _time.Advance(TimeSpan.FromSeconds(5));

        Assert.Equal(new Coordinates(500 - ScruffX, 1032 - (HangingBottomRow * 2)), Follow(500, 1060));
    }

    [Fact]
    public void FollowsTheCursorAgainAfterComingBackUp()
    {
        GrabAt(500, 500, 400, 400);
        _time.Advance(TimeSpan.FromSeconds(5));
        Follow(500, 1060);

        Assert.Equal(new Coordinates(500 - ScruffX, 700 - ScruffY), Follow(500, 700));
    }

    [Fact]
    public void KeepsFacingAfterTheDropAndTheNextGrab()
    {
        GrabAt(100, 100, 50, 50);
        Follow(110, 100);

        _drag.Release();
        Assert.Equal(Facing.Right, _turning.Facing);

        GrabAt(400, 100, 350, 50);
        Assert.Equal(Facing.Right, _turning.Facing);
    }
}

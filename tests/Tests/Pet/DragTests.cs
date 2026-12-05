using Core.Ground;
using Core.Pet;
using Core.Settings;

namespace Tests.Pet;

public class DragTests
{
    private static readonly SpaceWithoutTaskbar WorkArea = new(0, 0, 1920, 1032);
    private static readonly DogWindowDimensions WindowSize = new(192, 192);
    private const int ScruffX = 42 * 2;
    private const int MirroredScruffX = (95 - 42) * 2;
    private const int ScruffY = 23 * 2;
    private const int LowestHangingTop = 1032 - (95 * 2);

    private readonly Turning _turning = new(new RondaSettings());
    private readonly Drag _drag;

    public DragTests()
    {
        _drag = new Drag(_turning);
    }

    [Fact]
    public void IsNotActiveUntilGrabbed()
    {
        Assert.False(_drag.IsActive);
    }

    [Fact]
    public void IsActiveAfterGrabAndNotAfterRelease()
    {
        _drag.Grab(new Coordinates(500, 500));
        Assert.True(_drag.IsActive);

        _drag.Release();
        Assert.False(_drag.IsActive);
    }

    [Fact]
    public void HangsFromHisScruff()
    {
        _drag.Grab(new Coordinates(500, 500));

        Coordinates position = _drag.Follow(new Coordinates(500, 500), WorkArea, WindowSize);

        Assert.Equal(new Coordinates(500 - ScruffX, 500 - ScruffY), position);
    }

    [Fact]
    public void KeepsHisScruffUnderTheCursor()
    {
        _drag.Grab(new Coordinates(500, 500));

        Coordinates position = _drag.Follow(new Coordinates(300, 400), WorkArea, WindowSize);

        Assert.Equal(new Coordinates(300 - ScruffX, 400 - ScruffY), position);
    }

    [Fact]
    public void TurnsWhileDragged()
    {
        _drag.Grab(new Coordinates(500, 500));

        _drag.Follow(new Coordinates(508, 500), WorkArea, WindowSize);

        Assert.Equal(Facing.Right, _turning.Facing);
    }

    [Fact]
    public void KeepsHisScruffUnderTheCursorWhenHeTurns()
    {
        _drag.Grab(new Coordinates(500, 500));

        Coordinates position = _drag.Follow(new Coordinates(508, 500), WorkArea, WindowSize);

        Assert.Equal(new Coordinates(508 - MirroredScruffX, 500 - ScruffY), position);
    }

    [Fact]
    public void HangsFromTheSameSpotAtAnyDisplayScaling()
    {
        _drag.Grab(new Coordinates(500, 500));

        Coordinates position = _drag.Follow(new Coordinates(500, 500), WorkArea, new DogWindowDimensions(288, 288));

        Assert.Equal(new Coordinates(500 - (42 * 3), 500 - (23 * 3)), position);
    }

    [Fact]
    public void StopsWithHisLowestPixelOnTheGround()
    {
        _drag.Grab(new Coordinates(500, 500));

        Coordinates position = _drag.Follow(new Coordinates(500, 1060), WorkArea, WindowSize);

        Assert.Equal(new Coordinates(500 - ScruffX, LowestHangingTop), position);
    }

    [Fact]
    public void FollowsTheCursorAgainAfterComingBackUp()
    {
        _drag.Grab(new Coordinates(500, 500));
        _drag.Follow(new Coordinates(500, 1060), WorkArea, WindowSize);

        Coordinates position = _drag.Follow(new Coordinates(500, 700), WorkArea, WindowSize);

        Assert.Equal(new Coordinates(500 - ScruffX, 700 - ScruffY), position);
    }

    [Fact]
    public void KeepsFacingAfterTheDropAndTheNextGrab()
    {
        _drag.Grab(new Coordinates(100, 100));
        _drag.Follow(new Coordinates(110, 100), WorkArea, WindowSize);

        _drag.Release();
        Assert.Equal(Facing.Right, _turning.Facing);

        _drag.Grab(new Coordinates(400, 100));
        Assert.Equal(Facing.Right, _turning.Facing);
    }
}

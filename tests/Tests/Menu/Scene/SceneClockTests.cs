using Core.Animation;
using Core.BoneFetch;
using Core.DragAndDrop;
using Core.Ground;
using Core.Menu;
using Core.Menu.Scene;
using Core.Pet;
using Core.Settings;

using Microsoft.Extensions.Time.Testing;

namespace Tests.Menu.Scene;

public class SceneClockTests
{
    private static readonly ClipCatalog Clips = new(new Dictionary<string, ClipInfo>
    {
        [ClipNames.IdleLoop] = new(4),
    });

    private readonly FakeTimeProvider _time = new();
    private readonly FakeSystemAnimations _animations = new();
    private readonly PetMenu _menu;
    private readonly SceneClock _clock;

    public SceneClockTests()
    {
        RondaSettings settings = new();
        PetStateMachine pet = new();
        ClipPlayer player = new(Clips, settings, new Random(1));
        GrabAndDrop grabAndDrop = new(pet, new Drag(new Turning(settings), _time, settings), new Fall(_time, settings), player, Clips, new BoneSpot(player, Clips, new Turning(settings), settings), new Core.Rope.RopeSpot(player, Clips, new Turning(settings), settings), new Core.Duck.DuckSpot(player, Clips, new Turning(settings), settings), _time, settings);
        _menu = new PetMenu(grabAndDrop, pet, settings);
        _clock = new SceneClock(_menu, _animations, _time);
    }

    [Fact]
    public void CountsTheSecondsSinceTheMenuOpened()
    {
        _time.Advance(TimeSpan.FromSeconds(30));
        _menu.Open();
        Assert.True(_clock.IsMoving);
        Assert.Equal(0, _clock.Seconds);

        _time.Advance(TimeSpan.FromSeconds(1.6));
        Assert.Equal(1.6, _clock.Seconds, 9);
    }

    [Fact]
    public void StopsWhenTheMenuStartsToPopOut()
    {
        _menu.Open();
        _time.Advance(TimeSpan.FromSeconds(2));
        _menu.Close();
        _time.Advance(TimeSpan.FromSeconds(5));

        Assert.False(_clock.IsMoving);
        Assert.Equal(2, _clock.Seconds, 9);
    }

    [Fact]
    public void StartsAgainFromZeroWhenTheMenuOpensAgain()
    {
        _menu.Open();
        _time.Advance(TimeSpan.FromSeconds(7));
        _menu.Close();
        _time.Advance(TimeSpan.FromSeconds(1));
        _menu.Open();

        Assert.Equal(0, _clock.Seconds);
        _time.Advance(TimeSpan.FromSeconds(0.5));
        Assert.Equal(0.5, _clock.Seconds, 9);
    }

    [Fact]
    public void StandsStillAtZeroWhenWindowsAnimationsAreOff()
    {
        _animations.AreOn = false;
        _menu.Open();
        _time.Advance(TimeSpan.FromSeconds(10));

        Assert.False(_clock.IsMoving);
        Assert.Equal(0, _clock.Seconds);
    }

    [Fact]
    public void TellsWhenItStartsAndStops()
    {
        int changes = 0;
        _clock.Changed += () => changes++;

        _menu.Open();
        _menu.Close();

        Assert.Equal(2, changes);
    }
}

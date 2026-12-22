using Core.Animation;
using Core.DragAndDrop;
using Core.Ground;
using Core.Hiding;
using Core.Menu;
using Core.Pet;
using Core.Settings;

using Microsoft.Extensions.Time.Testing;

using Tests.Sound;

namespace Tests.Hiding;

public class FullscreenHidingTests
{
    private static readonly ClipCatalog Clips = new(new Dictionary<string, ClipInfo>
    {
        [ClipNames.IdleLoop] = new(4),
    });

    private readonly FakeForegroundApp _foreground = new();
    private readonly PetStateMachine _pet = new();
    private readonly PetMenu _menu;
    private readonly FullscreenHiding _hiding;

    public FullscreenHidingTests()
    {
        RondaSettings settings = new();
        FakeTimeProvider time = new();
        ClipPlayer player = new(Clips, settings, new Random(1));
        GrabAndDrop grabAndDrop = new(_pet, new Drag(new Turning(settings), time, settings), new Fall(time, settings), player, Clips, time, settings);
        _menu = new PetMenu(grabAndDrop, _pet, settings);
        _hiding = new FullscreenHiding(_foreground, _pet, _menu);
    }

    [Fact]
    public void ShowsWhenNothingIsFullscreen()
    {
        _hiding.Check();

        Assert.False(_hiding.IsHidden);
    }

    [Fact]
    public void HidesWhileAFullscreenAppIsInFrontAndComesBackAfter()
    {
        _foreground.IsFullscreen = true;
        _hiding.Check();
        Assert.True(_hiding.IsHidden);

        _foreground.IsFullscreen = false;
        _hiding.Check();
        Assert.False(_hiding.IsHidden);
    }

    [Fact]
    public void TellsOnlyWhenItChanges()
    {
        int changes = 0;
        _hiding.Changed += () => changes++;

        _hiding.Check();
        _foreground.IsFullscreen = true;
        _hiding.Check();
        _hiding.Check();
        _foreground.IsFullscreen = false;
        _hiding.Check();
        _hiding.Check();

        Assert.Equal(2, changes);
    }

    [Fact]
    public void ClosesHisMenuAtOnceWhenHiding()
    {
        _menu.Open();

        _foreground.IsFullscreen = true;
        _hiding.Check();

        Assert.False(_menu.IsOpen);
        Assert.True(_menu.IsHidden);
    }

    [Fact]
    public void StaysWhileHeld()
    {
        _pet.Handle(PetEvent.DragStarted);
        _foreground.IsFullscreen = true;

        _hiding.Check();
        Assert.False(_hiding.IsHidden);

        _pet.Handle(PetEvent.Dropped);
        _hiding.Check();
        Assert.True(_hiding.IsHidden);
    }
}
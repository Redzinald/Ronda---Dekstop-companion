using Core.Clothes;
using Core.Settings;

using Tests.Menu.Scene;
using Tests.Pet;

namespace Tests.Clothes;

public class ClothesBrowserTests
{
    private readonly FakeSystemAnimations _animations = new();
    private readonly ClothesBrowser _browser;

    public ClothesBrowserTests()
    {
        RondaSettings settings = new() { StartingClothes = Enum.GetValues<ClothesPiece>().ToHashSet() };
        _browser = new ClothesBrowser(new Wardrobe(new FakePetMemoryStore(), settings), _animations, settings);
    }

    [Fact]
    public void StartsOnHisHead()
    {
        Assert.Equal(ClothesPart.Head, _browser.Part);
        Assert.Equal(4, _browser.Pieces.Count);
        Assert.Empty(_browser.Costumes);
    }

    [Fact]
    public void ShowsEitherAPartOrTheCostumes()
    {
        _browser.ShowCostumes();
        Assert.True(_browser.ShowsCostumes);
        Assert.Empty(_browser.Pieces);
        Assert.Equal(6, _browser.Costumes.Count);

        _browser.Show(ClothesPart.Paws);
        Assert.False(_browser.ShowsCostumes);
        Assert.Empty(_browser.Costumes);
        Assert.Equal(2, _browser.Pieces.Count);
    }

    [Fact]
    public void PagesToTheEndAndBack()
    {
        _browser.Show(ClothesPart.Body);
        Assert.False(_browser.CanShowEarlier);

        _browser.ShowMore();
        Assert.Equal(348, _browser.Shift);
        Assert.True(_browser.CanShowMore);

        _browser.ShowMore();
        Assert.Equal(_browser.Row.MaxShift, _browser.Shift);
        Assert.False(_browser.CanShowMore);

        _browser.ShowEarlier();
        _browser.ShowEarlier();
        Assert.Equal(0, _browser.Shift);
    }

    [Fact]
    public void AnotherPartStartsAtTheFirstPiece()
    {
        _browser.Show(ClothesPart.Body);
        _browser.ShowMore();

        _browser.ShowCostumes();

        Assert.Equal(0, _browser.Shift);
    }

    [Fact]
    public void DoesNotSlideWithWindowsAnimationsOff()
    {
        Assert.Equal(TimeSpan.FromSeconds(0.25), _browser.SlideTime);

        _animations.AreOn = false;

        Assert.Equal(TimeSpan.Zero, _browser.SlideTime);
    }
}

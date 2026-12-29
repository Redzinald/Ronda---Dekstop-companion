using Core.Rulebook;
using Core.Settings;
using Core.Sound;

using Microsoft.Extensions.Time.Testing;

namespace Tests.Rulebook;

public class BookShowTests
{
    private readonly FakeTimeProvider _time = new();
    private readonly RondaSettings _settings = new();
    private readonly BookShow _show;
    private readonly List<(BookPart Part, int Frame, BookSound Sound)> _heard = [];

    public BookShowTests()
    {
        _show = new BookShow(_settings, _time, new Random(1));
        _show.Sounded += sound => _heard.Add((_show.Look!.Part, _show.Look.Frame, sound));
    }

    private void Tick()
    {
        _time.Advance(_settings.TickInterval);
        _ = _show.Advance();
    }

    private List<(BookPart Part, int Frames)> PartsUntilStill()
    {
        List<BookPart> seen = [_show.Look!.Part];
        while (_show.IsMoving)
        {
            Tick();
            if (_show.Look is { } look)
            {
                seen.Add(look.Part);
            }
        }

        return [.. seen.GroupBy(part => part).Select(group => (group.Key, group.Count()))];
    }

    private void OpenAndRead(int page = 0)
    {
        _show.Open();
        _show.PicturesAreReady();
        _ = PartsUntilStill();
        if (page > 0)
        {
            _show.Do(BookCommand.GoTo(page));
            _ = PartsUntilStill();
        }

        _heard.Clear();
    }

    [Fact]
    public void DropsThenOpensOnTheContents()
    {
        _show.Open();
        _show.PicturesAreReady();

        Assert.Equal([(BookPart.Press, 5), (BookPart.Drop, 34), (BookPart.Open, 31), (BookPart.Reading, 1)], PartsUntilStill());
        Assert.Equal(0, _show.Look!.Page);
    }

    [Fact]
    public void WaitsForItsPicturesBeforeItDrops()
    {
        _show.Open();
        for (int i = 0; i < 100; i++)
        {
            Tick();
        }

        Assert.Equal(BookPart.Press, _show.Look!.Part);
        _show.PicturesAreReady();
        Tick();
        Assert.Equal(BookPart.Drop, _show.Look!.Part);
    }

    [Fact]
    public void OnlyOneBookAtATime()
    {
        int opened = 0;
        _show.Opened += () => opened++;
        OpenAndRead(page: 3);

        _show.Open();

        Assert.Equal(1, opened);
        Assert.Equal(3, _show.Look!.Page);
    }

    [Fact]
    public void ClosingShutsItThenItIsEatenAndGone()
    {
        OpenAndRead();
        _show.Do(BookCommand.Close);

        List<(BookPart Part, int Frames)> parts = PartsUntilStill();

        Assert.Equal([BookPart.Close, BookPart.Eaten], parts.Select(each => each.Part));
        Assert.Equal(28, parts[0].Frames);
        Assert.False(_show.IsOpen);
        Assert.Null(_show.Look);
    }

    [Fact]
    public void NextOnTheLastPageClosesIt()
    {
        OpenAndRead(page: 8);
        _show.Do(BookCommand.Next);
        _ = PartsUntilStill();
        Assert.Equal(9, _show.Look!.Page);

        _show.Do(BookCommand.Next);
        Assert.Equal(BookPart.Close, _show.Look!.Part);
    }

    [Fact]
    public void PreviousOnTheContentsDoesNothing()
    {
        OpenAndRead();
        _show.Do(BookCommand.Previous);
        Assert.False(_show.IsMoving);
    }

    [Fact]
    public void AClickDuringATurnIsRememberedAndTheLastOneCounts()
    {
        OpenAndRead();
        _show.Do(BookCommand.Next);
        Tick();
        _show.Do(BookCommand.GoTo(7));
        _show.Do(BookCommand.Next);
        Assert.Equal(0, _show.Look!.Page);

        _ = PartsUntilStill();

        Assert.Equal(2, _show.Look!.Page);
    }

    [Fact]
    public void AClickBeforeItIsOpenIsForgotten()
    {
        _show.Open();
        _show.PicturesAreReady();
        _show.Do(BookCommand.Next);
        _ = PartsUntilStill();
        Assert.Equal(0, _show.Look!.Page);
    }

    [Theory]
    [InlineData(0, 1, new[] { 0, 1 }, 15)]
    [InlineData(1, 3, new[] { 1, 2, 3 }, 19)]
    [InlineData(1, 8, new[] { 1, 3, 6, 8 }, 23)]
    [InlineData(8, 0, new[] { 8, 5, 3, 0 }, 23)]
    public void AJumpTurnsAtMostThreePages(int from, int to, int[] spreads, int frames)
    {
        OpenAndRead(from);
        _show.Do(BookCommand.GoTo(to));

        Assert.Equal(spreads, _show.Look!.Spreads);
        Assert.Equal((BookPart.Turn, frames), PartsUntilStill()[0]);
        Assert.Equal(to, _show.Look!.Page);
        Assert.Equal(spreads.Length - 1, _heard.Count);
        Assert.All(_heard.Index(), each => Assert.Equal(each.Index * 4, each.Item.Frame));
        Assert.All(_heard, each => Assert.Equal(new BookSound(SoundNames.BookPage, spreads.Length > 2 ? 0.75 : 1), each.Sound));
    }

    [Fact]
    public void TwelveBitesPlayTwelveSoundsInOrderEachOnItsBite()
    {
        OpenAndRead();
        _show.Do(BookCommand.Close);
        _ = PartsUntilStill();

        List<(BookPart Part, int Frame, BookSound Sound)> bites = [.. _heard.Where(each => each.Sound.Sound == SoundNames.BookBite)];
        Assert.Equal(Enumerable.Range(0, 12).Select(i => (int?)i), bites.Select(each => each.Sound.Version));
        Assert.Equal([14, 24, 33, 42, 51, 60, 70, 82, 91, 100, 108, 117], bites.Select(each => each.Frame));
    }

    [Fact]
    public void TheOpeningAndClosingThumpsLandOnTheirFrameWhicheverVersionPlays()
    {
        for (int i = 0; i < 2; i++)
        {
            _heard.Clear();
            _show.Open();
            _show.PicturesAreReady();
            _ = PartsUntilStill();
            _show.Do(BookCommand.Close);
            _ = PartsUntilStill();

            AssertLandsOn(20, SoundNames.BookOpen, _settings.BookOpenRunUps);
            AssertLandsOn(22, SoundNames.BookClose, _settings.BookCloseRunUps);
        }
    }

    [Fact]
    public void AfterAHiccupItCatchesUpAFewFramesAtMost()
    {
        OpenAndRead();
        _show.Do(BookCommand.Next);
        _time.Advance(TimeSpan.FromSeconds(10));
        _ = _show.Advance();
        Assert.Equal(6, _show.Look!.Frame);
    }

    private void AssertLandsOn(int frame, string name, IReadOnlyList<TimeSpan> runUps)
    {
        (BookPart _, int startedOn, BookSound sound) = Assert.Single(_heard, each => each.Sound.Sound == name);
        double lands = startedOn + (runUps[sound.Version!.Value] / _settings.TickInterval);
        Assert.InRange(lands, frame - 0.6, frame + 0.6);
    }
}

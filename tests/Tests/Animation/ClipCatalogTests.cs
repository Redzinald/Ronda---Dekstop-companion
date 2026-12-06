using System.Text.Json;

using Core.Animation;
using Core.Settings;

namespace Tests.Animation;

public class ClipCatalogTests
{
    private static readonly string RealFile = Path.Combine(AppContext.BaseDirectory, "Animation", "ronda_anim.json");

    [Fact]
    public void ReadsHowManyFramesEachClipHas()
    {
        ClipCatalog clips = ClipCatalog.Parse("""{ "clips": { "wag": { "frames": 3, "loop": true }, "nap": { "frames": 7, "loop": false } } }""");

        Assert.Equal(3, clips.FramesOf("wag"));
        Assert.Equal(7, clips.FramesOf("nap"));
    }

    [Fact]
    public void ReadsEachFramesScruffAndLowestRow()
    {
        ClipCatalog clips = ClipCatalog.Parse("""{ "clips": { "hang": { "frames": 2, "loop": true, "anchor": [[47.0, 28.0], [45.5, 30.0]], "lowestRow": [94, 93] } } }""");

        Assert.Equal(new SpritePoint(45.5, 30.0), clips.AnchorOf("hang", 1));
        Assert.Equal(93, clips.LowestRowOf("hang", 1));
    }

    [Fact]
    public void HasNoScruffOrLowestRowForClipsWithoutThem()
    {
        ClipCatalog clips = ClipCatalog.Parse("""{ "clips": { "wag": { "frames": 3, "loop": true } } }""");

        Assert.Null(clips.AnchorOf("wag", 0));
        Assert.Null(clips.LowestRowOf("wag", 0));
    }

    [Fact]
    public void ReadsTheRealAnimationFile()
    {
        ClipCatalog clips = ClipCatalog.Parse(File.ReadAllText(RealFile));

        Assert.Equal(12, clips.FramesOf(ClipNames.IdleLoop));
        Assert.Equal(8, clips.FramesOf(ClipNames.DraggedLoop));
        Assert.Equal(9, clips.FramesOf(ClipNames.Land));
        Assert.Equal(new SpritePoint(45.8, 37.6), clips.AnchorOf(ClipNames.PickUp, 0));
        Assert.Equal(new SpritePoint(47.0, 28.0), clips.AnchorOf(ClipNames.DraggedLoop, 0));
        Assert.Equal(94, clips.LowestRowOf(ClipNames.DraggedLoop, 0));
        foreach (string fidget in new RondaSettings().FidgetWeights.Keys)
        {
            Assert.True(clips.FramesOf(fidget) > 0, fidget);
        }
    }

    [Fact]
    public void HasEveryClipTheAppPlays()
    {
        ClipCatalog clips = ClipCatalog.Parse(File.ReadAllText(RealFile));

        string[] names = [ClipNames.IdleLoop, ClipNames.IdleBlink, ClipNames.PickUp, ClipNames.DraggedLoop, ClipNames.DraggedBlink, ClipNames.Regrab, ClipNames.FallStart, ClipNames.FallLoop, ClipNames.Land];
        foreach (string name in names)
        {
            Assert.True(clips.FramesOf(name) > 0, name);
        }
    }

    [Fact]
    public void StandsOnTheSameRowAsTheRealFile()
    {
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(RealFile));

        Assert.Equal(SpriteFacts.StandingBottomRow, document.RootElement.GetProperty("groundY").GetInt32() + 1);
    }
}

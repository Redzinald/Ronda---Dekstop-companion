using Core.Animation;
using Core.Pet;
using Core.Settings;
using Core.WindowGrab;

using Tests.Play;

namespace Tests.WindowGrab;

public class WindowInTeethTests
{
    private const nint Id = 7;
    private static readonly AppWindow Window = new(Id, 600, 300, 1200, 700);

    private static readonly ClipCatalog Clips = ClipCatalog.Parse("""
        { "clips": {
            "slow": { "frames": 3, "fps": 16, "teethX": [10, 10, 10], "teethY": [40, 40, 40] },
            "fast": { "frames": 5, "fps": 32, "teethX": [10, 10, 10, 10, 10], "teethY": [40, 40, 40, 40, 40] }
        } }
        """);

    [Fact]
    public void TheGapFadesAsFastOnAThirtyTwoFpsClip()
    {
        List<Coordinates> slow = PlacesOn("slow");
        List<Coordinates> fast = PlacesOn("fast");

        Assert.NotEqual(slow[0], slow[1]);
        Assert.InRange(fast[2].X - slow[1].X, -1, 1);
        Assert.InRange(fast[4].X - slow[2].X, -1, 1);
    }

    private static List<Coordinates> PlacesOn(string clip)
    {
        FakeAppWindows windows = new();
        windows.FrontToBack.Add(Window);
        WindowInTeeth teeth = new(windows, Clips, new RondaSettings());
        teeth.Aim(Window, new WindowBite(Facing.Left, false, false), FetchScene.WorkArea);

        return [.. Enumerable.Range(0, Clips.FramesOf(clip)).Select(frame =>
        {
            Assert.True(teeth.TryFollow(clip, frame, new Coordinates(500, FetchScene.StandingTop), FetchScene.Window));
            AppWindow now = windows.Find(Id)!;
            return new Coordinates(now.Left, now.Top);
        })];
    }
}

using Core.Animation;
using Core.Pet;

namespace Core.Tricks;

public record WallFlipPlan(Facing Wall, int AwayLoops, double AwayStretch, int RunUpLoops)
{
    public bool RunsAwayFirst => AwayLoops > 0;

    public IReadOnlyList<string> Clips =>
    [
        .. RunsAwayFirst ? [.. Run(AwayLoops), ClipNames.StopRun] : Array.Empty<string>(),
        .. Run(RunUpLoops),
        ClipNames.TrickFlip,
    ];

    private static IEnumerable<string> Run(int loops)
    {
        return Enumerable.Repeat(ClipNames.RunLoop, loops).Prepend(ClipNames.StartRun);
    }
}

using Core.Animation;
using Core.Pet;

namespace Core.Tricks;

public record WallFlipPlan(Facing Wall, int AwayLoops, double AwayStretch, int RunUpLoops)
{
    public bool RunsAwayFirst => AwayLoops > 0;

    public IReadOnlyList<string> RunClips =>
    [
        .. RunsAwayFirst ? [.. Run(AwayLoops), ClipNames.StopRun] : Array.Empty<string>(),
        .. Run(RunUpLoops),
    ];

    private static IEnumerable<string> Run(int loops)
    {
        return Enumerable.Repeat(ClipNames.RunLoop, loops).Prepend(ClipNames.StartRun);
    }
}

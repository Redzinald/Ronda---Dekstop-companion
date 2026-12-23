namespace Core.Animation;

public static class PuppyClips
{
    private const int LoopFrames = 24;

    public static IReadOnlyDictionary<string, ClipInfo> All { get; } = new Dictionary<string, ClipInfo>
    {
        [ClipNames.PuppyIdleLoop] = new(LoopFrames),
        [ClipNames.PuppyTiredLoop] = new(LoopFrames),
    };
}

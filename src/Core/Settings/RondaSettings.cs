namespace Core.Settings;

public record RondaSettings
{
    public double Gravity { get; init; } = 1500;

    public TimeSpan CursorCheckInterval { get; init; } = TimeSpan.FromMilliseconds(30);

    public int PixelDiffOnDragTurn { get; init; } = 4;

    public TimeSpan FrameInterval { get; init; } = TimeSpan.FromMilliseconds(125);

    public TimeSpan BlinkEveryMin { get; init; } = TimeSpan.FromSeconds(3);

    public TimeSpan BlinkEveryMax { get; init; } = TimeSpan.FromSeconds(6);

    public TimeSpan FidgetEveryMin { get; init; } = TimeSpan.FromSeconds(8);

    public TimeSpan FidgetEveryMax { get; init; } = TimeSpan.FromSeconds(20);

    public IReadOnlyDictionary<string, int> FidgetWeights { get; init; } = new Dictionary<string, int>
    {
        ["ear_flick"] = 3,
        ["glance"] = 3,
        ["head_tilt"] = 2,
        ["sniff"] = 2,
        ["yawn"] = 1,
    };

    public TimeSpan GrabOffsetFade { get; init; } = TimeSpan.FromMilliseconds(300);

    public int DraggedBlinkEverySwingsMin { get; init; } = 3;

    public int DraggedBlinkEverySwingsMax { get; init; } = 6;

    public double SoundVolume { get; init; } = 0.5;

    public double SoundPitchJitter { get; init; } = 0.05;

    public TimeSpan WhineAfterHeld { get; init; } = TimeSpan.FromSeconds(6);

    public IReadOnlyDictionary<string, TimeSpan> SoundCooldowns { get; init; } = new Dictionary<string, TimeSpan>
    {
        ["yip"] = TimeSpan.FromSeconds(2.5),
        ["bark"] = TimeSpan.FromSeconds(1.5),
        ["happy_bark"] = TimeSpan.FromSeconds(1.5),
        ["boof"] = TimeSpan.FromSeconds(3),
        ["whine"] = TimeSpan.FromSeconds(10),
        ["hm"] = TimeSpan.FromSeconds(6),
        ["sniff"] = TimeSpan.FromSeconds(3),
        ["yawn"] = TimeSpan.FromSeconds(8),
        ["sigh"] = TimeSpan.FromSeconds(8),
        ["growl"] = TimeSpan.FromSeconds(4),
        ["squeak"] = TimeSpan.FromSeconds(0.4),
        ["whoosh"] = TimeSpan.FromSeconds(0.5),
        ["land"] = TimeSpan.FromSeconds(0.5),
    };
}

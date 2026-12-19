namespace Core.Menu.Scene;

public record SceneSettings
{
    public TimeSpan RedrawInterval { get; init; } = TimeSpan.FromSeconds(1.0 / 30);

    public int ShownEnergy { get; init; } = 70;

    public TimeSpan SunTrip { get; init; } = TimeSpan.FromSeconds(48);

    public TimeSpan SunStartsAt { get; init; } = TimeSpan.FromSeconds(15);

    public IReadOnlyList<SunStop> SunStops { get; init; } =
    [
        new(0, -96, 104),
        new(4, -60, 60),
        new(8, -28, 32),
        new(10, 56, -16),
        new(12, 136, -38),
        new(19, 180, -42),
        new(27, 230, -44),
        new(35, 284, -40),
        new(39, 320, -26),
        new(43, 350, 12),
        new(46, 368, 48),
        new(48, 380, 88),
    ];

    public double SunFps { get; init; } = 4;

    public int SunFrames { get; init; } = 16;

    public double SwayFps { get; init; } = 8;

    public int SwayFrames { get; init; } = 24;

    public IReadOnlyList<StarLayer> StarLayers { get; init; } =
    [
        new(TimeSpan.FromSeconds(5.3), TimeSpan.Zero),
        new(TimeSpan.FromSeconds(7.1), TimeSpan.FromSeconds(2)),
        new(TimeSpan.FromSeconds(4.4), TimeSpan.FromSeconds(1)),
    ];

    public IReadOnlyList<StarFlare> StarFlares { get; init; } =
    [
        new(0.40, 1),
        new(0.43, 2),
        new(0.46, 3),
        new(0.49, 4),
        new(0.52, 1),
        new(0.55, 5),
        new(0.58, 1),
        new(0.62, 0),
    ];

    public IReadOnlyList<FallingStarPath> FallingStars { get; init; } =
    [
        new(
            First: TimeSpan.FromSeconds(1.2),
            Period: TimeSpan.FromSeconds(9),
            Start: new(240, 60),
            Move: new(-312, 60),
            MoveTime: TimeSpan.FromSeconds(0.9),
            Steps: 24,
            FullyVisibleUntil: TimeSpan.FromSeconds(0.54),
            GoneAt: TimeSpan.FromSeconds(0.9)),
        new(
            First: TimeSpan.FromSeconds(5.5),
            Period: TimeSpan.FromSeconds(14),
            Start: new(372, -18),
            Move: new(-96, 18),
            MoveTime: TimeSpan.FromSeconds(0.84),
            Steps: 12,
            FullyVisibleUntil: TimeSpan.FromSeconds(0.84),
            GoneAt: TimeSpan.FromSeconds(1.4)),
    ];

    public double FallingStarFadeInShare { get; init; } = 0.01;

    public IReadOnlyList<FireflyGlow> Fireflies { get; init; } =
    [
        new(TimeSpan.FromSeconds(3.6), TimeSpan.Zero, StartsDark: true),
        new(TimeSpan.FromSeconds(2.7), TimeSpan.FromSeconds(1.3), StartsDark: false),
    ];

    public double FirefliesDimmest { get; init; } = 0.15;
}

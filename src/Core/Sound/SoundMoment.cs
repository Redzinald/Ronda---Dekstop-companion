namespace Core.Sound;

public record SoundMoment
{
    public bool WaitsQuietly { get; init; }

    public bool StepsAreHeard { get; init; }

    public bool HasReachedYou { get; init; }

    public bool GivesPresent { get; init; }

    public double BiteLoudness { get; init; } = 1;
}

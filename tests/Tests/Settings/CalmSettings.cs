using Core.Settings;

namespace Tests.Settings;

public static class CalmSettings
{
    private static readonly TimeSpan Never = TimeSpan.FromHours(1);

    public static readonly RondaSettings NoBlinksOrFidgets = new()
    {
        BlinkEveryMin = Never,
        BlinkEveryMax = Never,
        FidgetEveryMin = Never,
        FidgetEveryMax = Never,
    };

    public static RondaSettings WhereHe(this RondaSettings settings, bool learns)
    {
        double chance = learns ? 100 : 0;
        return settings with { TeachChanceMin = chance, TeachChanceMax = chance };
    }
}

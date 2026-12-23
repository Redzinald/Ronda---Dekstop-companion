using System.Globalization;

using Core.Menu.Scene;
using Core.Stats;

namespace App.Extensions;

public static class StatsTextExtensions
{
    public static string ToDayText(this DateOnly day) => day.ToString("d MMM", CultureInfo.InvariantCulture);

    public static string ToAgeText(this DogStats stats) => stats.IsGrown ? "Grown up" : "Puppy";

    public static string ToGrowingText(this DogStats stats) => stats switch
    {
        { IsGrown: true } => $"since {stats.GrownOn.ToDayText()}",
        { DaysUntilGrown: 1 } => "1 day until he’s\u00A0grown",
        _ => $"{stats.DaysUntilGrown} days until he’s\u00A0grown",
    };

    public static string ToFoodText(this DogStats stats) => $"Hungry {(stats.IsHungry ? "since" : "at")} {stats.HungryAt.ToClockText()}";

    public static string ToEnergyText(this MeterLevel energy) => energy switch
    {
        MeterLevel.High => "Ready to play",
        MeterLevel.Middle => "Getting tired",
        _ => "Needs a nap",
    };

    public static string ToMoodText(this DogStats stats, MeterLevel mood) =>
        mood == MeterLevel.High ? $"Petted at {stats.PettedAt.ToClockText()}" : "Wants to be petted";

    public static string ToBondText(this DogStats stats) => $"Day {stats.DaysTogether} together";

    private static string ToClockText(this TimeOnly at) => at.ToString("HH:mm", CultureInfo.InvariantCulture);
}

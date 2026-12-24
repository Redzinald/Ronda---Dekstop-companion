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
        { CameGrown: true } => $"here since {stats.CameOn.ToDayText()}",
        { IsGrown: true } => $"since {stats.GrownOn.ToDayText()}",
        { DaysUntilGrown: 1 } => "1 day until he’s\u00A0grown",
        _ => $"{stats.DaysUntilGrown} days until he’s\u00A0grown",
    };

    public static string ToFoodText(this DogStats stats) => stats.HungryAt is { } hungryAt
        ? $"Hungry {(stats.IsHungry ? "since" : "at")} {hungryAt.ToClockText()}"
        : "Hungry";

    public static string ToEnergyText(this DogStats stats, MeterLevel energy) => energy switch
    {
        _ when stats.AsleepUntil is { } until => $"Asleep until {until.ToClockText()}",
        MeterLevel.High => "Ready to play",
        MeterLevel.Middle => "Getting tired",
        _ => "Needs a nap",
    };

    public static string ToMoodText(this DogStats stats, MeterLevel mood) => mood switch
    {
        MeterLevel.High => stats.ToLastCareText(),
        MeterLevel.Middle => "Wants attention",
        _ => "Misses you",
    };

    public static string ToBondText(this DogStats stats) => $"Day {stats.DaysTogether} together";

    private static string ToLastCareText(this DogStats stats) => (stats.LastCare, stats.LastCareAt) switch
    {
        (Care.Petting, { } at) => $"Petted at {at.ToClockText()}",
        (Care.Meal, { } at) => $"Fed at {at.ToClockText()}",
        (Care.Catch, { } at) => $"Played at {at.ToClockText()}",
        (Care.Bone, { } at) => $"Bone taken at {at.ToClockText()}",
        (Care.Trick, { } at) => $"Did a trick at {at.ToClockText()}",
        _ => "Happy to be here",
    };

    private static string ToClockText(this TimeOnly at) => at.ToString("HH:mm", CultureInfo.InvariantCulture);
}

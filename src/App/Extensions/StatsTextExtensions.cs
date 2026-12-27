using System.Globalization;

using Core.Menu.Scene;
using Core.Settings;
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

    public static string ToFoodText(this DogStats stats, MeterLevel food) => stats.HungryAt switch
    {
        null => "Hungry",
        { } since when stats.IsHungry => $"Hungry since {since.ToClockText()}",
        _ when food == MeterLevel.Low => "Too hungry to play",
        { } at => $"Hungry at {at.ToClockText()}",
    };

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

    public static string ToFoodTip(this DogStats stats, MeterLevel food, RondaSettings settings) => $"Food {stats.Food}%. " + food switch
    {
        _ when stats.IsHungry => "He’s hungry: no play, tricks or bones until he eats, and he gets tired and sad faster.",
        MeterLevel.Low => "Too hungry for play, tricks and bones. Give him a meal or snacks.",
        _ => $"Catches and tricks use a little. Below {settings.FoodLowBelow}% he won’t play, do tricks or fetch bones.",
    };

    public static string ToEnergyTip(this DogStats stats, MeterLevel energy, RondaSettings settings) => $"Energy {stats.Energy}%. " + energy switch
    {
        _ when stats.AsleepUntil is not null => $"He’s worn out. Nothing wakes him until {settings.CrashSleepsUntil:0}%.",
        MeterLevel.Low => "Too tired for ball, tricks and bones. Press Rest.",
        _ => "Playing and a long day tire him. Sleep gives it back.",
    };

    public static string ToMoodTip(this DogStats stats, MeterLevel mood, RondaSettings settings) => $"Mood {stats.Mood}%. " + mood switch
    {
        MeterLevel.Low => "He misses you and brings no bones. Pet him, play or do tricks.",
        _ when stats.Mood > settings.MoodHighAbove => "He’s happy: he brings bones more often and your bond grows faster.",
        _ => "Pet him, play or do tricks. Mix them: the same thing again helps less. The happier he is, the more bones he brings.",
    };

    public static string ToBondTip(this DogStats stats, RondaSettings settings)
    {
        int? nextPresent = settings.PresentsAtBond.Where(bond => bond > stats.Bond).Select(bond => (int?)bond).Min();
        string present = nextPresent is { } bond ? $" Next present at {bond}%." : string.Empty;
        return $"Bond {stats.Bond}%. Do different things with him every day: feed, pet, play, tricks, take his bones.{present}";
    }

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

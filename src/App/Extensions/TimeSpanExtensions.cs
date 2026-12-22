namespace App.Extensions;

public static class TimeSpanExtensions
{
    public static string ToWaitText(this TimeSpan wait)
    {
        TimeSpan rounded = TimeSpan.FromMinutes(Math.Ceiling(wait.TotalMinutes));
        int hours = (int)rounded.TotalHours;
        return (hours, rounded.Minutes) switch
        {
            (0, int minutes) => $"{minutes} min",
            (_, 0) => $"{hours} h",
            (_, int minutes) => $"{hours} h {minutes} min",
        };
    }
}

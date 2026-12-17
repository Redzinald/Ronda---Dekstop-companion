using Avalonia.Styling;

using Core.Menu;

namespace App.Extensions;

public static class DayOrNightExtensions
{
    public static ThemeVariant ToThemeVariant(this DayOrNight look) => look == DayOrNight.Night ? ThemeVariant.Dark : ThemeVariant.Light;
}

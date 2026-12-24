using Core.Feeding;
using Core.Stats;

namespace Core.Menu;

public class MenuTiles(Meters meters, Hunger hunger)
{
    public TimeSpan NextMealIn => hunger.NextMealIn;

    public bool IsUp => !meters.IsCrashed;

    public bool CanPlay => IsUp && !meters.IsTired;

    public bool CanFeed => IsUp && hunger.IsMealDue;
}

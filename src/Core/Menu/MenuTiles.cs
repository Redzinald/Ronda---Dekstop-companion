using Core.Feeding;
using Core.Snacks;
using Core.Stats;

namespace Core.Menu;

public class MenuTiles(Meters meters, Hunger hunger, SnackStock snacks)
{
    public TimeSpan NextMealIn => hunger.NextMealIn;

    public bool IsUp => !meters.IsCrashed;

    public bool IsOutOfSnacks => snacks.IsEmpty;

    public bool CanSnack => IsUp && !IsOutOfSnacks;

    public bool CanDoTricks => IsUp && !meters.IsTired;

    public bool CanPlay => IsUp && meters.WantsToPlay;

    public bool IsTooHungryToPlay => CanDoTricks && meters.IsHungry;

    public bool CanFeed => IsUp && hunger.IsMealDue;
}

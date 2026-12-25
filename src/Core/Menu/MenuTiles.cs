using Core.Feeding;
using Core.Play;
using Core.Snacks;
using Core.Stats;

namespace Core.Menu;

public class MenuTiles(Meters meters, Hunger hunger, SnackStock snacks, ToyBox toys)
{
    public TimeSpan NextMealIn => hunger.NextMealIn;

    public bool IsUp => !meters.IsCrashed;

    public bool IsOutOfSnacks => snacks.IsEmpty;

    public bool CanSnack => IsUp && !IsOutOfSnacks;

    public bool CanDoTricks => IsUp && !meters.IsTired;

    public bool HasNoToy => toys.HasNone;

    public bool CanPlay => IsUp && meters.WantsToPlay && !HasNoToy;

    public bool IsTooHungryToPlay => CanDoTricks && meters.IsHungry;

    public bool CanFeed => IsUp && hunger.IsMealDue;
}

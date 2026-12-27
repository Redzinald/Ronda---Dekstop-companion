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

    public bool CanDoTricks => IsUp && meters.WantsToPlay;

    public bool HasNoToy => toys.HasNone;

    public bool CanPlay => CanDoTricks && !HasNoToy;

    public bool IsTooHungryToPlay => IsUp && !meters.IsTired && meters.IsTooHungryToPlay;

    public bool CanFeed => IsUp && hunger.IsMealDue;
}

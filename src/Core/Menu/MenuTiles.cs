using Core.Feeding;
using Core.Stats;

namespace Core.Menu;

public class MenuTiles(Meters meters, Hunger hunger)
{
    public TimeSpan FullFor => hunger.FullFor;

    public bool IsUp => !meters.IsCrashed;

    public bool CanPlay => IsUp && !meters.IsTired;

    public bool CanFeed => IsUp && !hunger.IsFull;
}

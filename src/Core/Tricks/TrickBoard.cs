using Core.Menu;
using Core.Shop;

namespace Core.Tricks;

public class TrickBoard
{
    private readonly KnownTricks _known;
    private readonly Performing _performing;
    private readonly Teaching _teaching;
    private readonly WallFlip _wallFlip;
    private readonly Bones _bones;
    private readonly MenuTiles _tiles;
    private readonly PetMenu _menu;

    public TrickBoard(KnownTricks known, Performing performing, Teaching teaching, WallFlip wallFlip, Bones bones, MenuTiles tiles, PetMenu menu)
    {
        _known = known;
        _performing = performing;
        _teaching = teaching;
        _wallFlip = wallFlip;
        _bones = bones;
        _tiles = tiles;
        _menu = menu;

        performing.Changed += () => Changed?.Invoke();
        teaching.Changed += () => Changed?.Invoke();
        wallFlip.Changed += () => Changed?.Invoke();
        bones.Changed += () => Changed?.Invoke();
    }

    public event Action? Changed;

    public bool IsTooHungry => _tiles.IsTooHungryToPlay;

    public bool IsTooTired => !_tiles.CanDoTricks && !IsTooHungry;

    public bool HasNoWallFor(Trick trick)
    {
        return trick == Trick.Backflip && !_wallFlip.HasFreeWall;
    }

    public TrickOffer OfferOf(Trick trick)
    {
        return trick switch
        {
            _ when trick == _teaching.Learning => TrickOffer.Learning,
            _ when trick == _teaching.Praised => TrickOffer.Praise,
            _ when _known.Knows(trick) => TrickOffer.Known,
            _ => MissingBonesFor(trick) == 0 ? TrickOffer.Teach : TrickOffer.CantAfford,
        };
    }

    public bool IsSecret(Trick trick)
    {
        return OfferOf(trick) is TrickOffer.Teach or TrickOffer.CantAfford or TrickOffer.Learning;
    }

    public int PriceOf(Trick trick)
    {
        return _teaching.PriceOf(trick);
    }

    public int TeachChancePercentOf(Trick trick)
    {
        return _teaching.ChancePercentOf(trick);
    }

    public int MissingBonesFor(Trick trick)
    {
        return Math.Max(0, PriceOf(trick) - _bones.Count);
    }

    public bool CanPress(Trick trick)
    {
        return _tiles.CanDoTricks && !HasNoWallFor(trick) && OfferOf(trick) switch
        {
            TrickOffer.Known => true,
            TrickOffer.Teach => _performing.CanAsk,
            _ => false,
        };
    }

    public void Press(Trick trick)
    {
        if (!CanPress(trick))
        {
            return;
        }

        if (!_known.Knows(trick))
        {
            _ = _teaching.TryTeach(trick);
            _menu.Close();
        }
        else if (_performing.CanAsk)
        {
            _performing.Request(trick);
            _menu.Close();
        }
    }
}

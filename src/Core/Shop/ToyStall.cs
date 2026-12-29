using Core.Menu;
using Core.Play;
using Core.Settings;

namespace Core.Shop;

public class ToyStall
{
    private readonly ToyBox _toys;
    private readonly Bones _bones;
    private readonly MenuNavigation _navigation;
    private readonly RondaSettings _settings;
    private bool _isShown;

    public ToyStall(ToyBox toys, Bones bones, MenuNavigation navigation, RondaSettings settings)
    {
        _toys = toys;
        _bones = bones;
        _navigation = navigation;
        _settings = settings;
        PickTheFirst();

        toys.Changed += () => Changed?.Invoke();
        bones.Changed += () => Changed?.Invoke();
        navigation.Changed += StartAgainWhenThePageShows;
    }

    public event Action? Changed;

    public IReadOnlyList<Toy> Toys => [.. _settings.ToyPrices.Keys.Where(toy => !_toys.Owns(toy)).OrderBy(PriceOf)];

    public Toy? Picked { get; private set; }

    public bool IsSoldOut => Picked is null;

    public Offer Offer
    {
        get
        {
            if (Picked is not { } toy || _toys.Owns(toy))
            {
                return Offer.Yours;
            }

            return MissingBones == 0 ? Offer.Buy : Offer.CantAfford;
        }
    }

    public int Price => Picked is { } toy && !_toys.Owns(toy) ? PriceOf(toy) : 0;

    public int MissingBones => Math.Max(0, Price - _bones.Count);

    public int PriceOf(Toy toy)
    {
        return _settings.ToyPrices[toy];
    }

    public void Pick(Toy toy)
    {
        if (toy != Picked && Toys.Contains(toy))
        {
            Picked = toy;
            Changed?.Invoke();
        }
    }

    public void Buy()
    {
        if (Picked is { } toy)
        {
            _toys.Buy(toy);
        }
    }

    private void StartAgainWhenThePageShows()
    {
        bool wasShown = _isShown;
        _isShown = _navigation.ShowsShopToys;
        if (_isShown && !wasShown)
        {
            PickTheFirst();
            Changed?.Invoke();
        }
    }

    private void PickTheFirst()
    {
        Picked = Toys is [var first, ..] ? first : null;
    }
}

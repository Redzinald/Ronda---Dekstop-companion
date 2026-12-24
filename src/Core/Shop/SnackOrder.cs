using Core.Menu;
using Core.Settings;
using Core.Snacks;

namespace Core.Shop;

public class SnackOrder
{
    private const int Least = 1;

    private readonly Bones _bones;
    private readonly SnackStock _stock;
    private readonly RondaSettings _settings;

    public SnackOrder(Bones bones, SnackStock stock, PetMenu menu, RondaSettings settings)
    {
        _bones = bones;
        _stock = stock;
        _settings = settings;

        bones.Changed += () => Changed?.Invoke();
        menu.Opened += () => ChangeTo(Least);
    }

    public event Action? Changed;

    public int Price { get; private set; } = Least;

    public int Snacks => Price * _settings.SnacksPerBone;

    public int MissingBones => Math.Max(0, Price - _bones.Count);

    public bool CanBuy => MissingBones == 0;

    public bool CanAskForMore => Price < Math.Min(_settings.SnackBonesMost, _bones.Count);

    public bool CanAskForLess => Price > Least;

    public void More()
    {
        if (CanAskForMore)
        {
            ChangeTo(Price + 1);
        }
    }

    public void Less()
    {
        if (CanAskForLess)
        {
            ChangeTo(Price - 1);
        }
    }

    public void Buy()
    {
        if (_bones.TrySpend(Price))
        {
            _stock.Add(Snacks);
        }
    }

    private void ChangeTo(int price)
    {
        Price = price;
        Changed?.Invoke();
    }
}

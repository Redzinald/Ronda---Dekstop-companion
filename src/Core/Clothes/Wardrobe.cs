using Core.Interfaces;
using Core.Pet;
using Core.Settings;

namespace Core.Clothes;

public class Wardrobe
{
    private readonly IPetMemoryStore _store;
    private readonly RondaSettings _settings;
    private readonly Dictionary<ClothesPiece, ClothesColour> _colours = [];
    private readonly HashSet<ClothesPiece> _bought;
    private List<ClothesItem> _worn;

    public Wardrobe(IPetMemoryStore store, RondaSettings settings)
    {
        _store = store;
        _settings = settings;
        PetMemory memory = store.Load();
        _bought = memory.Bought.ToHashSet();
        _worn = memory.Wears
            .Where(item => Owns(item.Piece) && ClothesCatalog.Of(item.Piece).Colours.Contains(item.Colour))
            .DistinctBy(item => PartOf(item.Piece))
            .ToList();
        RememberColours(_worn);
    }

    public event Action? Changed;

    public IReadOnlyList<ClothesItem> Worn => _worn;

    public bool WearsNothing => _worn.Count == 0;

    public bool Owns(ClothesPiece piece)
    {
        return _settings.StartingClothes.Contains(piece) || _bought.Contains(piece);
    }

    public bool Owns(Costume costume)
    {
        return costume.Pieces.All(Owns);
    }

    public IReadOnlyList<ClothesPiece> MissingFrom(IEnumerable<ClothesPiece> pieces)
    {
        return pieces.Where(piece => !Owns(piece)).ToList();
    }

    public int CountOwned(Costume costume)
    {
        return costume.Pieces.Count(Owns);
    }

    public void Receive(params IReadOnlyList<ClothesPiece> pieces)
    {
        IReadOnlyList<ClothesPiece> missing = MissingFrom(pieces);
        if (missing.Count > 0)
        {
            _bought.UnionWith(missing);
            _ = _store.Change(memory => memory with { Bought = [.. _bought] });
            Changed?.Invoke();
        }
    }

    public IReadOnlyList<ClothesInfo> OwnedFor(ClothesPart part)
    {
        return ClothesCatalog.Pieces.Where(info => info.Part == part && Owns(info.Piece)).OrderBy(info => _settings.ClothesPrices[info.Piece]).ToList();
    }

    public IReadOnlyList<Costume> OwnedCostumes()
    {
        return ClothesCatalog.Costumes.Where(Owns).OrderBy(costume => costume.Pieces.Sum(piece => _settings.ClothesPrices[piece])).ToList();
    }

    public ClothesItem? WornOn(ClothesPart part)
    {
        return _worn.FirstOrDefault(item => PartOf(item.Piece) == part);
    }

    public bool Wears(ClothesPiece piece)
    {
        return _worn.Any(item => item.Piece == piece);
    }

    public bool Wears(Costume costume)
    {
        return _worn.ToHashSet().SetEquals(costume.Items);
    }

    public ClothesColour ColourOf(ClothesPiece piece)
    {
        return _colours.GetValueOrDefault(piece, ClothesCatalog.Of(piece).Colours[0]);
    }

    public void PutOnOrTakeOff(ClothesPiece piece)
    {
        if (!Owns(piece))
        {
            return;
        }

        IEnumerable<ClothesItem> others = _worn.Where(item => PartOf(item.Piece) != PartOf(piece));
        Wear(Wears(piece) ? others : others.Append(new ClothesItem(piece, ColourOf(piece))));
    }

    public void PickColour(ClothesPiece piece, ClothesColour colour)
    {
        if (!ClothesCatalog.Of(piece).Colours.Contains(colour) || ColourOf(piece) == colour)
        {
            return;
        }

        _colours[piece] = colour;
        if (Wears(piece))
        {
            Wear(_worn.Select(item => item.Piece == piece ? item with { Colour = colour } : item));
        }
        else
        {
            Changed?.Invoke();
        }
    }

    public void PutOn(Costume costume)
    {
        if (Owns(costume) && !Wears(costume))
        {
            RememberColours(costume.Items);
            Wear(costume.Items);
        }
    }

    public void TakeAllOff()
    {
        if (!WearsNothing)
        {
            Wear([]);
        }
    }

    private void Wear(IEnumerable<ClothesItem> items)
    {
        _worn = items.ToList();
        _ = _store.Change(memory => memory with { Wears = _worn });
        Changed?.Invoke();
    }

    private void RememberColours(IEnumerable<ClothesItem> items)
    {
        foreach (ClothesItem item in items)
        {
            _colours[item.Piece] = item.Colour;
        }
    }

    private static ClothesPart PartOf(ClothesPiece piece)
    {
        return ClothesCatalog.Of(piece).Part;
    }
}

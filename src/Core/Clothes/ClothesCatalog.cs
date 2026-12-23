namespace Core.Clothes;

public static class ClothesCatalog
{
    public static IReadOnlyList<ClothesInfo> Pieces { get; } =
    [
        new(ClothesPiece.Beanie, ClothesPart.Head, [ClothesColour.Mustard, ClothesColour.Charcoal]),
        new(ClothesPiece.PropellerHat, ClothesPart.Head, [ClothesColour.Only]),
        new(ClothesPiece.PartyHat, ClothesPart.Head, [ClothesColour.Gold, ClothesColour.Silver]),
        new(ClothesPiece.Cone, ClothesPart.Head, [ClothesColour.Only]),
        new(ClothesPiece.Visor, ClothesPart.Face, [ClothesColour.Only]),
        new(ClothesPiece.NewYearGlasses, ClothesPart.Face, [ClothesColour.Gold, ClothesColour.Silver]),
        new(ClothesPiece.Scarf, ClothesPart.Neck, [ClothesColour.Mustard, ClothesColour.Charcoal]),
        new(ClothesPiece.Bandana, ClothesPart.Neck, [ClothesColour.Only]),
        new(ClothesPiece.Collar, ClothesPart.Neck, [ClothesColour.Only]),
        new(ClothesPiece.BowTie, ClothesPart.Neck, [ClothesColour.Burgundy, ClothesColour.Navy]),
        new(ClothesPiece.TuxedoBowTie, ClothesPart.Neck, [ClothesColour.Only]),
        new(ClothesPiece.PufferVest, ClothesPart.Body, [ClothesColour.Burgundy, ClothesColour.Green]),
        new(ClothesPiece.Raincoat, ClothesPart.Body, [ClothesColour.Olive, ClothesColour.Navy, ClothesColour.Yellow]),
        new(ClothesPiece.BomberJacket, ClothesPart.Body, [ClothesColour.Only]),
        new(ClothesPiece.HiVisVest, ClothesPart.Body, [ClothesColour.NeonYellow, ClothesColour.NeonOrange]),
        new(ClothesPiece.Harness, ClothesPart.Body, [ClothesColour.Olive, ClothesColour.Black]),
        new(ClothesPiece.HotDog, ClothesPart.Body, [ClothesColour.Only]),
        new(ClothesPiece.Box, ClothesPart.Body, [ClothesColour.Only]),
        new(ClothesPiece.TrailBoots, ClothesPart.Paws, [ClothesColour.Only]),
        new(ClothesPiece.RainBoots, ClothesPart.Paws, [ClothesColour.Only]),
    ];

    public static IReadOnlyList<Costume> Costumes { get; } =
    [
        new(CostumeName.WinterWalk, [new(ClothesPiece.Beanie, ClothesColour.Mustard), new(ClothesPiece.Scarf, ClothesColour.Mustard), new(ClothesPiece.PufferVest, ClothesColour.Green), new(ClothesPiece.TrailBoots)]),
        new(CostumeName.RainyDay, [new(ClothesPiece.Raincoat, ClothesColour.Yellow), new(ClothesPiece.RainBoots)]),
        new(CostumeName.NewYear, [new(ClothesPiece.PartyHat, ClothesColour.Gold), new(ClothesPiece.NewYearGlasses, ClothesColour.Gold), new(ClothesPiece.TuxedoBowTie)]),
        new(CostumeName.Cyber, [new(ClothesPiece.Visor), new(ClothesPiece.Harness, ClothesColour.Black), new(ClothesPiece.TrailBoots)]),
        new(CostumeName.Biker, [new(ClothesPiece.Bandana), new(ClothesPiece.BomberJacket)]),
        new(CostumeName.SnackTime, [new(ClothesPiece.PropellerHat), new(ClothesPiece.HotDog)]),
    ];

    public static ClothesInfo Of(ClothesPiece piece)
    {
        return Pieces.First(info => info.Piece == piece);
    }
}

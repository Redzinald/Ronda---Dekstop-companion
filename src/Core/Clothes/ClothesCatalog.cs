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
        new(ClothesPiece.CamoHelmet, ClothesPart.Head, [ClothesColour.Woodland, ClothesColour.Desert, ClothesColour.Arctic, ClothesColour.Navy]),
        new(ClothesPiece.Fedora, ClothesPart.Head, [ClothesColour.Black, ClothesColour.Cream, ClothesColour.Burgundy]),
        new(ClothesPiece.Plunger, ClothesPart.Head, [ClothesColour.Only]),
        new(ClothesPiece.SixSevenGlasses, ClothesPart.Face, [ClothesColour.Lime, ClothesColour.Cyan]),
        new(ClothesPiece.DogTags, ClothesPart.Neck, [ClothesColour.Steel, ClothesColour.Gold]),
        new(ClothesPiece.SilkTie, ClothesPart.Neck, [ClothesColour.Red, ClothesColour.Black, ClothesColour.Gold]),
        new(ClothesPiece.CamoJacket, ClothesPart.Body, [ClothesColour.Woodland, ClothesColour.Desert, ClothesColour.Arctic, ClothesColour.Navy]),
        new(ClothesPiece.PinstripeSuit, ClothesPart.Body, [ClothesColour.Black, ClothesColour.Cream, ClothesColour.Burgundy]),
        new(ClothesPiece.BananaPeel, ClothesPart.Body, [ClothesColour.Only]),
        new(ClothesPiece.CombatBoots, ClothesPart.Paws, [ClothesColour.Black, ClothesColour.Tan]),
        new(ClothesPiece.TwoToneShoes, ClothesPart.Paws, [ClothesColour.Black, ClothesColour.Brown]),
        new(ClothesPiece.SocksAndSlides, ClothesPart.Paws, [ClothesColour.Blue, ClothesColour.Pink]),
        new(ClothesPiece.MoonHelmet, ClothesPart.Head, [ClothesColour.Only]),
        new(ClothesPiece.MoonSuit, ClothesPart.Body, [ClothesColour.White, ClothesColour.Orange, ClothesColour.Navy]),
        new(ClothesPiece.ClassicSuit, ClothesPart.Body, [ClothesColour.Navy, ClothesColour.Charcoal, ClothesColour.Beige]),
        new(ClothesPiece.Tracksuit, ClothesPart.Body, [ClothesColour.Blue, ClothesColour.Black, ClothesColour.Red]),
        new(ClothesPiece.MoonBoots, ClothesPart.Paws, [ClothesColour.White, ClothesColour.Orange, ClothesColour.Navy]),
    ];

    public static IReadOnlyList<Costume> Costumes { get; } =
    [
        new(CostumeName.WinterWalk, [new(ClothesPiece.Beanie, ClothesColour.Mustard), new(ClothesPiece.Scarf, ClothesColour.Mustard), new(ClothesPiece.PufferVest, ClothesColour.Green), new(ClothesPiece.TrailBoots)]),
        new(CostumeName.RainyDay, [new(ClothesPiece.Raincoat, ClothesColour.Yellow), new(ClothesPiece.RainBoots)]),
        new(CostumeName.NewYear, [new(ClothesPiece.PartyHat, ClothesColour.Gold), new(ClothesPiece.NewYearGlasses, ClothesColour.Gold), new(ClothesPiece.TuxedoBowTie)]),
        new(CostumeName.Cyber, [new(ClothesPiece.Visor), new(ClothesPiece.Harness, ClothesColour.Black), new(ClothesPiece.TrailBoots)]),
        new(CostumeName.Biker, [new(ClothesPiece.Bandana), new(ClothesPiece.BomberJacket)]),
        new(CostumeName.SnackTime, [new(ClothesPiece.PropellerHat), new(ClothesPiece.HotDog)]),
        new(CostumeName.Military, [new(ClothesPiece.CamoHelmet, ClothesColour.Woodland), new(ClothesPiece.DogTags, ClothesColour.Steel), new(ClothesPiece.CamoJacket, ClothesColour.Woodland), new(ClothesPiece.CombatBoots, ClothesColour.Black)]),
        new(CostumeName.Mafia, [new(ClothesPiece.Fedora, ClothesColour.Black), new(ClothesPiece.SilkTie, ClothesColour.Red), new(ClothesPiece.PinstripeSuit, ClothesColour.Black), new(ClothesPiece.TwoToneShoes, ClothesColour.Black)]),
        new(CostumeName.Brainrot, [new(ClothesPiece.Plunger), new(ClothesPiece.SixSevenGlasses, ClothesColour.Lime), new(ClothesPiece.BananaPeel), new(ClothesPiece.SocksAndSlides, ClothesColour.Blue)]),
        new(CostumeName.Astronaut, [new(ClothesPiece.MoonHelmet), new(ClothesPiece.MoonSuit, ClothesColour.White), new(ClothesPiece.MoonBoots, ClothesColour.White)]),
    ];

    public static ClothesInfo Of(ClothesPiece piece)
    {
        return Pieces.First(info => info.Piece == piece);
    }
}

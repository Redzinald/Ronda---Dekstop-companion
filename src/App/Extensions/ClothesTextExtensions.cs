using Core.Clothes;

namespace App.Extensions;

public static class ClothesTextExtensions
{
    public static string ToText(this ClothesPart part) => part switch
    {
        ClothesPart.Head => "Head",
        ClothesPart.Face => "Face",
        ClothesPart.Neck => "Neck",
        ClothesPart.Body => "Body",
        ClothesPart.Paws => "Paws",
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, null),
    };

    public static string ToText(this ClothesPiece piece) => piece switch
    {
        ClothesPiece.Beanie => "Beanie",
        ClothesPiece.PropellerHat => "Propeller",
        ClothesPiece.PartyHat => "Party hat",
        ClothesPiece.Cone => "Cone",
        ClothesPiece.Visor => "Visor",
        ClothesPiece.NewYearGlasses => "2027",
        ClothesPiece.Scarf => "Scarf",
        ClothesPiece.Bandana => "Bandana",
        ClothesPiece.Collar => "Collar",
        ClothesPiece.BowTie => "Bow tie",
        ClothesPiece.TuxedoBowTie => "Tux bow",
        ClothesPiece.PufferVest => "Puffer vest",
        ClothesPiece.Raincoat => "Raincoat",
        ClothesPiece.BomberJacket => "Bomber",
        ClothesPiece.HiVisVest => "Hi-vis",
        ClothesPiece.Harness => "Harness",
        ClothesPiece.HotDog => "Hot dog",
        ClothesPiece.Box => "Box",
        ClothesPiece.TrailBoots => "Trail boots",
        ClothesPiece.RainBoots => "Rain boots",
        ClothesPiece.CamoHelmet => "Helmet",
        ClothesPiece.Fedora => "Fedora",
        ClothesPiece.Plunger => "Plunger",
        ClothesPiece.SixSevenGlasses => "6 7",
        ClothesPiece.DogTags => "Dog tags",
        ClothesPiece.SilkTie => "Silk tie",
        ClothesPiece.CamoJacket => "Camo jacket",
        ClothesPiece.PinstripeSuit => "Suit",
        ClothesPiece.BananaPeel => "Banana",
        ClothesPiece.CombatBoots => "Combat boots",
        ClothesPiece.TwoToneShoes => "Two-tone",
        ClothesPiece.SocksAndSlides => "Slides",
        ClothesPiece.MoonHelmet => "Moon helmet",
        ClothesPiece.MoonSuit => "Moon suit",
        ClothesPiece.ClassicSuit => "Classic suit",
        ClothesPiece.Tracksuit => "Tracksuit",
        ClothesPiece.MoonBoots => "Moon boots",
        _ => throw new ArgumentOutOfRangeException(nameof(piece), piece, null),
    };

    public static string ToTagText(this ClothesPiece piece) => piece switch
    {
        ClothesPiece.PufferVest => "Puffer",
        ClothesPiece.CamoJacket => "Camo",
        ClothesPiece.CombatBoots => "Combat",
        ClothesPiece.MoonHelmet => "Helmet",
        ClothesPiece.ClassicSuit => "Classic",
        _ => piece.ToText(),
    };

    public static string ToFullText(this ClothesPiece piece) => piece switch
    {
        ClothesPiece.Beanie => "Knit beanie",
        ClothesPiece.PropellerHat => "Propeller hat",
        ClothesPiece.NewYearGlasses => "2027 glasses",
        ClothesPiece.Scarf => "Knit scarf",
        ClothesPiece.TuxedoBowTie => "Tuxedo bow tie",
        ClothesPiece.BomberJacket => "Bomber jacket",
        ClothesPiece.HiVisVest => "Hi-vis vest",
        ClothesPiece.CamoHelmet => "Camo helmet",
        ClothesPiece.SixSevenGlasses => "6 7 glasses",
        ClothesPiece.PinstripeSuit => "Pinstripe suit",
        ClothesPiece.BananaPeel => "Banana peel",
        ClothesPiece.TwoToneShoes => "Two-tone shoes",
        ClothesPiece.SocksAndSlides => "Socks and slides",
        _ => piece.ToText(),
    };

    public static string ToText(this ClothesColour colour) => colour switch
    {
        ClothesColour.NeonYellow => "Neon yellow",
        ClothesColour.NeonOrange => "Neon orange",
        _ => colour.ToString(),
    };

    public static string ToText(this CostumeName costume) => costume switch
    {
        CostumeName.WinterWalk => "Winter walk",
        CostumeName.RainyDay => "Rainy day",
        CostumeName.NewYear => "New Year",
        CostumeName.Cyber => "Cyber",
        CostumeName.Biker => "Biker",
        CostumeName.SnackTime => "Snack time",
        CostumeName.Military => "Military",
        CostumeName.Mafia => "Mafia",
        CostumeName.Brainrot => "Brainrot",
        CostumeName.Astronaut => "Astronaut",
        _ => throw new ArgumentOutOfRangeException(nameof(costume), costume, null),
    };

    public static string ToOwnedText(this Costume costume, int owned)
    {
        int pieces = costume.Items.Count;
        if (owned == 0)
        {
            return $"{pieces} pieces";
        }

        return owned == pieces ? $"You have all {pieces} pieces" : $"You have {owned} of {pieces} pieces";
    }
}

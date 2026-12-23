using System.Text.Json;

namespace Core.Clothes;

/// <summary>
/// The clothes drawn over him (wear.json, made by ClaudeDrawItems/clothes): for every piece, clip and frame, which part
/// of the piece's picture goes where on him, and the colour swap that turns the picture into each of its colours.
/// A clip the clothes were not built for has no pieces: he shows without them until the clothes are rebuilt.
/// </summary>
public class ClothesOverlays
{
    private const int NoPicture = -1;
    private const int ValuesPerFrame = 3;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly IReadOnlyDictionary<int, int> NoSwap = new Dictionary<int, int>();

    private readonly Dictionary<ClothesPiece, Pictures> _facingLeft;
    private readonly Dictionary<ClothesPiece, Pictures> _facingRight;
    private readonly Dictionary<ClothesItem, IReadOnlyDictionary<int, int>> _swaps;

    private ClothesOverlays(Dictionary<ClothesPiece, Pictures> facingLeft, Dictionary<ClothesPiece, Pictures> facingRight, Dictionary<ClothesItem, IReadOnlyDictionary<int, int>> swaps)
    {
        _facingLeft = facingLeft;
        _facingRight = facingRight;
        _swaps = swaps;
    }

    /// <summary>Drawn over him in this order, after him: paws first, the head last.</summary>
    public static IReadOnlyList<ClothesPart> DrawOrder { get; } = [ClothesPart.Paws, ClothesPart.Body, ClothesPart.Neck, ClothesPart.Face, ClothesPart.Head];

    public bool Has(ClothesPiece piece)
    {
        return _facingLeft.ContainsKey(piece);
    }

    /// <summary>
    /// The piece on this frame, or null when nothing of it shows. Facing right the app mirrors him and the piece together;
    /// a piece with writing on it (the 2027 glasses) then has its own facing-right picture, drawn back to front, so the
    /// mirrored writing reads the right way.
    /// </summary>
    public ClothesOverlayPiece? PieceOf(ClothesPiece piece, string clip, int frame, bool facingRight)
    {
        if (!_facingLeft.TryGetValue(piece, out Pictures? pictures))
        {
            return null;
        }

        if (facingRight && _facingRight.TryGetValue(piece, out Pictures? right))
        {
            pictures = right;
        }

        if (!pictures.Clips.TryGetValue(clip, out int[]? values) || (frame + 1) * ValuesPerFrame > values.Length)
        {
            return null;
        }

        int at = frame * ValuesPerFrame;
        int picture = values[at];
        if (picture == NoPicture)
        {
            return null;
        }

        int[] rect = pictures.Rects[picture];
        return new ClothesOverlayPiece(pictures.File, rect[0], rect[1], rect[2], rect[3], values[at + 1], values[at + 2]);
    }

    /// <summary>The colours (0xRRGGBB) to replace in the piece's picture for this colour; empty for the colour it is drawn in.</summary>
    public IReadOnlyDictionary<int, int> ColourSwapOf(ClothesItem item)
    {
        return _swaps.GetValueOrDefault(item, NoSwap);
    }

    public static ClothesOverlays Parse(string json)
    {
        WearFile file = JsonSerializer.Deserialize<WearFile>(json, JsonOptions)!;
        Dictionary<ClothesPiece, Pictures> facingLeft = [];
        Dictionary<ClothesPiece, Pictures> facingRight = [];
        Dictionary<ClothesItem, IReadOnlyDictionary<int, int>> swaps = [];
        foreach (ItemJson item in file.Items)
        {
            if (!Enum.TryParse(item.Piece, out ClothesPiece piece))
            {
                continue;
            }

            facingLeft[piece] = new Pictures(item.File, item.Rects, item.Clips);
            if (item.Right is not null)
            {
                facingRight[piece] = new Pictures(item.Right.File, item.Right.Rects, item.Right.Clips);
            }

            foreach (ColourJson colour in item.Colours ?? [])
            {
                if (Enum.TryParse(colour.Colour, out ClothesColour name))
                {
                    swaps[new ClothesItem(piece, name)] = colour.Swap.ToDictionary(pair => pair[0], pair => pair[1]);
                }
            }
        }

        return new ClothesOverlays(facingLeft, facingRight, swaps);
    }

    private sealed record Pictures(string File, int[][] Rects, Dictionary<string, int[]> Clips);

    private sealed record WearFile(ItemJson[] Items);

    private sealed record ItemJson(string Piece, string File, int[][] Rects, Dictionary<string, int[]> Clips, ColourJson[]? Colours, PicturesJson? Right);

    private sealed record PicturesJson(string File, int[][] Rects, Dictionary<string, int[]> Clips);

    private sealed record ColourJson(string Colour, int[][] Swap);
}

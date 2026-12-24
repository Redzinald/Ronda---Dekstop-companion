using Avalonia.Media;
using Avalonia.Media.Imaging;

using App.Extensions;

using Core.Clothes;

namespace App.Services;

public class StallPictures
{
    private const int PieceWidth = 36;
    private const int SnacksWidth = 44;
    private const int PictureHeight = 37;

    private readonly Dictionary<ClothesPiece, IImage> _pieces = ClothesCatalog.Pieces
        .Zip(Cut("stall_pieces", PieceWidth))
        .ToDictionary(entry => entry.First.Piece, entry => entry.Second);

    private readonly List<IImage> _snacks = Cut("snack_amounts", SnacksWidth);

    public IImage Of(ClothesPiece piece)
    {
        return _pieces[piece];
    }

    public IImage OfSnacksFor(int bones)
    {
        return _snacks[bones - 1];
    }

    private static List<IImage> Cut(string file, int width)
    {
        Bitmap strip = AssetFiles.OpenBitmap($"Menu/{file}.png");
        int count = strip.PixelSize.Width / width;
        return [.. Enumerable.Range(0, count).Select(index => strip.FrameInRows(index, count, width, PictureHeight))];
    }
}

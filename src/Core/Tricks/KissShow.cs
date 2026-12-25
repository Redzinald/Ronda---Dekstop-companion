using System.Text.Json;

using Core.Animation;
using Core.Clothes;
using Core.Ground;
using Core.Pet;
using Core.Sound;

namespace Core.Tricks;

public class KissShow
{
    private const int NoPicture = -1;
    private const int ValuesPerFrame = 3;
    private const int ValuesPerHeart = 4;
    private const int PawsColumn = 51;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly KissFile _file;
    private readonly Dictionary<ClothesPiece, ItemJson> _items = [];

    private KissShow(KissFile file)
    {
        _file = file;
        foreach (ItemJson item in file.Items)
        {
            if (Enum.TryParse(item.Piece, out ClothesPiece piece))
            {
                _items[piece] = item;
            }
        }
    }

    public int Frames => _file.Frames;

    public IReadOnlyDictionary<string, ClipInfo> Clips => new Dictionary<string, ClipInfo>
    {
        [ClipNames.KissShow] = new(_file.DogFrames, Fps: _file.Fps),
    };

    public IReadOnlyDictionary<string, IReadOnlyList<SoundCue>> Cues => new Dictionary<string, IReadOnlyList<SoundCue>>
    {
        [ClipNames.KissShow] = [.. _file.Sounds.Where(cue => cue.Frame < _file.DogFrames)],
        [ClipNames.KissWag] = [.. _file.Sounds.Where(cue => cue.Frame >= _file.DogFrames).Select(cue => cue with { Frame = cue.Frame - _file.DogFrames })],
    };

    public static KissShow Parse(string json)
    {
        return new KissShow(JsonSerializer.Deserialize<KissFile>(json, JsonOptions)!);
    }

    public int? FrameOf(string clip, int clipFrame)
    {
        return clip switch
        {
            ClipNames.KissShow => clipFrame,
            ClipNames.KissWag when _file.DogFrames + clipFrame < Frames => _file.DogFrames + clipFrame,
            _ => null,
        };
    }

    public IReadOnlyList<KissPicture> PicturesFor(IReadOnlyList<ClothesItem> worn, Facing facing)
    {
        return
        [
            new(_file.Dog.File), new(_file.Tongue.File), new(_file.Glass.File), new(_file.Hearts.File),
            .. LayersOf(worn, facing).Select(each => new KissPicture(each.Layer.File, each.Item)),
        ];
    }

    /// <summary>What to draw on this frame, back to front, in screen pixels from the monitor's top left corner.</summary>
    public IReadOnlyList<KissDraw> DrawsAt(int frame, IReadOnlyList<ClothesItem> worn, KissPlace place)
    {
        KissCanvas cover = CoverOf(place.Monitor);
        KissCanvas near = RestOf(place).Toward(cover, _file.Near[frame]);
        List<KissDraw> draws = [];
        if (frame < _file.DogFrames)
        {
            int pixel = _file.Pixel[frame];
            List<(ClothesItem Item, LayerJson Layer)> clothes = LayersOf(worn, place.Facing);
            Add(_file.Dog, _file.Dog.Under, pixel, near);
            clothes.ForEach(each => Add(each.Layer, each.Layer.Under, pixel, near, each.Item));
            Add(_file.Dog, _file.Dog.Over, pixel, near);
            clothes.ForEach(each => Add(each.Layer, each.Layer.Over, pixel, near, each.Item));
            Add(_file.Tongue, _file.Tongue.Over, _file.GlassPixel, near);
        }

        Add(_file.Glass, _file.Glass.Over, _file.GlassPixel, cover);
        foreach (int[] heart in _file.Hearts.Over[frame].Chunk(ValuesPerHeart))
        {
            draws.Add(DrawOf(new KissPicture(_file.Hearts.File), _file.Hearts.Rects[heart[0]], heart[1], heart[2], heart[3], near, place.Facing));
        }

        return draws;

        void Add(LayerJson layer, int[]? values, int pixel, KissCanvas canvas, ClothesItem? item = null)
        {
            int at = frame * ValuesPerFrame;
            if (values is not null && values[at] != NoPicture)
            {
                draws.Add(DrawOf(new KissPicture(layer.File, item), layer.Rects[values[at]], pixel, values[at + 1] * pixel, values[at + 2] * pixel, canvas, place.Facing));
            }
        }
    }

    private KissDraw DrawOf(KissPicture picture, int[] source, int pixel, int x, int y, KissCanvas canvas, Facing facing)
    {
        int width = source[2] * pixel;
        int height = source[3] * pixel;
        int left = facing == Facing.Right ? _file.Canvas[0] - x - width : x;
        return new KissDraw(
            picture,
            source[0],
            source[1],
            source[2],
            source[3],
            canvas.Left + (left * canvas.Scale),
            canvas.Top + (y * canvas.Scale),
            width * canvas.Scale,
            height * canvas.Scale,
            facing == Facing.Right);
    }

    private KissCanvas CoverOf(MonitorBounds monitor)
    {
        double width = monitor.Right - monitor.Left;
        double height = monitor.Bottom - monitor.Top;
        double scale = Math.Max(width / _file.Canvas[0], height / _file.Canvas[1]);
        return new KissCanvas((width - (_file.Canvas[0] * scale)) / 2, (height - (_file.Canvas[1] * scale)) / 2, scale);
    }

    private KissCanvas RestOf(KissPlace place)
    {
        double scale = place.Window.Scale;
        double pawsX = place.Dog.X - place.Monitor.Left + (place.Facing.InFrame(PawsColumn) * scale);
        double groundY = place.Dog.Y - place.Monitor.Top + (SpriteFacts.StandingBottomRow * scale);
        return new KissCanvas(pawsX - (_file.Paws[0] * scale), groundY - (_file.Paws[1] * scale), scale);
    }

    private List<(ClothesItem Item, LayerJson Layer)> LayersOf(IReadOnlyList<ClothesItem> worn, Facing facing)
    {
        List<(ClothesItem, LayerJson)> layers = [];
        foreach (ClothesPart part in ClothesOverlays.DrawOrder)
        {
            ClothesItem? item = worn.FirstOrDefault(each => ClothesCatalog.Of(each.Piece).Part == part);
            if (item is not null && _items.TryGetValue(item.Piece, out ItemJson? pictures))
            {
                layers.Add((item, facing == Facing.Right && pictures.Right is { } right ? right : new LayerJson(pictures.File, pictures.Rects, pictures.Under, pictures.Over)));
            }
        }

        return layers;
    }

    private sealed record KissFile(double Fps, int[] Canvas, int[] Paws, int Frames, int DogFrames, double[] Near, int[] Pixel, int GlassPixel, LayerJson Dog, LayerJson Tongue, LayerJson Glass, HeartsJson Hearts, SoundCue[] Sounds, ItemJson[] Items);

    private sealed record LayerJson(string File, int[][] Rects, int[]? Under, int[] Over);

    private sealed record HeartsJson(string File, int[][] Rects, int[][] Over);

    private sealed record ItemJson(string Piece, string File, int[][] Rects, int[] Under, int[] Over, LayerJson? Right);
}

using System.Text.Json;

using Core.Menu;

namespace Core.Tricks;

public class SignShow
{
    public const int PixelsPerSpritePixel = 2;
    public const int EarthShades = 3;

    private const int RoomAtTheSides = 4;
    private const int EarthHeight = 16;
    private const int EarthSlice = 4;
    private const int EarthPastTheSign = 2;
    private const int EarthSwellsAfter = 9;
    private const int EarthWhileItDrops = 7;
    private const int EarthSinksFrom = 14;
    private const int HeapHeight = 13;
    private const int HeapPastThePost = 10;
    private const int HeapsSinkFrom = 13;
    private const int FirstPost = 5;
    private const int LastPostFromTheRight = 15;
    private const int HeaveAtLeast = 3;
    private const int HeIsShakenAfter = 5;
    private const int HeIsShakenHarderAfter = 18;
    private const int LandsAfterTheDrop = 11;
    private const int LandedAfterTheDrop = 16;
    private const int GoneAfterTheDrop = 31;
    private const double Gravity = 420;
    private const double NailFallsFrom = 113;
    private const double NailBouncesFor = 0.34;
    private const int LyingNail = 2;
    private const int NailPictures = 4;

    private static readonly int[] Tremble = [1, -1, 0, 1, -1];
    private static readonly int[] Hops = [0, 1, 0, 0, 1];
    private static readonly ClodsJson[] DropClods = [new(9, 125, 10, AllAlong: false), new(11, 90, 8, AllAlong: true)];
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly SignFile _file;

    private SignShow(SignFile file)
    {
        _file = file;
    }

    public TimeSpan Lead => TimeSpan.FromSeconds(_file.LeadFrames / _file.Fps);

    public int UpFrame => _file.ShakeFrames + _file.RiseY.Length;

    public int DropFrame => UpFrame + FramesIn(_file.StayMs);

    public int EndFrame => DropFrame + GoneAfterTheDrop;

    public static SignShow Parse(string json)
    {
        return new SignShow(JsonSerializer.Deserialize<SignFile>(json, JsonOptions)!);
    }

    public int ReactFrame(bool isLearned)
    {
        return isLearned ? RosetteFrame : UpFrame;
    }

    public int LeftFor(double middle, double screenWidth, bool isLearned)
    {
        int width = BoardOf(isLearned).Width;
        double farthest = Math.Max(RoomAtTheSides, screenWidth - width - RoomAtTheSides);
        return Round(Math.Clamp(middle - (width / 2.0), RoomAtTheSides, farthest));
    }

    public int HeightOf(bool isLearned)
    {
        return BoardOf(isLearned).Height - _file.RiseY.Min();
    }

    public IEnumerable<SignSound> SoundsAt(int frame, bool isLearned)
    {
        foreach (FrameSoundJson sound in _file.Sounds.Frames.Where(each => each.Frame == frame))
        {
            yield return new SignSound(sound.Sound, sound.Loudness);
        }

        foreach (TimedSoundJson sound in (isLearned ? _file.Sounds.LearnedMs : _file.Sounds.FailedMs).Where(each => UpFrame + FramesIn(each.Ms) == frame))
        {
            yield return new SignSound(sound.Sound, sound.Loudness);
        }

        if (frame == DropFrame)
        {
            yield return new SignSound(_file.Sounds.Drop);
        }
    }

    public int HopAt(SignMoment moment)
    {
        bool isFelt = IsShaking(moment) && (IsDropping(moment) || moment.Frame > HeIsShakenAfter);
        bool isHard = moment.Frame > HeIsShakenHarderAfter && moment.Frame < _file.ShakeFrames;
        return isFelt ? Hops[TrembleOf(moment) % Hops.Length] * (isHard ? 2 : 1) : 0;
    }

    /// <summary>What to draw, back to front, in half sprite pixels from the left top corner of a strip as high as <see cref="HeightOf"/> that stands on the floor.</summary>
    public SignLook LookAt(SignMoment moment)
    {
        List<SignDraw> draws = [];
        List<SignClod> clods = [];
        int left = moment.Left * PixelsPerSpritePixel;
        int floor = HeightOf(moment.IsLearned) * PixelsPerSpritePixel;
        int jerk = IsShaking(moment) ? Tremble[TrembleOf(moment) % Tremble.Length] * PixelsPerSpritePixel : 0;
        if (moment.Frame >= _file.ShakeFrames)
        {
            DrawTheSign(moment, left, floor, jerk, draws);
        }

        DrawTheEarth(moment, left, floor, jerk, draws);
        DrawTheHeaps(moment, left, floor, jerk, draws);
        if (!moment.IsCalm)
        {
            ThrowTheClods(moment, left, floor, clods);
        }

        return new SignLook(draws, clods, moment.Time);
    }

    private int RosetteFrame => UpFrame + FramesIn(_file.Learned.RosetteAfterMs);

    private int SlipFrame => UpFrame + FramesIn(_file.Failed.SlipAfterMs);

    private static int Round(double value)
    {
        return (int)Math.Floor(value + 0.5);
    }

    private void DrawTheSign(SignMoment moment, int left, int floor, int jerk, List<SignDraw> draws)
    {
        int sunk = IsDropping(moment)
            ? _file.DropY[Math.Min(SinceTheDrop(moment), _file.DropY.Length - 1)]
            : _file.RiseY[Math.Min(moment.Frame - _file.ShakeFrames, _file.RiseY.Length - 1)];
        int x = left + (IsHeaving(moment) ? jerk : 0);
        int y = floor + ((sunk - BoardOf(moment.IsLearned).Height) * PixelsPerSpritePixel);
        Add($"{ResultOf(moment)}{moment.Trick}{moment.Time}", [0, 0]);
        Add($"name{moment.Trick}{moment.Time}", _file.At.Name);
        double shownFor = MsSince(moment, moment.IsLearned ? RosetteFrame : SlipFrame);
        if (moment.IsLearned)
        {
            Add($"goodPhoto{moment.Trick}{moment.Time}", _file.At.Photo);
            if (shownFor >= 0)
            {
                int picture = Math.Min((int)(shownFor / _file.Learned.RosetteFrameMs), _file.Learned.Rosette.Length - 1);
                Add($"rosette{_file.Learned.Rosette[picture]}", _file.At.Rosette);
            }
        }
        else
        {
            int slipped = Math.Clamp((int)(shownFor / _file.Failed.SlipFrameMs), 0, _file.Failed.SlipDegrees.Length - 1);
            Add($"badPhoto{moment.Trick}{slipped}{moment.Time}", _file.At.Photo);
            if (shownFor >= 0)
            {
                draws.Add(NailAfter(shownFor / 1000, left, floor + (IsDropping(moment) ? sunk * PixelsPerSpritePixel : 0)));
            }
        }

        void Add(string picture, int[] at)
        {
            draws.Add(PictureAt(picture, x + at[0], y + at[1]));
        }
    }

    private SignDraw NailAfter(double seconds, int left, int floor)
    {
        double fallsFor = Math.Sqrt(2 * NailFallsFrom / Gravity);
        double fallen = Math.Min(seconds, fallsFor);
        double bounced = Math.Clamp(seconds - fallsFor, 0, NailBouncesFor);
        double height = seconds < fallsFor
            ? NailFallsFrom - (Gravity * fallen * fallen / 2)
            : Gravity / 2 * bounced * (NailBouncesFor - bounced);
        int picture = seconds > fallsFor + NailBouncesFor ? LyingNail : (int)(seconds * 14) % NailPictures;
        int x = left + (PixelsPerSpritePixel * Round(55 - (20 * (fallen + bounced))));
        return PictureAt($"nail{picture}", x, floor - 14 - (PixelsPerSpritePixel * Round(height)));
    }

    private void DrawTheEarth(SignMoment moment, int left, int floor, int jerk, List<SignDraw> draws)
    {
        int since = SinceTheDrop(moment);
        int sunk = IsDropping(moment)
            ? since > EarthSwellsAfter ? EarthWhileItDrops + (Math.Max(0, since - EarthSinksFrom) * 2) : EarthHeight
            : moment.Frame < _file.EarthY.Length ? _file.EarthY[moment.Frame] : EarthHeight;
        if (sunk >= EarthHeight)
        {
            return;
        }

        double shakes = !IsShaking(moment) ? 0 : moment.Frame < _file.ShakeFrames ? 1 + (moment.Frame / 18.0) : 1.6;
        int[] strip = _file.Pictures[$"earth{NameOf(moment)}{moment.Time}"];
        int slice = EarthSlice * PixelsPerSpritePixel;
        for (int x = 0; x < strip[2]; x += slice)
        {
            double jump = Math.Sin((x * 1.7) + (TrembleOf(moment) * 2.3)) * shakes;
            int hidden = Math.Clamp(Round(sunk + jump), 0, EarthHeight) * PixelsPerSpritePixel;
            int height = strip[3] - hidden;
            if (height > 0)
            {
                draws.Add(new SignDraw(strip[0] + x, strip[1], Math.Min(slice, strip[2] - x), height, left - (EarthPastTheSign * PixelsPerSpritePixel) + x + jerk, floor - height));
            }
        }
    }

    private void DrawTheHeaps(SignMoment moment, int left, int floor, int jerk, List<SignDraw> draws)
    {
        int sunk = IsDropping(moment)
            ? Math.Max(0, SinceTheDrop(moment) - HeapsSinkFrom) * 2
            : moment.Frame < _file.ShakeFrames ? HeapHeight : Math.Max(0, 9 - ((moment.Frame - _file.ShakeFrames) * 2));
        if (sunk >= HeapHeight)
        {
            return;
        }

        int y = floor + ((sunk - HeapHeight) * PixelsPerSpritePixel);
        int[] posts = PostsOf(moment);
        draws.Add(PictureAt($"heap{NameOf(moment)}Left{moment.Time}", HeapX(posts[0]) + jerk, y));
        draws.Add(PictureAt($"heap{NameOf(moment)}Right{moment.Time}", HeapX(posts[1]) - jerk, y));

        int HeapX(int post)
        {
            return left + ((post - HeapPastThePost) * PixelsPerSpritePixel);
        }
    }

    private void ThrowTheClods(SignMoment moment, int left, int floor, List<SignClod> clods)
    {
        ClodsJson[] bursts = IsDropping(moment) ? DropClods : _file.Clods;
        int frame = IsDropping(moment) ? SinceTheDrop(moment) : moment.Frame;
        int width = BoardOf(moment.IsLearned).Width;
        int[] posts = PostsOf(moment);
        for (int post = 0; post < posts.Length; post++)
        {
            for (int burst = 0; burst < bursts.Length; burst++)
            {
                for (int clod = 0; clod < bursts[burst].Count; clod++)
                {
                    Throw(bursts[burst], post, burst, clod);
                }
            }
        }

        void Throw(ClodsJson burst, int post, int index, int clod)
        {
            double chance = ((clod * 37) + (index * 53) + (post * 29)) % 60 / 60.0;
            double seconds = ((frame - burst.Frame) / _file.Fps) - (clod % 3 * 0.03);
            double height = (burst.Speed * (0.55 + (0.45 * chance)) * seconds) - (Gravity / 2 * seconds * seconds);
            if (seconds <= 0 || height <= 0)
            {
                return;
            }

            double aside = ((clod + index) % burst.Count) - ((burst.Count - 1) / 2.0);
            double from = burst.AllAlong
                ? ((post + ((clod + chance) / burst.Count)) * (width - 12) / 2) + 6
                : posts[post] + 5 + (aside * 1.2);
            double flown = aside * (9 + (burst.Speed / 12)) * seconds * (burst.AllAlong ? 0.6 : 1.6);
            clods.Add(new SignClod(
                left + (PixelsPerSpritePixel * Round(from + flown)),
                floor - (PixelsPerSpritePixel * Round(height)) - (burst.AllAlong ? 12 : 6),
                clod % 2 == 0 ? 2 : 4,
                clod % 3 == 0 ? 2 : 4,
                clod % EarthShades));
        }
    }

    private bool IsDropping(SignMoment moment)
    {
        return moment.Frame >= DropFrame;
    }

    private int SinceTheDrop(SignMoment moment)
    {
        return moment.Frame - DropFrame;
    }

    private bool IsHeaving(SignMoment moment)
    {
        int rise = moment.Frame - _file.ShakeFrames;
        return rise > 0 && rise < _file.RiseY.Length && Math.Abs(_file.RiseY[rise] - _file.RiseY[rise - 1]) >= HeaveAtLeast;
    }

    private bool IsShaking(SignMoment moment)
    {
        return !moment.IsCalm && (IsDropping(moment)
            ? SinceTheDrop(moment) is >= LandsAfterTheDrop and <= LandedAfterTheDrop
            : moment.Frame < _file.ShakeFrames || IsHeaving(moment));
    }

    private int TrembleOf(SignMoment moment)
    {
        return (IsDropping(moment) ? SinceTheDrop(moment) : moment.Frame) / 2;
    }

    private int[] PostsOf(SignMoment moment)
    {
        return [FirstPost, BoardOf(moment.IsLearned).Width - LastPostFromTheRight];
    }

    private SignDraw PictureAt(string name, int x, int y)
    {
        int[] source = _file.Pictures[name];
        return new SignDraw(source[0], source[1], source[2], source[3], x, y);
    }

    private BoardJson BoardOf(bool isLearned)
    {
        return isLearned ? _file.Learned : _file.Failed;
    }

    private int FramesIn(double ms)
    {
        return Round(ms * _file.Fps / 1000);
    }

    private double MsSince(SignMoment moment, int frame)
    {
        return (moment.Frame - frame) * 1000 / _file.Fps;
    }

    private static string ResultOf(SignMoment moment)
    {
        return moment.IsLearned ? "learned" : "failed";
    }

    private static string NameOf(SignMoment moment)
    {
        return moment.IsLearned ? "Learned" : "Failed";
    }

    private sealed record SignFile(double Fps, int LeadFrames, int ShakeFrames, int[] RiseY, int[] DropY, double StayMs, int[] EarthY, ClodsJson[] Clods, LearnedJson Learned, FailedJson Failed, SoundsJson Sounds, AtJson At, Dictionary<string, int[]> Pictures);

    private sealed record ClodsJson(int Frame, double Speed, int Count, bool AllAlong);

    private abstract record BoardJson(int Width, int Height);

    private sealed record LearnedJson(int Width, int Height, double RosetteAfterMs, double RosetteFrameMs, int[] Rosette) : BoardJson(Width, Height);

    private sealed record FailedJson(int Width, int Height, double SlipAfterMs, double SlipFrameMs, int[] SlipDegrees) : BoardJson(Width, Height);

    private sealed record SoundsJson(FrameSoundJson[] Frames, TimedSoundJson[] LearnedMs, TimedSoundJson[] FailedMs, string Drop);

    private sealed record FrameSoundJson(int Frame, string Sound, double Loudness = 1);

    private sealed record TimedSoundJson(double Ms, string Sound, double Loudness = 1);

    private sealed record AtJson(int[] Name, int[] Photo, int[] Rosette);
}

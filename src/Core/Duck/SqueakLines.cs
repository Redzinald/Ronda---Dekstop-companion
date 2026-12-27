using Core.Animation;
using Core.Pet;
using Core.Sound;

namespace Core.Duck;

public class SqueakLines
{
    private const int Lengths = 3;
    private const int Up = 0;
    private const int InFront = 1;
    private const int OnTheFloor = 2;
    private const double FloorFromRow = 75;

    private readonly ClipPlayer _player;
    private readonly ClipCatalog _clips;
    private readonly SqueakyDuck _duck;
    private readonly Turning _turning;
    private readonly TimeProvider _time;
    private long? _startedAt;
    private int _length;

    public SqueakLines(ClipPlayer player, ClipCatalog clips, SoundCatalog sounds, SqueakyDuck duck, Turning turning, TimeProvider time)
    {
        _player = player;
        _clips = clips;
        _duck = duck;
        _turning = turning;
        _time = time;
        player.FrameStarted += (clip, frame) => Show(sounds.CueAt(clip, frame)?.Sound);
        duck.Squeaked += squeak => Show(squeak.Sound);
    }

    public event Action? Started;

    public SqueakLook? Look
    {
        get
        {
            if (_startedAt is not { } startedAt || _duck.Place == DuckPlace.Away)
            {
                return null;
            }

            int column = (int)(_time.GetElapsedTime(startedAt).TotalSeconds * SpriteFacts.SqueakLinesFps);
            if (column >= SpriteFacts.SqueakLinesFrames)
            {
                return null;
            }

            SpritePoint? inFrame = _duck.IsInHisMouth ? _clips.DuckPointOf(_player.CurrentClip, _player.CurrentFrame) : null;
            int fan = inFrame is null ? Up : inFrame.Y < FloorFromRow ? InFront : OnTheFloor;
            bool isBehind = inFrame?.X > SpriteFacts.FrameSize / 2.0;
            return new SqueakLook(_duck.Center, column, (fan * Lengths) + _length, isBehind ? _turning.Facing.Opposite() : _turning.Facing);
        }
    }

    private void Show(string? sound)
    {
        int? length = sound switch
        {
            SoundNames.DuckSqueakSmall => 0,
            SoundNames.DuckSqueak or SoundNames.DuckSqueeze => 1,
            SoundNames.DuckSqueakLong => 2,
            _ => null,
        };
        if (length is null || _duck.Place == DuckPlace.Away)
        {
            return;
        }

        _length = length.Value;
        _startedAt = _time.GetTimestamp();
        Started?.Invoke();
    }
}

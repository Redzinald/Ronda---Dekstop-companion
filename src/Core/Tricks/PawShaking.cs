using Core.Animation;
using Core.Hiding;
using Core.Interfaces;
using Core.Pet;
using Core.Settings;

namespace Core.Tricks;

public class PawShaking
{
    private readonly ClipPlayer _player;
    private readonly ClipCatalog _clips;
    private readonly Turning _turning;
    private readonly IMouseCursor _mouse;
    private readonly FullscreenHiding _hiding;
    private readonly TimeProvider _time;
    private readonly RondaSettings _settings;
    private readonly Shake _shake;
    private PawStage _stage;
    private double _strip = TrickClips.PawLevel;
    private bool _isHandNear;
    private long _waitsSince;
    private long _followedAt;
    private Coordinates _cursor = new(0, 0);
    private Coordinates _pressedAt = new(0, 0);
    private Coordinates _dog = new(0, 0);
    private DogWindowDimensions _window = new(0, 0);

    public PawShaking(PetStateMachine pet, ClipPlayer player, ClipCatalog clips, Turning turning, IMouseCursor mouse, FullscreenHiding hiding, TimeProvider time, RondaSettings settings)
    {
        _player = player;
        _clips = clips;
        _turning = turning;
        _mouse = mouse;
        _hiding = hiding;
        _time = time;
        _settings = settings;
        _shake = new Shake(settings);

        player.FrameStarted += OfferOnceHisPawIsUp;
        player.Ticked += () => _ = Follow();
        pet.Entered += state =>
        {
            if (state == PetState.Dragged)
            {
                _stage = PawStage.None;
            }
        };
    }

    public event Action? Offered;

    public event Action? Taken;

    public bool IsGoingOn => _stage != PawStage.None;

    private Coordinates Paw
    {
        get
        {
            SpritePoint paw = _clips.PawPointOf(_player.CurrentClip, _player.CurrentFrame)!;
            return _dog + new Coordinates(_window.ToScreen(_turning.Facing.InFrame(paw.X)), _window.ToScreen(paw.Y));
        }
    }

    private HandLook? Hand => _stage switch
    {
        PawStage.Held => new HandLook(HoldsHisPaw: true, Paw, _turning.Facing),
        PawStage.Offering when _isHandNear => new HandLook(HoldsHisPaw: false, _cursor, _turning.Facing),
        _ => null,
    };

    public void Step(Coordinates dog, DogWindowDimensions window)
    {
        _dog = dog;
        _window = window;
        if (_player.CurrentClip == ClipNames.PawUp && _player.CurrentFrame == 0)
        {
            ReadCursor();
            _turning.Face(_cursor.X < _window.CenterOf(_dog).X ? Facing.Left : Facing.Right);
        }
    }

    public HandLook? Follow()
    {
        TimeSpan passed = _time.GetElapsedTime(_followedAt);
        _followedAt = _time.GetTimestamp();
        if (!TrickClips.IsPawOut(_player.CurrentClip))
        {
            _stage = PawStage.None;
        }

        if (!IsGoingOn)
        {
            return null;
        }

        ReadCursor();
        if (_hiding.IsHidden)
        {
            PutHisPawDown();
        }
        else if (_stage == PawStage.Offering)
        {
            WaitForAHand();
        }
        else if (_stage == PawStage.Held)
        {
            FollowTheHand(passed);
        }
        else
        {
            GoBack(passed);
        }

        return Hand;
    }

    public void Press()
    {
        ReadCursor();
        if (_stage != PawStage.Offering || DistanceToPaw() > _settings.PawReach)
        {
            return;
        }

        _stage = PawStage.Held;
        _pressedAt = _cursor;
        _followedAt = _time.GetTimestamp();
        _strip = TrickClips.PawLevel;
        _shake.StartFrom(_strip);
        _player.Play(TrickClips.PawHold(TrickClips.PawLevel), TrickClips.PawHold(TrickClips.PawLevel));
        Taken?.Invoke();
    }

    public void LetGo()
    {
        if (_stage == PawStage.Held)
        {
            _stage = PawStage.GoingBack;
        }
    }

    private void OfferOnceHisPawIsUp(string clip, int frame)
    {
        if (clip == ClipNames.PawOfferLoop && _stage == PawStage.None)
        {
            _stage = PawStage.Offering;
            _isHandNear = false;
            _waitsSince = _time.GetTimestamp();
            Offered?.Invoke();
        }
    }

    private void WaitForAHand()
    {
        _isHandNear = DistanceToPaw() <= _settings.PawHandNear;
        if (_isHandNear)
        {
            _waitsSince = _time.GetTimestamp();
        }
        else if (_player.CurrentFrame == 0 && _time.GetElapsedTime(_waitsSince) >= _settings.PawWaitFor)
        {
            PutHisPawDown();
        }
    }

    private void PutHisPawDown()
    {
        _stage = PawStage.None;
        _player.Play(ClipNames.PawDown, ClipNames.IdleLoop);
    }

    private void FollowTheHand(TimeSpan passed)
    {
        double wanted = Math.Clamp(TrickClips.PawLevel + ((_cursor.Y - _pressedAt.Y) / _window.Scale), 0, TrickClips.PawLowest);
        _shake.MoveTo(wanted);
        MovePawToward(wanted, _settings.PawFollowSpeed * passed.TotalSeconds);
        if (Math.Abs(_cursor.X - Paw.X) / _window.Scale > _settings.PawSlipsPast)
        {
            LetGo();
        }
    }

    private void GoBack(TimeSpan passed)
    {
        MovePawToward(TrickClips.PawLevel, _settings.PawBackSpeed * passed.TotalSeconds);
        if (_strip != TrickClips.PawLevel)
        {
            return;
        }

        _stage = PawStage.None;
        if (_shake.IsEnough)
        {
            _player.ReplaceNext([ClipNames.PawDown], ClipNames.IdleLoop);
        }
        else
        {
            _player.ReplaceNext([], ClipNames.PawOfferLoop);
        }
    }

    private void MovePawToward(double strip, double atMost)
    {
        _strip += Math.Clamp(strip - _strip, -atMost, atMost);
        string clip = TrickClips.PawHold((int)Math.Round(_strip));
        if (clip != _player.CurrentClip)
        {
            _player.SwapLoop(clip);
        }
    }

    private double DistanceToPaw()
    {
        (int x, int y) = _cursor - Paw;
        return double.Hypot(x, y) / _window.Scale;
    }

    private void ReadCursor()
    {
        _cursor = _mouse.GetPosition() ?? _cursor;
    }
}

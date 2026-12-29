using Core.Animation;
using Core.Chance;
using Core.Clothes;
using Core.DragAndDrop;
using Core.Ground;
using Core.Hiding;
using Core.Menu;
using Core.Pet;
using Core.Settings;
using Core.Sound;

namespace Core.NoGravity;

public class NoGravityTrip
{
    private const double MiddleColumn = 52;
    private const double MiddleRow = 57;
    private const double DriftsUpAt = 20;
    private const double DriftsAsideAt = 6;
    private const double UprightPull = 160;
    private const double UprightDrag = 24;
    private const double UprightWithin = 0.1;
    private const double UprightLoopsPerSecond = 1.2;
    private const double ThrowHeardFrom = 250;

    private static readonly IReadOnlyList<DustSpeck> NoDust = [];
    private static readonly Costume Astronaut = ClothesCatalog.Costumes.First(costume => costume.Name == CostumeName.Astronaut);

    private readonly PetStateMachine _pet;
    private readonly ClipPlayer _player;
    private readonly Turning _turning;
    private readonly Wardrobe _wardrobe;
    private readonly PetMenu _menu;
    private readonly FullscreenHiding _hiding;
    private readonly GrabAndDrop _grabAndDrop;
    private readonly Fall _fall;
    private readonly FloatClipCatalog _clips;
    private readonly FloatingBody _body;
    private readonly Flight _flight;
    private readonly ScruffSwing _swing;
    private readonly FloatEffects _effects;
    private readonly TimeProvider _time;
    private readonly RondaSettings _settings;
    private readonly Random _random;
    private Coordinates? _pressedAt;
    private long _pressedTime;
    private long _steppedAt;
    private double _tookOffFor;
    private double _liftedFrom;
    private double _phase;

    public NoGravityTrip(PetStateMachine pet, ClipPlayer player, Turning turning, Wardrobe wardrobe, PetMenu menu, FullscreenHiding hiding, GrabAndDrop grabAndDrop, Fall fall, FloatClipCatalog clips, FloatingBody body, Flight flight, ScruffSwing swing, FloatEffects effects, TimeProvider time, RondaSettings settings, Random random)
    {
        _pet = pet;
        _player = player;
        _turning = turning;
        _wardrobe = wardrobe;
        _menu = menu;
        _hiding = hiding;
        _grabAndDrop = grabAndDrop;
        _fall = fall;
        _clips = clips;
        _body = body;
        _flight = flight;
        _swing = swing;
        _effects = effects;
        _time = time;
        _settings = settings;
        _random = random;

        Clicks.WaitsForASecond = WearsTheCostume;
        Clicks.Double += Toggle;
        _player.Ticked += Clicks.Tick;
        _wardrobe.Changed += () =>
        {
            IsWanted &= WearsTheCostume;
            Clicks.WaitsForASecond = WearsTheCostume;
            Changed?.Invoke();
        };
        _hiding.Changed += () =>
        {
            if (_hiding.IsHidden)
            {
                TurnGravityOn();
            }
        };
    }

    public event Action? Changed;

    public event Action? Started;

    public bool WearsTheCostume => _wardrobe.Wears(Astronaut);

    public bool IsWanted { get; private set; }

    public bool ArePicturesReady { get; set; }

    public NoGravityStage Stage { get; private set; }

    public bool IsOn => Stage != NoGravityStage.Off;

    public bool IsPressed => _pressedAt is not null;

    public FloatPose Pose => _body.Pose;

    public Coordinates Middle => _body.Room.OnScreen(_body.X, _body.Y);

    public Coordinates DogPosition => Middle - new Coordinates(ToScreen(ColumnOfHisMiddle(_body.FacesRight)), ToScreen(MiddleRow));

    public IReadOnlyList<DustSpeck> DustAroundHim => _effects.Dust.Count == 0 ? NoDust : [.. _effects.Dust.Select(speck => speck with { X = speck.X - _body.X, Y = speck.Y - _body.Y })];

    private Clicks Clicks => _grabAndDrop.Clicks;

    public void Toggle()
    {
        if (IsWanted)
        {
            TurnGravityOn();
        }
        else if (WearsTheCostume && !_hiding.IsHidden)
        {
            IsWanted = true;
            Changed?.Invoke();
        }
    }

    public void StartIfDue(Coordinates dog, SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        if (!IsWanted || !ArePicturesReady || _pet.IsOffTheGround || _pet.IgnoresTouch || _grabAndDrop.IsPressed)
        {
            return;
        }

        FloatRoom room = new(workArea, window.Scale);
        bool facesRight = _turning.Facing == Facing.Right;
        double x = room.XOf(dog.X) + ColumnOfHisMiddle(facesRight);
        _liftedFrom = room.YOf(dog.Y) + MiddleRow;
        _body.StartIn(room, x, _liftedFrom, facesRight);
        _effects.Clear();
        _tookOffFor = 0;
        _steppedAt = _time.GetTimestamp();
        Stage = NoGravityStage.TakingOff;
        _pet.Handle(PetEvent.DragStarted);
        _pet.Handle(PetEvent.NoGravityStarted);
        _player.Play(ClipNames.FallLoop, ClipNames.FallLoop);
        TakeOff(0);
        _effects.Play(SoundNames.Yip, 0.25, 1.1);
        Started?.Invoke();
    }

    public void Press(Coordinates cursor)
    {
        if (IsOn && IsWanted)
        {
            _pressedAt = cursor;
            _pressedTime = _time.GetTimestamp();
            Clicks.Press();
        }
    }

    public void Release()
    {
        bool isClick = IsPressed && Stage != NoGravityStage.Held && _time.GetElapsedTime(_pressedTime) <= _settings.ClickMaxDuration;
        _pressedAt = null;
        if (Stage == NoGravityStage.Held)
        {
            LetGo();
        }

        Clicks.Release(isClick);
    }

    public void Step(Coordinates? cursor, SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        if (!IsOn)
        {
            return;
        }

        MoveTo(new FloatRoom(workArea, window.Scale));
        double seconds = Math.Min(_time.GetElapsedTime(_steppedAt).TotalSeconds, _settings.NoGravityLongestFrame.TotalSeconds);
        _steppedAt = _time.GetTimestamp();
        TurnUprightOnceUnwanted();
        if (cursor is not null && Stage is NoGravityStage.TakingOff or NoGravityStage.Floating && IsPulled(cursor!, window))
        {
            Grab(cursor!);
        }

        if (cursor is not null && Stage == NoGravityStage.Held)
        {
            _swing.MoveHand(seconds, _body.Room.XOf(cursor.X), _body.Room.YOf(cursor.Y));
        }

        double longest = 1 / _settings.NoGravityStepsPerSecond;
        while (seconds > 0 && IsOn)
        {
            double step = Math.Min(seconds, longest);
            StepOnce(step, cursor);
            _effects.Step(step);
            seconds -= step;
        }
    }

    public SheetPixel? PixelUnder(Coordinates cursor)
    {
        return IsOn
            ? _clips.PixelUnder(Pose, (cursor.X - Middle.X) / _body.Room.Scale, (cursor.Y - Middle.Y) / _body.Room.Scale)
            : null;
    }

    private void StepOnce(double seconds, Coordinates? cursor)
    {
        switch (Stage)
        {
            case NoGravityStage.TakingOff:
                TakeOff(seconds);
                break;
            case NoGravityStage.Floating:
                _flight.Step(seconds);
                break;
            case NoGravityStage.Held when cursor is not null:
                _swing.Step(seconds, _body.Room.XOf(cursor.X), _body.Room.YOf(cursor.Y));
                break;
            case NoGravityStage.TurningUpright:
                TurnUpright(seconds);
                break;
        }
    }

    private void MoveTo(FloatRoom room)
    {
        FloatRoom before = _body.Room;
        if (room != before)
        {
            _body.MoveTo(room);
            _swing.ChangeRoom(before, room);
            _effects.Clear();
        }
    }

    private void TakeOff(double seconds)
    {
        _tookOffFor += seconds;
        FloatClip clip = _clips.Of(FloatClipNames.Lift);
        double part = Math.Min(1, _tookOffFor / _settings.NoGravityLiftFor.TotalSeconds);
        int frame = (int)(part * clip.Frames);
        _body.Y = _liftedFrom - (_settings.NoGravityLiftHeight * part * (2 - part));
        if (frame < clip.Frames)
        {
            _body.Show(FloatClipNames.Lift, frame);
            return;
        }

        _body.SpeedX = _random.Between(-DriftsAsideAt, DriftsAsideAt);
        _body.SpeedY = -DriftsUpAt;
        Float();
        _flight.Step(0);
    }

    private void Float(bool looksFast = false)
    {
        Stage = NoGravityStage.Floating;
        _flight.Start(looksFast);
    }

    private bool IsPulled(Coordinates cursor, DogWindowDimensions window)
    {
        return _pressedAt is { } at && Math.Max(Math.Abs(cursor.X - at.X), Math.Abs(cursor.Y - at.Y)) >= window.ToScreen(_settings.DragStartDistance);
    }

    private void Grab(Coordinates cursor)
    {
        Stage = NoGravityStage.Held;
        _pet.IsHeldAfloat = true;
        Clicks.Forget();
        _swing.Grab(_body.Room.XOf(cursor.X), _body.Room.YOf(cursor.Y));
        if (_settings.CloseMenuOnDrag)
        {
            _menu.Close();
        }
    }

    private void LetGo()
    {
        _pet.IsHeldAfloat = false;
        double speed = _swing.LetGo();
        Float(looksFast: speed > _settings.NoGravityFlyFrom);
        if (speed > ThrowHeardFrom)
        {
            _effects.Play(SoundNames.Whoosh, Math.Clamp(speed / 900, 0.3, 0.8));
        }
    }

    private void TurnGravityOn()
    {
        if (IsWanted)
        {
            IsWanted = false;
            Changed?.Invoke();
        }
    }

    private void TurnUprightOnceUnwanted()
    {
        if (IsWanted)
        {
            if (Stage == NoGravityStage.TurningUpright)
            {
                Float();
            }

            return;
        }

        if (Stage == NoGravityStage.TurningUpright)
        {
            return;
        }

        _flight.Stop();
        _pressedAt = null;
        _pet.IsHeldAfloat = false;
        Stage = NoGravityStage.TurningUpright;
    }

    private void TurnUpright(double seconds)
    {
        _body.Angle = Angles.Wrap(_body.Angle);
        _body.Spin += ((-_body.Angle * UprightPull) - (_body.Spin * UprightDrag)) * seconds;
        _body.Angle += _body.Spin * seconds;
        _body.SpeedY += _settings.Gravity * seconds;
        _body.SpeedX *= Math.Exp(-seconds * _settings.FallSidewaysDrag);
        _body.Move(seconds);
        _phase = (_phase + (seconds * UprightLoopsPerSecond)) % 1;
        int frame = (int)(_phase * _clips.Of(FloatClipNames.Fly).Frames);
        if (_body.Y + _body.EdgesIn(FloatClipNames.Fly, frame).Bottom > _body.Room.Height)
        {
            _body.SpeedY = 0;
        }

        _body.Show(FloatClipNames.Fly, frame);
        if (Math.Abs(_body.Angle) < UprightWithin)
        {
            FallDown();
        }
    }

    private void FallDown()
    {
        _turning.Face(_body.FacesRight ? Facing.Right : Facing.Left);
        _fall.Start(DogPosition, _body.SpeedX, _body.SpeedY);
        Stage = NoGravityStage.Off;
        _pet.Handle(PetEvent.NoGravityDone);
        _player.Play(ClipNames.FallLoop, ClipNames.FallLoop);
        Changed?.Invoke();
    }

    private int ToScreen(double spritePixels)
    {
        return (int)Math.Round(spritePixels * _body.Room.Scale);
    }

    private static double ColumnOfHisMiddle(bool facesRight)
    {
        return facesRight ? SpriteFacts.FrameSize - MiddleColumn : MiddleColumn;
    }
}

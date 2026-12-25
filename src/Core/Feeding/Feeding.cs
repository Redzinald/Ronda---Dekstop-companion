using Core.Animation;
using Core.Ground;
using Core.Pet;
using Core.Settings;

namespace Core.Feeding;

public class Feeding
{
    private readonly PetStateMachine _pet;
    private readonly ClipPlayer _player;
    private readonly ClipCatalog _clips;
    private readonly Turning _turning;
    private readonly Hunger _hunger;
    private readonly RondaSettings _settings;
    private readonly Stride _stride;

    private bool _faced;

    public Feeding(PetStateMachine pet, ClipPlayer player, ClipCatalog clips, Turning turning, Hunger hunger, RondaSettings settings)
    {
        _pet = pet;
        _player = player;
        _clips = clips;
        _turning = turning;
        _hunger = hunger;
        _settings = settings;
        _stride = new Stride(clips);

        _player.FrameStarted += CountBite;
        _pet.Entered += state =>
        {
            if (state == PetState.Dragged)
            {
                Forget();
            }
        };
    }

    public event Action? Finished;

    public int Bites { get; private set; }

    public double BiteLoudness => Bites <= 1 ? 1 : 1 - ((1 - _settings.LastBiteLoudness) * (Bites - 1) / (_settings.FeedBites - 1));

    public bool IsAsked { get; private set; }

    public bool HasHisBowl { get; set; }

    public BowlLook? Bowl
    {
        get
        {
            string clip = _player.CurrentClip;
            int frame = _player.CurrentFrame;
            int? emptyPicture = _clips.BowlPictureOf(clip, frame);
            return (IsEating || emptyPicture is not null) && _clips.BowlXOf(clip, frame) is { } x
                ? new BowlLook(x, SpriteFacts.BowlTopRow + _clips.BowlYOf(clip, frame), Bites, emptyPicture)
                : null;
        }
    }

    public double Shift => IsEating && _stride.Moved < 0 ? _stride.Direction.Sign() * _stride.Moved : 0;

    private bool IsEating => _pet.State is PetState.Feeding or PetState.Pushing;

    public void Serve()
    {
        if (!IsEating && _hunger.IsMealDue && _pet.State is not (PetState.Dragged or PetState.Falling))
        {
            IsAsked = true;
        }
    }

    public Coordinates Step(Coordinates position, SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        if (IsAsked && _pet.State == PetState.Idle)
        {
            Start(position, workArea, window);
        }

        return IsEating ? Eat(position, workArea, window) : position;
    }

    private void Start(Coordinates position, SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        int leftRoom = workArea.RoomToward(Facing.Left, position.X, window);
        int rightRoom = workArea.RoomToward(Facing.Right, position.X, window);
        Facing nearerEdge = leftRoom <= rightRoom ? Facing.Left : Facing.Right;

        _player.ReplaceNext([.. _player.LookBackFirst, HasHisBowl ? ClipNames.BowlFill : ClipNames.BowlLands, ClipNames.EatStart, .. Enumerable.Repeat(ClipNames.EatLoop, _settings.FeedBites), ClipNames.LickBowl], ClipNames.IdleLoop);

        IsAsked = false;
        _faced = false;
        Bites = 0;
        _stride.Begin(position.X, HasHisBowl ? _turning.Facing : nearerEdge);
        HasHisBowl = false;
        _pet.Handle(PetEvent.FoodServed);
    }

    private Coordinates Eat(Coordinates position, SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        string clip = _player.CurrentClip;
        int frame = _player.CurrentFrame;
        if (!_faced && clip == ClipNames.BowlLands)
        {
            _turning.Face(_stride.Direction);
            _faced = true;
        }

        if (_pet.State == PetState.Feeding && clip is ClipNames.PushLoop or ClipNames.PushEnd)
        {
            _pet.Handle(PetEvent.PushStarted);
        }

        _stride.Step(clip, frame);
        bool lastFrame = _clips.IsLastFrame(clip, frame);
        if (lastFrame && clip is ClipNames.LickBowl or ClipNames.PushLoop)
        {
            bool nearTheEdge = RoomAhead(_stride.MovedWhenFrameEnds, workArea, window) <= _settings.PushEndWithin;
            _player.PlayNext([nearTheEdge ? ClipNames.PushEnd : ClipNames.PushLoop]);
        }
        else if (lastFrame && clip == ClipNames.PushEnd)
        {
            _pet.Handle(PetEvent.MealDone);
        }

        return position with { X = _stride.XAfter(_stride.Moved, window) };
    }

    private double RoomAhead(double moved, SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        return workArea.RoomToward(_stride.Direction, _stride.XAfter(moved, window), window) / window.Scale;
    }

    private void CountBite(string clip, int frame)
    {
        if (_pet.State == PetState.Feeding && clip == ClipNames.EatLoop && frame == _clips.BiteFrameOf(clip) && Bites < _settings.FeedBites)
        {
            Bites++;
            if (Bites == _settings.FeedBites)
            {
                _hunger.Ate();
                Finished?.Invoke();
            }
        }
    }

    private void Forget()
    {
        IsAsked = false;
        Bites = 0;
    }
}

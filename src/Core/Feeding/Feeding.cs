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

    private bool _requested;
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

    public BowlLook? Bowl
    {
        get
        {
            string clip = _player.CurrentClip;
            int frame = _player.CurrentFrame;
            return IsEating && _clips.BowlXOf(clip, frame) is { } x
                ? new BowlLook(x, SpriteFacts.BowlTopRow + _clips.BowlYOf(clip, frame), Bites)
                : null;
        }
    }

    public double Shift => IsEating && _stride.Moved < 0 ? (_stride.Direction == Facing.Left ? -_stride.Moved : _stride.Moved) : 0;

    private bool IsEating => _pet.State is PetState.Feeding or PetState.Pushing;

    public void Serve()
    {
        if (!IsEating && !_hunger.IsFull && _pet.State is not (PetState.Dragged or PetState.Falling))
        {
            _requested = true;
        }
    }

    public Coordinates Step(Coordinates position, SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        if (_requested && _pet.State == PetState.Idle)
        {
            Start(position, workArea, window);
        }

        return IsEating ? Eat(position, workArea, window) : position;
    }

    private void Start(Coordinates position, SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        int leftRoom = position.X - workArea.X;
        int rightRoom = workArea.Right - position.X - window.Width;

        List<string> meal = [];
        if (_player.CurrentClip is ClipNames.LookTurn or ClipNames.LookLoop or ClipNames.LookBlink)
        {
            meal.Add(ClipNames.LookBack);
        }

        meal.AddRange([ClipNames.BowlLands, ClipNames.EatStart, .. Enumerable.Repeat(ClipNames.EatLoop, _settings.FeedBites), ClipNames.LickBowl]);
        _player.ReplaceNext(meal, ClipNames.IdleLoop);

        _requested = false;
        _faced = false;
        Bites = 0;
        _stride.Begin(position.X, leftRoom <= rightRoom ? Facing.Left : Facing.Right);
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
        bool lastFrame = frame == _clips.FramesOf(clip) - 1;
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
        int x = _stride.XAfter(moved, window);
        int room = _stride.Direction == Facing.Left ? x - workArea.X : workArea.Right - x - window.Width;
        return room / window.Scale;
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
        _requested = false;
        Bites = 0;
    }
}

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
    private readonly RondaSettings _settings;

    private bool _requested;
    private Facing _direction;
    private bool _faced;
    private int _startX;
    private double _moved;
    private double _moveWhenFrameEnds;

    public Feeding(PetStateMachine pet, ClipPlayer player, ClipCatalog clips, Turning turning, RondaSettings settings)
    {
        _pet = pet;
        _player = player;
        _clips = clips;
        _turning = turning;
        _settings = settings;

        _player.FrameStarted += CountBite;
        _pet.Entered += state =>
        {
            if (state == PetState.Dragged)
            {
                Forget();
            }
        };
    }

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

    public double Shift => IsEating && _moved < 0 ? (_direction == Facing.Left ? -_moved : _moved) : 0;

    private bool IsEating => _pet.State is PetState.Feeding or PetState.Pushing;

    public void Serve()
    {
        if (!IsEating && _pet.State is not (PetState.Dragged or PetState.Falling))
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
        _direction = leftRoom <= rightRoom ? Facing.Left : Facing.Right;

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
        _startX = position.X;
        _moved = 0;
        _moveWhenFrameEnds = 0;
        _pet.Handle(PetEvent.FoodServed);
    }

    private Coordinates Eat(Coordinates position, SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        string clip = _player.CurrentClip;
        int frame = _player.CurrentFrame;
        if (!_faced && clip == ClipNames.BowlLands)
        {
            _turning.Face(_direction);
            _faced = true;
        }

        if (_pet.State == PetState.Feeding && clip is ClipNames.PushLoop or ClipNames.PushEnd)
        {
            _pet.Handle(PetEvent.PushStarted);
        }

        _moved += _moveWhenFrameEnds;
        _moveWhenFrameEnds = _clips.MoveOf(clip, frame);
        bool lastFrame = frame == _clips.FramesOf(clip) - 1;
        if (lastFrame && clip is ClipNames.LickBowl or ClipNames.PushLoop)
        {
            bool nearTheEdge = RoomAhead(_moved + _moveWhenFrameEnds, workArea, window) <= _settings.PushEndWithin;
            _player.PlayNext([nearTheEdge ? ClipNames.PushEnd : ClipNames.PushLoop]);
        }
        else if (lastFrame && clip == ClipNames.PushEnd)
        {
            _pet.Handle(PetEvent.MealDone);
        }

        return position with { X = XAfter(_moved, window) };
    }

    private double RoomAhead(double moved, SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        int x = XAfter(moved, window);
        int room = _direction == Facing.Left ? x - workArea.X : workArea.Right - x - window.Width;
        return room / window.Scale;
    }

    private int XAfter(double moved, DogWindowDimensions window)
    {
        int distance = window.ToScreen(moved);
        return _direction == Facing.Left ? _startX - distance : _startX + distance;
    }

    private void CountBite(string clip, int frame)
    {
        if (_pet.State == PetState.Feeding && clip == ClipNames.EatLoop && frame == _clips.BiteFrameOf(clip))
        {
            Bites = Math.Min(Bites + 1, _settings.FeedBites);
        }
    }

    private void Forget()
    {
        _requested = false;
        Bites = 0;
    }
}

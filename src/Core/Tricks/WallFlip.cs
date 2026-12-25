using Core.Animation;
using Core.Ground;
using Core.Pet;

namespace Core.Tricks;

public class WallFlip
{
    private readonly Performing _performing;
    private readonly WallFlipPlanner _planner;
    private readonly ClipPlayer _player;
    private readonly ClipCatalog _clips;
    private readonly Turning _turning;
    private readonly Stride _stride;
    private WallFlipPlan? _plan;
    private SpaceWithoutTaskbar _workArea = new(0, 0, 0, 0);
    private bool _isRunning;
    private double _stretch;
    private int _floorY;
    private double _risen;
    private double _riseWhenFrameEnds;

    public WallFlip(PetStateMachine pet, Performing performing, WallFlipPlanner planner, ClipPlayer player, ClipCatalog clips, Turning turning)
    {
        _performing = performing;
        _planner = planner;
        _player = player;
        _clips = clips;
        _turning = turning;
        _stride = new Stride(clips);

        pet.Entered += state =>
        {
            if (state == PetState.Dragged)
            {
                _plan = null;
            }
        };
    }

    public event Action? Changed;

    public bool HasFreeWall { get; private set; }

    public Coordinates Step(Coordinates dog, SpaceWithoutTaskbar workArea, IReadOnlyCollection<SpaceWithoutTaskbar> workAreas, DogWindowDimensions window)
    {
        LookForAWall(dog, workArea, workAreas, window);
        if (_plan is null && _performing.Doing == Trick.Backflip)
        {
            SetOff(dog, workArea, workAreas, window);
        }

        return _plan is { } plan ? Run(plan, dog, window) : dog;
    }

    private void LookForAWall(Coordinates dog, SpaceWithoutTaskbar workArea, IReadOnlyCollection<SpaceWithoutTaskbar> workAreas, DogWindowDimensions window)
    {
        bool hasFreeWall = MonitorBeyond.NearestFreeSide(workArea, dog.X, window, workAreas) is not null;
        if (hasFreeWall != HasFreeWall)
        {
            HasFreeWall = hasFreeWall;
            Changed?.Invoke();
        }
    }

    private void SetOff(Coordinates dog, SpaceWithoutTaskbar workArea, IReadOnlyCollection<SpaceWithoutTaskbar> workAreas, DogWindowDimensions window)
    {
        _plan = _planner.Plan(dog.X, workArea, workAreas, window);
        if (_plan is null)
        {
            _performing.CallOff();
            return;
        }

        _workArea = workArea;
        _isRunning = false;
        _floorY = dog.Y;
        _risen = 0;
        _riseWhenFrameEnds = 0;
        _player.ReplaceNext([.. _player.LookBackFirst, .. _plan.Clips], ClipNames.IdleLoop);
    }

    private Coordinates Run(WallFlipPlan plan, Coordinates dog, DogWindowDimensions window)
    {
        string clip = _player.CurrentClip;
        int frame = _player.CurrentFrame;
        if (clip == ClipNames.StartRun && frame == 0)
        {
            StartRunning(plan, dog, window);
        }

        if (!_isRunning)
        {
            return dog;
        }

        _stride.Step(clip, frame, clip is ClipNames.StartRun or ClipNames.RunLoop ? _stretch : 1);
        _risen += _riseWhenFrameEnds;
        _riseWhenFrameEnds = _clips.RiseOf(clip, frame);
        if (clip == ClipNames.TrickFlip && _clips.IsLastFrame(clip, frame))
        {
            _plan = null;
        }

        return new Coordinates(_stride.XAfter(_stride.Moved, window), _floorY - window.ToScreen(_risen));
    }

    private void StartRunning(WallFlipPlan plan, Coordinates dog, DogWindowDimensions window)
    {
        bool runsAway = plan.RunsAwayFirst && !_isRunning;
        int x = _isRunning ? _stride.XAfter(_stride.MovedWhenFrameEnds, window) : dog.X;
        Facing facing = runsAway ? plan.Wall.Opposite() : plan.Wall;
        _stretch = runsAway ? plan.AwayStretch : _planner.RunUpStretch(plan.RunUpLoops, x, plan.Wall, _workArea, window);
        _isRunning = true;
        _turning.Face(facing);
        _stride.Begin(x, facing);
    }
}

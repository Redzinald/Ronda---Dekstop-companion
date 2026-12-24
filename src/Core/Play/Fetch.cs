using Core.Animation;
using Core.Ground;
using Core.Menu;
using Core.Pet;
using Core.Settings;
using Core.Stats;
using Core.Wander;

namespace Core.Play;

public class Fetch
{
    private readonly PetStateMachine _pet;
    private readonly ClipPlayer _player;
    private readonly ClipCatalog _clips;
    private readonly Turning _turning;
    private readonly Ball _ball;
    private readonly CatchPlanner _planner;
    private readonly Wandering _wandering;
    private readonly PetMenu _menu;
    private readonly Meters _meters;
    private readonly RondaSettings _settings;
    private readonly Stride _stride;
    private readonly EdgeRunPlanner _edgeRuns;
    private readonly JumpAcross _jump;

    private int _throwsSeen;
    private int _throwChased;
    private bool _wanted;
    private int _misses;
    private CatchPlan? _plan;
    private EdgeRun? _edgeRun;
    private double _stretch = 1;
    private bool _holding;
    private string _lastClip = ClipNames.StopRun;

    public Fetch(PetStateMachine pet, ClipPlayer player, ClipCatalog clips, Turning turning, Ball ball, CatchPlanner planner, Wandering wandering, PetMenu menu, Meters meters, RondaSettings settings)
    {
        _pet = pet;
        _player = player;
        _clips = clips;
        _turning = turning;
        _ball = ball;
        _planner = planner;
        _wandering = wandering;
        _menu = menu;
        _meters = meters;
        _settings = settings;
        _stride = new Stride(clips);
        _edgeRuns = new EdgeRunPlanner(clips, settings);
        _jump = new JumpAcross(clips);
        _throwsSeen = ball.Throws;

        _pet.Entered += state =>
        {
            if (state == PetState.Dragged)
            {
                Forget();
            }
        };
    }

    public event Action? Caught;

    public bool WantsBall => _wanted;

    public Coordinates Step(Coordinates position, SpaceWithoutTaskbar workArea, IReadOnlyCollection<SpaceWithoutTaskbar> workAreas, DogWindowDimensions window)
    {
        if (_ball.Throws != _throwsSeen)
        {
            _throwsSeen = _ball.Throws;
            _wanted |= !_meters.IsTired;
            _misses = 0;
        }

        if (_wanted && _pet.State == PetState.Walk)
        {
            _wandering.StandStill();
        }
        else if (_wanted && _pet.State == PetState.Idle && !_menu.IsOpen && _player.CurrentClip is ClipNames.IdleLoop or ClipNames.IdleBlink)
        {
            SetOff(position, workArea, workAreas, window);
        }

        return _pet.State == PetState.Fetching ? Chase(position, workArea, workAreas, window) : position;
    }

    private void SetOff(Coordinates position, SpaceWithoutTaskbar workArea, IReadOnlyCollection<SpaceWithoutTaskbar> workAreas, DogWindowDimensions window)
    {
        if (!_ball.IsOut || _ball.IsHeld || _ball.IsWithRonda)
        {
            _wanted = false;
            return;
        }

        IReadOnlyList<BallPoint> path = Predict(workAreas);
        Facing toward = path[0].X < window.CenterOf(position).X ? Facing.Left : Facing.Right;
        CatchPlan? plan = _planner.Plan(path, position, window, workArea, mostStrides: _settings.FetchCommitStrides)
            ?? _planner.Plan(path, position, window, workArea, snap: !_ball.IsMoving);
        if (plan is not null && !CanRunFirst(path, position, toward, plan, window, workArea))
        {
            Start(position, plan.Facing, [ClipNames.StartRun, .. Enumerable.Repeat(ClipNames.RunLoop, plan.Loops), plan.Catch], plan.Stretch, plan);
        }
        else if (plan is not null || (StillAhead(path, position, toward, window) && HasRoomForTwoStrides(position, toward, window, workArea)))
        {
            Start(position, toward, [ClipNames.StartRun, ClipNames.RunLoop, ClipNames.StopRun], 1);
        }
        else if (ToTheBallBeyond(path, position, null, workArea, workAreas, window) is { } edgeRun)
        {
            _jump.Aim(workArea, edgeRun.Onto);
            Start(position, edgeRun.Facing, edgeRun.Clips, edgeRun.Stretch, edgeRun: edgeRun);
        }
        else
        {
            _wanted = _ball.IsMoving;
        }
    }

    private void Start(Coordinates position, Facing facing, IReadOnlyList<string> clips, double stretch, CatchPlan? plan = null, EdgeRun? edgeRun = null)
    {
        _wanted = false;
        _holding = false;
        _throwChased = _ball.Throws;
        _plan = plan;
        _edgeRun = edgeRun;
        _stretch = stretch;
        _lastClip = clips[^1];
        _turning.Face(facing);
        _stride.Begin(position.X, facing);
        _player.Play(clips[0], ClipNames.IdleLoop);
        _player.PlayNext(clips.Skip(1));
        _pet.Handle(PetEvent.ChaseStarted);
    }

    private EdgeRun? ToTheBallBeyond(IReadOnlyList<BallPoint> path, Coordinates at, Facing? running, SpaceWithoutTaskbar workArea, IReadOnlyCollection<SpaceWithoutTaskbar> workAreas, DogWindowDimensions window)
    {
        Facing? side = SideBeyond(path[^1], workArea);
        if (side is null || (running is not null && side != running))
        {
            return null;
        }

        EdgeRun? run = _edgeRuns.Plan(at, side.Value, running is not null, workArea, workAreas, window);
        return run is not null && SideBeyond(path[Math.Min(run.Frames, path.Count - 1)], workArea) == side ? run : null;
    }

    private static Facing? SideBeyond(BallPoint ball, SpaceWithoutTaskbar workArea)
    {
        if (ball.X < workArea.X)
        {
            return Facing.Left;
        }

        return ball.X >= workArea.Right ? Facing.Right : null;
    }

    private bool CanRunFirst(IReadOnlyList<BallPoint> path, Coordinates position, Facing toward, CatchPlan plan, DogWindowDimensions window, SpaceWithoutTaskbar workArea)
    {
        double firstRun = _clips.DistanceOf(ClipNames.StartRun) + _clips.DistanceOf(ClipNames.RunLoop) + _clips.DistanceOf(ClipNames.StopRun);
        if (plan.Loops == 0 || !CatchPlanner.EndsInside(position, toward, firstRun, window, workArea))
        {
            return false;
        }

        if (plan.Loops > _settings.FetchCommitStrides)
        {
            return true;
        }

        int startFrames = _clips.FramesOf(ClipNames.StartRun);
        int started = window.ToScreen(_clips.DistanceOf(ClipNames.StartRun));
        Coordinates running = position with { X = position.X + (toward == Facing.Left ? -started : started) };
        return _planner.Plan([.. path.Skip(startFrames)], running, window, workArea, toward, plan.Loops) is not null;
    }

    private Coordinates Chase(Coordinates position, SpaceWithoutTaskbar workArea, IReadOnlyCollection<SpaceWithoutTaskbar> workAreas, DogWindowDimensions window)
    {
        string clip = _player.CurrentClip;
        int frame = _player.CurrentFrame;
        _stride.Step(clip, frame, StretchOf(clip));
        Coordinates at = position with { X = _stride.XAfter(_stride.Moved, window) };
        if (clip == ClipNames.JumpForward)
        {
            if (frame == 0)
            {
                _jump.TakeOff(at.X, position.Y, _stride.Direction, window);
            }

            at = at with { Y = _jump.YAt(frame) };
        }

        if (clip == ClipNames.RunLoop && frame == 0 && ((_plan is null && _edgeRun is null) || _ball.IsHeld || _ball.Throws != _throwChased))
        {
            Decide(clip, frame, at, workArea, workAreas, window);
        }

        if (_plan is not null && clip == _plan.Catch && frame == _clips.CatchFrameOf(clip))
        {
            TryCatch(clip, frame, at, workArea, window);
        }
        else if (_holding)
        {
            Carry(clip, frame, at, workArea, window);
        }

        if (clip == _lastClip && frame == _clips.FramesOf(clip) - 1)
        {
            _wanted |= clip == ClipNames.JumpForward;
            _pet.Handle(PetEvent.FetchDone);
        }

        return at;
    }

    private double StretchOf(string clip)
    {
        return clip switch
        {
            ClipNames.StartRun or ClipNames.RunLoop or ClipNames.CatchHigh or ClipNames.CatchMid or ClipNames.CatchLow => _stretch,
            ClipNames.JumpForward => _jump.Stretch,
            _ => 1,
        };
    }

    private void Decide(string clip, int frame, Coordinates at, SpaceWithoutTaskbar workArea, IReadOnlyCollection<SpaceWithoutTaskbar> workAreas, DogWindowDimensions window)
    {
        _plan = null;
        _edgeRun = null;
        if (_ball.IsHeld || !_ball.IsOut)
        {
            StopRunning(clip, frame, at);
            return;
        }

        _throwChased = _ball.Throws;
        Facing facing = _stride.Direction;
        IReadOnlyList<BallPoint> path = Predict(workAreas);
        CatchPlan? plan = _planner.Plan(path, at, window, workArea, facing, _settings.FetchCommitStrides);
        if (plan is not null && (plan.Loops == 1 || !CanWaitAStride(path, at, plan, window, workArea)))
        {
            Commit(plan, clip, frame, at);
        }
        else if (plan is not null)
        {
            KeepRunning(clip, frame, at);
        }
        else if (ToTheBallBeyond(path, at, facing, workArea, workAreas, window) is { } edgeRun)
        {
            RunToTheEdge(edgeRun, clip, frame, at, workArea);
        }
        else if (StillAhead(path, at, facing, window) && HasRoomForTwoStrides(at, facing, window, workArea))
        {
            KeepRunning(clip, frame, at);
        }
        else if (!_ball.IsMoving && _planner.Plan(path, at, window, workArea, facing, _settings.FetchCommitStrides, snap: true) is { } close)
        {
            Commit(close, clip, frame, at);
        }
        else
        {
            StopRunning(clip, frame, at);
        }
    }

    private bool CanWaitAStride(IReadOnlyList<BallPoint> path, Coordinates at, CatchPlan plan, DogWindowDimensions window, SpaceWithoutTaskbar workArea)
    {
        int stride = _clips.FramesOf(ClipNames.RunLoop);
        Coordinates later = AfterStrides(at, plan.Facing, 1, window);
        return _planner.Plan([.. path.Skip(stride)], later, window, workArea, plan.Facing, plan.Loops - 1) is not null;
    }

    private bool StillAhead(IReadOnlyList<BallPoint> path, Coordinates at, Facing facing, DogWindowDimensions window)
    {
        int twoStrides = 2 * _clips.FramesOf(ClipNames.RunLoop);
        return _planner.IsAhead(path[Math.Min(twoStrides, path.Count - 1)], AfterStrides(at, facing, 2, window), facing, window);
    }

    private bool HasRoomForTwoStrides(Coordinates at, Facing facing, DogWindowDimensions window, SpaceWithoutTaskbar workArea)
    {
        double distance = (2 * _clips.DistanceOf(ClipNames.RunLoop)) + _clips.DistanceOf(ClipNames.StopRun);
        return CatchPlanner.EndsInside(at, facing, distance, window, workArea);
    }

    private Coordinates AfterStrides(Coordinates at, Facing facing, int strides, DogWindowDimensions window)
    {
        int distance = window.ToScreen(strides * _clips.DistanceOf(ClipNames.RunLoop));
        return at with { X = at.X + (facing == Facing.Left ? -distance : distance) };
    }

    private void Commit(CatchPlan plan, string clip, int frame, Coordinates at)
    {
        _plan = plan;
        _lastClip = plan.Catch;
        _wanted = false;
        RunOn(clip, frame, at, plan.Stretch);
        _player.ReplaceNext([.. Enumerable.Repeat(ClipNames.RunLoop, plan.Loops - 1), plan.Catch]);
    }

    private void RunToTheEdge(EdgeRun edgeRun, string clip, int frame, Coordinates at, SpaceWithoutTaskbar workArea)
    {
        _edgeRun = edgeRun;
        _lastClip = ClipNames.JumpForward;
        _wanted = false;
        _jump.Aim(workArea, edgeRun.Onto);
        RunOn(clip, frame, at, edgeRun.Stretch);
        _player.ReplaceNext(edgeRun.Clips);
    }

    private void KeepRunning(string clip, int frame, Coordinates at)
    {
        _lastClip = ClipNames.StopRun;
        _wanted = false;
        RunOn(clip, frame, at, 1);
        _player.ReplaceNext([ClipNames.RunLoop, ClipNames.StopRun]);
    }

    private void StopRunning(string clip, int frame, Coordinates at)
    {
        _lastClip = ClipNames.StopRun;
        RunOn(clip, frame, at, 1);
        _player.ReplaceNext([ClipNames.StopRun]);
        if (!_ball.IsHeld)
        {
            _misses++;
            _wanted = _misses < _settings.FetchTries;
        }
    }

    private void RunOn(string clip, int frame, Coordinates at, double stretch)
    {
        _stretch = stretch;
        _stride.Begin(at.X, _stride.Direction);
        _stride.Step(clip, frame, stretch);
    }

    private void TryCatch(string clip, int frame, Coordinates at, SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        _plan = null;
        if (_planner.MouthAt(clip, frame, at, _stride.Direction, window) is { } mouth && CanCatch(mouth, window))
        {
            _holding = true;
            _lastClip = ClipNames.BallDrop;
            _ball.CarryAt(mouth, workArea);
            _player.ReplaceNext([.. Enumerable.Repeat(ClipNames.BallHoldLoop, _settings.BallHoldLoops), ClipNames.BallDrop], ClipNames.IdleLoop);
            Caught?.Invoke();
            return;
        }

        _misses++;
        _wanted = _misses < _settings.FetchTries;
    }

    private bool CanCatch(BallPoint mouth, DogWindowDimensions window)
    {
        Coordinates ball = _ball.Center;
        double reach = _settings.CatchReach * window.Scale;
        return _ball.IsOut && !_ball.IsHeld && _ball.Throws == _throwChased && Math.Abs(ball.X - mouth.X) <= reach && Math.Abs(ball.Y - mouth.Y) <= reach;
    }

    private void Carry(string clip, int frame, Coordinates at, SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        if (!_ball.IsWithRonda)
        {
            _holding = false;
            LetYouHaveIt(clip);
            return;
        }

        if (_planner.MouthAt(clip, frame, at, _stride.Direction, window) is { } mouth)
        {
            _ball.CarryAt(mouth, workArea);
        }

        if (clip == ClipNames.BallDrop && frame == _clips.FramesOf(clip) - 1)
        {
            _holding = false;
            _ball.LetGo();
        }
    }

    private void LetYouHaveIt(string clip)
    {
        if (clip == ClipNames.BallDrop)
        {
            return;
        }

        _lastClip = ClipNames.BallGive;
        if (clip == ClipNames.BallHoldLoop)
        {
            _player.Play(ClipNames.BallGive, ClipNames.IdleLoop);
        }
        else
        {
            _player.ReplaceNext([ClipNames.BallGive], ClipNames.IdleLoop);
        }
    }

    private IReadOnlyList<BallPoint> Predict(IReadOnlyCollection<SpaceWithoutTaskbar> workAreas)
    {
        return _ball.Predict(workAreas, _planner.FrameDuration, (int)(_settings.FetchLookAhead / _planner.FrameDuration));
    }

    private void Forget()
    {
        _ball.Drop();
        _holding = false;
        _plan = null;
        _edgeRun = null;
        _wanted = false;
    }
}

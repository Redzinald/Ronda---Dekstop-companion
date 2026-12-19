using Core.Animation;
using Core.Ground;
using Core.Menu;
using Core.Pet;
using Core.Settings;

namespace Core.Wander;

public class Wandering
{
    private readonly PetStateMachine _pet;
    private readonly WalkPlanner _planner;
    private readonly ClipPlayer _player;
    private readonly ClipCatalog _clips;
    private readonly Turning _turning;
    private readonly PetMenu _menu;
    private readonly RondaSettings _settings;
    private readonly CurrentUserSettings _user;
    private readonly TimeProvider _time;
    private readonly Random _random;

    private long _waitingSince;
    private double _waitShare;
    private Facing _direction;
    private int _startX;
    private double _walked;
    private double _moveWhenFrameEnds;
    private bool _walksAround;

    public Wandering(PetStateMachine pet, WalkPlanner planner, ClipPlayer player, ClipCatalog clips, Turning turning, PetMenu menu, RondaSettings settings, CurrentUserSettings user, TimeProvider time, Random random)
    {
        _pet = pet;
        _planner = planner;
        _player = player;
        _clips = clips;
        _turning = turning;
        _menu = menu;
        _settings = settings;
        _user = user;
        _time = time;
        _random = random;
        _walksAround = user.Value.WalksAround;

        _user.Changed += FollowWalksAround;
        _pet.Entered += state =>
        {
            if (state == PetState.Idle)
            {
                WaitForNextWalk();
            }
        };
        _menu.Opened += StandStill;
        _menu.Closed += () =>
        {
            if (_pet.State == PetState.Idle)
            {
                WaitForNextWalk();
            }
        };
        WaitForNextWalk();
    }

    public Coordinates Step(Coordinates position, SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        WanderHabit habit = _settings.WanderHabits[_user.Value.Energy];
        TimeSpan wait = habit.EveryMin + ((habit.EveryMax - habit.EveryMin) * _waitShare);
        if (_pet.State == PetState.Idle && !_menu.IsOpen && _walksAround && _time.GetElapsedTime(_waitingSince) >= wait)
        {
            SetOff(habit, position, workArea, window);
        }

        return _pet.State == PetState.Walk ? Walk(position, window) : position;
    }

    private void SetOff(WanderHabit habit, Coordinates position, SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        WalkPlan? plan = _planner.Plan(habit, position, workArea, window);
        if (plan is null)
        {
            WaitForNextWalk();
            return;
        }

        _direction = plan.Facing;
        _startX = position.X;
        _walked = 0;
        _moveWhenFrameEnds = 0;
        _player.PlayNext([ClipNames.StartWalk, .. Enumerable.Repeat(ClipNames.WalkLoop, plan.Cycles), ClipNames.StopWalk]);
        _pet.Handle(PetEvent.WanderDue);
    }

    private Coordinates Walk(Coordinates position, DogWindowDimensions window)
    {
        string clip = _player.CurrentClip;
        int frame = _player.CurrentFrame;
        if (clip == ClipNames.StartWalk)
        {
            _turning.Face(_direction);
        }

        _walked += _moveWhenFrameEnds;
        _moveWhenFrameEnds = _clips.MoveOf(clip, frame);
        if (clip == ClipNames.StopWalk && frame == _clips.FramesOf(clip) - 1)
        {
            _pet.Handle(PetEvent.Arrived);
        }

        int distance = window.ToScreen(_walked);
        return position with { X = _direction == Facing.Right ? _startX + distance : _startX - distance };
    }

    private void StandStill()
    {
        if (_pet.State != PetState.Walk)
        {
            return;
        }

        if (_player.CurrentClip == ClipNames.WalkLoop)
        {
            _player.ReplaceNext([ClipNames.StopWalk]);
            _player.EndAfterAnyOf(_settings.StopWalkCanFollowFrames);
        }
        else if (_player.CurrentClip == ClipNames.StartWalk)
        {
            _player.ReplaceNext([ClipNames.StopWalk]);
        }
        else if (_player.CurrentClip != ClipNames.StopWalk)
        {
            _player.ReplaceNext([]);
            _pet.Handle(PetEvent.Arrived);
        }
    }

    private void FollowWalksAround()
    {
        if (_user.Value.WalksAround == _walksAround)
        {
            return;
        }

        _walksAround = _user.Value.WalksAround;
        if (_walksAround)
        {
            WaitForNextWalk();
        }
        else
        {
            StandStill();
        }
    }

    private void WaitForNextWalk()
    {
        _waitingSince = _time.GetTimestamp();
        _waitShare = _random.NextDouble();
    }
}

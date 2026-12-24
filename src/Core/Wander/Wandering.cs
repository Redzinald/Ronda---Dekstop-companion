using Core.Animation;
using Core.Energy;
using Core.Ground;
using Core.Menu;
using Core.Pet;
using Core.Settings;
using Core.Stats;

namespace Core.Wander;

public class Wandering
{
    private readonly PetStateMachine _pet;
    private readonly WalkPlanner _planner;
    private readonly ClipPlayer _player;
    private readonly ClipCatalog _clips;
    private readonly Turning _turning;
    private readonly PetMenu _menu;
    private readonly Meters _meters;
    private readonly RondaSettings _settings;
    private readonly CurrentUserSettings _user;
    private readonly TimeProvider _time;
    private readonly Random _random;
    private readonly Stride _stride;
    private readonly JumpAcross _jump;

    private long _waitingSince;
    private double _waitShare;
    private bool _walksAround;
    private int _tiredWalks;

    public Wandering(PetStateMachine pet, WalkPlanner planner, ClipPlayer player, ClipCatalog clips, Turning turning, PetMenu menu, Meters meters, RondaSettings settings, CurrentUserSettings user, TimeProvider time, Random random)
    {
        _pet = pet;
        _planner = planner;
        _player = player;
        _clips = clips;
        _turning = turning;
        _menu = menu;
        _meters = meters;
        _settings = settings;
        _user = user;
        _time = time;
        _random = random;
        _stride = new Stride(clips);
        _jump = new JumpAcross(clips);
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

    public event Action? TooTiredToWalk;

    private WanderHabit Habit => _settings.WanderHabits[Liveliness];

    private EnergyLevel Liveliness
    {
        get
        {
            if (_meters.IsTired)
            {
                return _settings.TiredWalksLike;
            }

            EnergyLevel picked = _user.Value.Energy;
            return _meters.Energy > _settings.EnergyHighAbove ? picked : picked.OneCalmer();
        }
    }

    public Coordinates Step(Coordinates position, SpaceWithoutTaskbar workArea, IReadOnlyList<SpaceWithoutTaskbar> workAreas, DogWindowDimensions window)
    {
        WanderHabit habit = Habit;
        TimeSpan wait = habit.EveryMin + ((habit.EveryMax - habit.EveryMin) * _waitShare);
        if (_pet.State == PetState.Idle && !_menu.IsOpen && _walksAround && _time.GetElapsedTime(_waitingSince) >= wait)
        {
            _tiredWalks = _meters.IsTired ? _tiredWalks + 1 : 0;
            if (_meters.IsTired && _tiredWalks % _settings.TiredLiesDownEveryWalks == 0)
            {
                WaitForNextWalk();
                TooTiredToWalk?.Invoke();
                return position;
            }

            SetOff(_planner.Plan(habit, position, workArea, workAreas, window), position, workArea);
        }

        return _pet.State == PetState.Walk ? Walk(position, window) : position;
    }

    public void WalkAwayFrom(int x, Coordinates position, SpaceWithoutTaskbar workArea, IReadOnlyList<SpaceWithoutTaskbar> workAreas, DogWindowDimensions window)
    {
        if (_pet.State != PetState.Idle || _menu.IsOpen)
        {
            return;
        }

        Facing away = x < window.CenterOf(position).X ? Facing.Right : Facing.Left;
        _turning.Face(away);
        if (_walksAround)
        {
            SetOff(_planner.PlanToward(away, Habit, position, workArea, workAreas, window), position, workArea);
        }
    }

    public void WalkAlong(WalkPlan plan, Coordinates position, SpaceWithoutTaskbar workArea)
    {
        if (_pet.State == PetState.Idle)
        {
            SetOff(plan, position, workArea);
        }
    }

    public void RestartWait()
    {
        _waitingSince = _time.GetTimestamp();
    }

    private void SetOff(WalkPlan? plan, Coordinates position, SpaceWithoutTaskbar workArea)
    {
        if (plan is null)
        {
            WaitForNextWalk();
            return;
        }

        _stride.Begin(position.X, plan.Facing);
        _jump.Aim(workArea, plan.JumpsOnto);
        _player.PlayNext(plan.Clips);
        _pet.Handle(PetEvent.WanderDue);
    }

    private Coordinates Walk(Coordinates position, DogWindowDimensions window)
    {
        string clip = _player.CurrentClip;
        int frame = _player.CurrentFrame;
        if (clip is ClipNames.StartWalk or ClipNames.JumpForward)
        {
            _turning.Face(_stride.Direction);
        }

        bool jumping = clip == ClipNames.JumpForward && _jump.Onto is not null;
        _stride.Step(clip, frame, jumping ? _jump.Stretch : 1);
        int x = _stride.XAfter(_stride.Moved, window);
        if (jumping && frame == 0)
        {
            _jump.TakeOff(x, position.Y, _stride.Direction, window);
        }

        string lastClip = _jump.Onto is null ? ClipNames.StopWalk : ClipNames.JumpForward;
        if (clip == lastClip && _clips.IsLastFrame(clip, frame))
        {
            _pet.Handle(PetEvent.Arrived);
        }

        return jumping ? new Coordinates(x, _jump.YAt(frame)) : position with { X = x };
    }

    public void StandStill()
    {
        if (_pet.State != PetState.Walk || _player.CurrentClip == ClipNames.JumpForward)
        {
            return;
        }

        _jump.Cancel();
        if (_player.CurrentClip == ClipNames.WalkLoop)
        {
            _player.ReplaceNext([ClipNames.StopWalk]);
            _player.EndAfterAnyOf(_settings.StopWalkCanFollowFrames);
        }
        else if (_player.CurrentClip == ClipNames.StartWalk)
        {
            _player.ReplaceNext([ClipNames.StopWalk]);
        }
        else if (_player.CurrentClip == ClipNames.StopWalk)
        {
            _player.ReplaceNext([]);
        }
        else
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
        RestartWait();
        _waitShare = _random.NextDouble();
    }
}

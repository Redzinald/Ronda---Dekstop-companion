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
    private readonly Stride _stride;

    private long _waitingSince;
    private double _waitShare;
    private SpaceWithoutTaskbar _startArea = new(0, 0, 0, 0);
    private SpaceWithoutTaskbar? _jumpsOnto;
    private double _jumpStretch = 1;
    private int _jumpStartY;
    private int _floorChange;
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
        _stride = new Stride(clips);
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

    public Coordinates Step(Coordinates position, SpaceWithoutTaskbar workArea, IReadOnlyList<SpaceWithoutTaskbar> workAreas, DogWindowDimensions window)
    {
        WanderHabit habit = _settings.WanderHabits[_user.Value.Energy];
        TimeSpan wait = habit.EveryMin + ((habit.EveryMax - habit.EveryMin) * _waitShare);
        if (_pet.State == PetState.Idle && !_menu.IsOpen && _walksAround && _time.GetElapsedTime(_waitingSince) >= wait)
        {
            SetOff(habit, position, workArea, workAreas, window);
        }

        return _pet.State == PetState.Walk ? Walk(position, window) : position;
    }

    private void SetOff(WanderHabit habit, Coordinates position, SpaceWithoutTaskbar workArea, IReadOnlyList<SpaceWithoutTaskbar> workAreas, DogWindowDimensions window)
    {
        WalkPlan? plan = _planner.Plan(habit, position, workArea, workAreas, window);
        if (plan is null)
        {
            WaitForNextWalk();
            return;
        }

        _stride.Begin(position.X, plan.Facing);
        _startArea = workArea;
        _jumpsOnto = plan.JumpsOnto;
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

        bool jumping = clip == ClipNames.JumpForward && _jumpsOnto is not null;
        _stride.Step(clip, frame, jumping ? _jumpStretch : 1);
        int x = _stride.XAfter(_stride.Moved, window);
        if (jumping && frame == 0)
        {
            TakeOff(x, position.Y, _jumpsOnto!, window);
        }

        string lastClip = _jumpsOnto is null ? ClipNames.StopWalk : ClipNames.JumpForward;
        if (clip == lastClip && frame == _clips.FramesOf(clip) - 1)
        {
            _pet.Handle(PetEvent.Arrived);
        }

        return jumping ? new Coordinates(x, YInTheJump(frame)) : position with { X = x };
    }

    private void TakeOff(int x, int y, SpaceWithoutTaskbar landing, DogWindowDimensions window)
    {
        double distance = _clips.DistanceOf(ClipNames.JumpForward);
        double gap = JumpTakeOff.RoomToEdge(x, _stride.Direction, _startArea, window);
        _jumpStretch = Math.Max(0, distance + gap) / distance;
        _jumpStartY = y;
        _floorChange = GroundPlacement.TopTouchingGround(landing, window) - y;
    }

    private int YInTheJump(int frame)
    {
        int changesDone = Math.Clamp(frame - SpriteFacts.JumpFloorChangeFirstFrame, 0, SpriteFacts.JumpFloorChangeFrames);
        return _jumpStartY + (int)Math.Round(_floorChange * changesDone / (double)SpriteFacts.JumpFloorChangeFrames);
    }

    private void StandStill()
    {
        if (_pet.State != PetState.Walk || _player.CurrentClip == ClipNames.JumpForward)
        {
            return;
        }

        _jumpsOnto = null;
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
        _waitingSince = _time.GetTimestamp();
        _waitShare = _random.NextDouble();
    }
}

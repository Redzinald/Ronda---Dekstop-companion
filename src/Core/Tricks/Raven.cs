using Core.Animation;
using Core.Ground;
using Core.Hiding;
using Core.Pet;

namespace Core.Tricks;

public class Raven
{
    private const double PixelsPerFrame = 4.3;
    private const int OverHimOnFrame = 54;
    private const double OverHimX = 50;
    private const double FliesAtY = -19;
    private const double DipsBy = 9;
    private const double DipLength = 70;

    private readonly ClipPlayer _player;
    private readonly Turning _turning;
    private int _frame;
    private double _dogX;
    private double _screenWidth;
    private Facing _facing;

    public Raven(PetStateMachine pet, ClipPlayer player, Turning turning, FullscreenHiding hiding)
    {
        _player = player;
        _turning = turning;

        player.Ticked += Fly;
        pet.Entered += state =>
        {
            if (state == PetState.Dragged)
            {
                Vanish();
            }
        };
        hiding.Changed += () =>
        {
            if (hiding.IsHidden)
            {
                Vanish();
            }
        };
    }

    public event Action? Changed;

    public ScreenStrip? Strip { get; private set; }

    public RavenLook? Look { get; private set; }

    public void Step(Coordinates dog, SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        if (_player.CurrentClip != ClipNames.FailSpin || _player.CurrentFrame != 0)
        {
            return;
        }

        _frame = 0;
        _dogX = (dog.X - workArea.X) / window.Scale;
        _screenWidth = workArea.Width / window.Scale;
        _facing = _turning.Facing;
        Strip = new ScreenStrip(
            workArea.X,
            dog.Y + window.ToScreen(FliesAtY - SpriteFacts.RavenMiddleY),
            workArea.Width,
            window.ToScreen(SpriteFacts.RavenHeight + DipsBy),
            window.Scale);
        Show();
    }

    private void Fly()
    {
        if (Look is not null)
        {
            _frame++;
            Show();
        }
    }

    private void Show()
    {
        double flown = PixelsPerFrame * (_frame - OverHimOnFrame);
        double left = _dogX + _facing.InFrame(OverHimX + flown) - SpriteFacts.RavenMiddleX;
        bool isPastTheSide = _facing == Facing.Left ? left > _screenWidth : left < -SpriteFacts.RavenWidth;
        if (isPastTheSide)
        {
            Vanish();
            return;
        }

        double dip = flown / DipLength;
        Look = new RavenLook(left, DipsBy * Math.Exp(-dip * dip), _frame % SpriteFacts.RavenFrames, _facing);
        Changed?.Invoke();
    }

    private void Vanish()
    {
        if (Look is not null)
        {
            Look = null;
            Strip = null;
            Changed?.Invoke();
        }
    }
}

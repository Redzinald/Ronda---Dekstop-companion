using Core.Animation;
using Core.Feeding;
using Core.Ground;
using Core.Hiding;
using Core.Menu;
using Core.Pet;
using Core.Play;
using Core.Settings;
using Core.Shop;
using Core.Snacks;
using Core.Stats;
using Core.Tricks;

using Tests.Attention;
using Tests.Hiding;
using Tests.Pet;
using Tests.Play;

namespace Tests.Tricks;

public class TrickScene
{
    private readonly FetchScene _scene = new(ClipNames.CatchLow);
    private readonly PawShaking _pawShaking;
    private readonly WallFlip _wallFlip;

    public TrickScene(int bones = 0, params IReadOnlyList<Trick> knows)
    {
        Store = new FakePetMemoryStore(new PetMemory { Bones = bones, Tricks = knows });
        Known = new KnownTricks(Store);
        Bones = new Bones(Store);
        Performing = new Performing(Pet, Player, FetchScene.Clips, Known);
        FullscreenHiding hiding = new(new FullscreenFinder(new FakeForegroundApp(), Settings, _scene.Time), Pet, Menu);
        _pawShaking = new PawShaking(Pet, Player, FetchScene.Clips, _scene.Turning, new FakeMouseCursor(0), hiding, _scene.Time, Settings);
        _wallFlip = new WallFlip(Pet, Performing, new WallFlipPlanner(FetchScene.Clips, Settings), Player, FetchScene.Clips, _scene.Turning);
        Teaching = new Teaching(Known, Performing, Bones, _scene.Time, Settings);
        Board = new TrickBoard(Known, Performing, Teaching, _wallFlip, Bones, new MenuTiles(Meters, new Hunger(Store, _scene.Time, Settings), new SnackStock(Store), new ToyBox(Store, Bones, Settings)), Menu);
        Performing.Finished += _ => Finished++;
        Player.FrameStarted += (clip, frame) => Frames.Add((clip, frame, Pet.State));
    }

    public RondaSettings Settings => _scene.Settings;

    public PetStateMachine Pet => _scene.Pet;

    public ClipPlayer Player => _scene.Player;

    public PetMenu Menu => _scene.Menu;

    public Meters Meters => _scene.Meters;

    public Hunger Hunger => _scene.Hunger;

    public FakePetMemoryStore Store { get; }

    public KnownTricks Known { get; }

    public Bones Bones { get; }

    public Performing Performing { get; }

    public Teaching Teaching { get; }

    public TrickBoard Board { get; }

    public IReadOnlyCollection<SpaceWithoutTaskbar> Monitors { get; set; } = [FetchScene.WorkArea];

    public int Finished { get; private set; }

    public List<(string Clip, int Frame, PetState State)> Frames { get; } = [];

    public IEnumerable<string> Tricks => Frames
        .Where(each => each.Frame == 0 && each.Clip is ClipNames.PawUp or ClipNames.HappySpin or ClipNames.TrickRoll)
        .Select(each => each.Clip);

    public void Run(int ticks)
    {
        for (int i = 0; i < ticks; i++)
        {
            _scene.Time.Advance(Settings.TickInterval);
            if (Player.Tick())
            {
                Performing.Step();
                _ = _wallFlip.Step(_scene.Position, FetchScene.WorkArea, Monitors, FetchScene.Window);
                _pawShaking.Step(_scene.Position, FetchScene.Window);
                Teaching.Step();
            }
        }
    }

    public void RunUntil(Func<bool> done)
    {
        for (int i = 0; !done(); i++)
        {
            Assert.True(i < 4000, "it never happened");
            Run(1);
        }
    }
}

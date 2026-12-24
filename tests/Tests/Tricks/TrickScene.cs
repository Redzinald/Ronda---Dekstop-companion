using Core.Animation;
using Core.Feeding;
using Core.Menu;
using Core.Pet;
using Core.Settings;
using Core.Shop;
using Core.Snacks;
using Core.Stats;
using Core.Tricks;

using Tests.Pet;
using Tests.Play;

namespace Tests.Tricks;

public class TrickScene
{
    private readonly FetchScene _scene = new(ClipNames.CatchLow);

    public TrickScene(int bones = 0, params IReadOnlyList<Trick> knows)
    {
        Store = new FakePetMemoryStore(new PetMemory { Bones = bones, Tricks = knows });
        Known = new KnownTricks(Store);
        Bones = new Bones(Store);
        Performing = new Performing(Pet, Player, FetchScene.Clips, Known);
        Teaching = new Teaching(Known, Performing, Bones, _scene.Time, Settings);
        Board = new TrickBoard(Known, Performing, Teaching, Bones, new MenuTiles(Meters, new Hunger(Store, _scene.Time, Settings), new SnackStock(Store)), Menu);
        Performing.Finished += _ => Finished++;
        Player.FrameStarted += (clip, frame) => Frames.Add((clip, frame, Pet.State));
    }

    public RondaSettings Settings => _scene.Settings;

    public PetStateMachine Pet => _scene.Pet;

    public ClipPlayer Player => _scene.Player;

    public PetMenu Menu => _scene.Menu;

    public Meters Meters => _scene.Meters;

    public FakePetMemoryStore Store { get; }

    public KnownTricks Known { get; }

    public Bones Bones { get; }

    public Performing Performing { get; }

    public Teaching Teaching { get; }

    public TrickBoard Board { get; }

    public int Finished { get; private set; }

    public List<(string Clip, int Frame, PetState State)> Frames { get; } = [];

    public IEnumerable<string> Tricks => Frames
        .Where(each => each.Frame == 0 && each.Clip is ClipNames.TrickPaw or ClipNames.HappySpin or ClipNames.TrickRoll)
        .Select(each => each.Clip);

    public void Run(int ticks)
    {
        for (int i = 0; i < ticks; i++)
        {
            _scene.Time.Advance(Settings.TickInterval);
            if (Player.Tick())
            {
                Performing.Step();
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

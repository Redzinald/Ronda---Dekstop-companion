using Core.Animation;
using Core.BoneCollect;
using Core.Clothes;
using Core.Ground;
using Core.Interfaces;
using Core.Pet;
using Core.Settings;
using Core.Tricks;

namespace Core.ClothesCollect;

public class ClothesShow(ISystemAnimations animations, Performing performing, TimeProvider time, RondaSettings settings)
{
    private readonly Queue<WaitingPiece> _waiting = [];
    private ClothesItem? _item;
    private CollectFlight? _flight;
    private bool _makesHimBark;
    private long? _landedAt;

    public event Action? Started;

    public event Action<Coordinates>? TookOff;

    public event Action<Coordinates>? Landed;

    public void Add(IReadOnlyList<ClothesItem> items, Coordinates from, SpaceWithoutTaskbar workArea, double scale)
    {
        foreach ((int index, ClothesItem item) in items.Index())
        {
            _waiting.Enqueue(new WaitingPiece(item, from, workArea, scale, MakesHimBark: index == 0));
        }

        Started?.Invoke();
    }

    public ClothesShowLook? Step()
    {
        CollectMoment? moment = _flight?.Now;
        if (moment is null && _waiting.TryDequeue(out WaitingPiece? next))
        {
            _item = next.Item;
            _makesHimBark = next.MakesHimBark;
            _landedAt = null;
            _flight = new CollectFlight(next.From, next.WorkArea, next.Scale, animations, time, settings);
            moment = _flight.Now;
            if (moment is { HasLanded: false })
            {
                TookOff?.Invoke(moment.Center);
            }
        }

        if (_landedAt is null && moment is { HasLanded: true })
        {
            _landedAt = time.GetTimestamp();
            Landed?.Invoke(moment.Center);
        }

        if (_makesHimBark && _landedAt is { } landedAt && time.GetElapsedTime(landedAt) >= settings.HappyBarkAfterLanding)
        {
            _makesHimBark = false;
            performing.BarkHappily();
        }

        return moment is null || _item is null
            ? null
            : new ClothesShowLook(_item, moment.Frame, moment.Center, moment.CornerOfFrame(SpriteFacts.ClothesShowCenterX, SpriteFacts.ClothesShowCenterY));
    }
}

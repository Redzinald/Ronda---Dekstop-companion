using Core.Animation;
using Core.BoneCollect;
using Core.Clothes;
using Core.Ground;
using Core.Interfaces;
using Core.Pet;
using Core.Settings;

namespace Core.ClothesCollect;

public class ClothesShow(ISystemAnimations animations, TimeProvider time, RondaSettings settings)
{
    private readonly Queue<WaitingPiece> _waiting = [];
    private ClothesItem? _item;
    private CollectFlight? _flight;

    public event Action? Started;

    public void Add(IReadOnlyList<ClothesItem> items, Coordinates from, SpaceWithoutTaskbar workArea, double scale)
    {
        foreach (ClothesItem item in items)
        {
            _waiting.Enqueue(new WaitingPiece(item, from, workArea, scale));
        }

        Started?.Invoke();
    }

    public ClothesShowLook? Step()
    {
        CollectMoment? moment = _flight?.Now;
        if (moment is null && _waiting.TryDequeue(out WaitingPiece? next))
        {
            _item = next.Item;
            _flight = new CollectFlight(next.From, next.WorkArea, next.Scale, animations, time, settings);
            moment = _flight.Now;
        }

        return moment is null || _item is null
            ? null
            : new ClothesShowLook(_item, moment.Frame, moment.Center, moment.CornerOfFrame(SpriteFacts.ClothesShowCenterX, SpriteFacts.ClothesShowCenterY));
    }
}

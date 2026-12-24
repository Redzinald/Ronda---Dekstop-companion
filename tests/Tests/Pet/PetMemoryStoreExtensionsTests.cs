using Core.Clothes;
using Core.Feeding;
using Core.Pet;
using Core.Settings;
using Core.Shop;

using Tests.Stats;

namespace Tests.Pet;

public class PetMemoryStoreExtensionsTests
{
    [Fact]
    public void ChangesWhatIsSavedNowInOneSave()
    {
        FakePetMemoryStore store = new(new PetMemory { Bones = 3 });
        store.Save(store.Saved with { Bones = 5 });

        PetMemory changed = store.Change(memory => memory with { Bones = memory.Bones + 1 });

        Assert.Equal(6, changed.Bones);
        Assert.Same(changed, store.Saved);
        Assert.Equal(2, store.Saves);
    }

    [Fact]
    public void FeaturesSavingInTurnKeepEachOthersChanges()
    {
        MeterScene scene = new();
        FakePetMemoryStore store = scene.Store;
        Wardrobe wardrobe = new(store, new RondaSettings());
        Bones bones = new(store);
        Hunger hunger = scene.Hunger;
        DateTimeOffset fed = scene.Time.GetUtcNow();
        ClothesItem beanie = new(ClothesPiece.Beanie, wardrobe.ColourOf(ClothesPiece.Beanie));

        bones.Add(4);
        hunger.Ate();
        wardrobe.Receive(ClothesPiece.Scarf);
        wardrobe.TakeAllOff();
        wardrobe.PutOnOrTakeOff(ClothesPiece.Beanie);
        scene.Meters.SetForDebugging(energy: 40, mood: 30);
        bones.Add(2);

        Assert.Equal(6, store.Saved.Bones);
        Assert.Equal(fed, store.Saved.LastMealAt);
        Assert.Equal([ClothesPiece.Scarf], store.Saved.Bought);
        Assert.Equal([beanie], store.Saved.Wears);
        Assert.Equal((40, 30), (store.Saved.Meters?.Energy, store.Saved.Meters?.Mood));
    }

    [Fact]
    public void EveryFeatureKeepsWhatAnotherSavedJustBefore()
    {
        MeterScene scene = new();
        FakePetMemoryStore store = scene.Store;
        Wardrobe wardrobe = new(store, new RondaSettings());
        Bones bones = new(store);
        Action[] saves =
        [
            () => bones.Add(1),
            scene.Hunger.Ate,
            () => wardrobe.Receive(ClothesPiece.Scarf),
            () => wardrobe.PutOnOrTakeOff(ClothesPiece.Beanie),
            () => scene.Meters.SetForDebugging(energy: 40, mood: 30),
        ];

        foreach (Action save in saves)
        {
            PetMemory before = store.Saved with { LastMealAt = scene.Time.GetUtcNow() - TimeSpan.FromHours(9) };
            store.Save(before);
            int saved = store.Saves;

            save();

            Assert.Equal(saved + 1, store.Saves);
            Assert.True(ChangedParts(before, store.Saved) <= 1);
        }
    }

    private static int ChangedParts(PetMemory before, PetMemory after)
    {
        bool[] changed =
        [
            before.LastMealAt != after.LastMealAt,
            !before.Wears.SequenceEqual(after.Wears),
            !before.Bought.SequenceEqual(after.Bought),
            before.Bones != after.Bones,
            before.Meters != after.Meters,
        ];
        return changed.Count(each => each);
    }
}

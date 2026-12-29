using Core.Clothes;
using Core.Pet;
using Core.Saving;
using Core.Settings;
using Core.Shop;
using Core.Stats;
using Core.Tricks;

namespace Tests.Saving;

public sealed class JsonPetMemoryStoreTests : IDisposable
{
    private const string PetFile = "pet.json";
    private const string PreviousFile = "pet.json.previous";
    private const string FirstKeptCopy = "pet.json.unreadable-1";
    private const string SecondKeptCopy = "pet.json.unreadable-2";
    private const string CutOff = "{ \"bones\": 12, \"bou";
    private const string FromANewerBuild = "{ \"bones\": 12, \"bought\": [ \"JetPack\" ] }";
    private const string TwelveBones = "{ \"bones\": 12 }";

    private readonly TempSaveFolder _folder = new();

    public void Dispose()
    {
        _folder.Dispose();
    }

    [Fact]
    public void StartsFromNothingWhenNothingWasSaved()
    {
        Assert.Equal(0, _folder.OpenPet().Load().Bones);
        Assert.Empty(_folder.Files);
    }

    [Fact]
    public void ReadsAndWritesTheSameFormat()
    {
        const string Saved = """
            {
              "lastMealAt": "2026-12-24T09:30:00+00:00",
              "hungryAt": "2026-12-24T14:30:00+00:00",
              "wears": [
                {
                  "piece": "Beanie",
                  "colour": "Mustard"
                }
              ],
              "bought": [
                "Scarf"
              ],
              "toysBought": [
                "TennisBall"
              ],
              "toy": "TennisBall",
              "coat": "Silver",
              "tricks": [
                "RollOver"
              ],
              "failedTries": {
                "Kiss": 2
              },
              "bones": 7,
              "snacks": 6,
              "boneProgress": 0.4,
              "bonesTakenOn": "2026-12-24",
              "bonesTakenThatDay": 5,
              "presentsGivenUpToBond": 10,
              "dailyParcelAt": null,
              "dailyParcelTakenOn": "2026-12-24",
              "meters": {
                "at": "2026-12-24T10:00:00+00:00",
                "cameOn": "2026-12-23",
                "energy": 81.5,
                "isCrashed": false,
                "mood": 60,
                "bondWhenLastCaredFor": 12,
                "lastCaredForOn": "2026-12-24",
                "bondGainedThatDay": 1.8,
                "caredForThatDayWith": [
                  "Meal",
                  "Trick"
                ],
                "missedDays": 0,
                "lastUsedAt": "2026-12-24T09:59:00+00:00",
                "mealWaitedFor": "00:10:00",
                "doneLately": [
                  {
                    "care": "Trick",
                    "trick": "RollOver",
                    "times": 2,
                    "lastAt": "2026-12-24T09:40:00+00:00"
                  }
                ],
                "lastCare": "Meal",
                "lastCareAt": "2026-12-24T09:30:00+00:00"
              }
            }
            """;
        _folder.Write(PetFile, Saved);
        JsonPetMemoryStore store = _folder.OpenPet();

        PetMemory memory = store.Load();
        store.Save(memory);

        Assert.Equal([new ClothesItem(ClothesPiece.Beanie, ClothesColour.Mustard)], memory.Wears);
        Assert.Equal([ClothesPiece.Scarf], memory.Bought);
        Assert.Equal(Coat.Silver, memory.Coat);
        Assert.Equal([Trick.RollOver], memory.Tricks);
        Assert.Equal(2, memory.FailedTries[Trick.Kiss]);
        Assert.Equal(Care.Meal, memory.Meters?.LastCare);
        Assert.Equal(Saved.ReplaceLineEndings(), _folder.Read(PetFile).ReplaceLineEndings());
    }

    [Fact]
    public void ReadsASaveFromBeforePresentsCameWithTheBond()
    {
        _folder.Write(PetFile, """{ "bones": 7, "nextPresentAt": "2026-12-30T17:00:08+00:00", "meters": { "energy": 81.5, "bondWhenLastCaredFor": 67.5, "bondGainedThatDay": 7.5 } }""");

        PetMemory memory = _folder.OpenPet().Load();

        Assert.Equal(7, memory.Bones);
        Assert.Equal(67.5, memory.Meters?.BondWhenLastCaredFor);
        Assert.Empty(memory.Meters!.CaredForThatDayWith);
        Assert.Empty(memory.Meters.DoneLately);
        Assert.Equal(0, memory.PresentsGivenUpToBond);
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData(CutOff)]
    [InlineData(FromANewerBuild)]
    public void KeepsAnUnreadableFileAsideBeforeStartingFromNothing(string unreadable)
    {
        _folder.Write(PetFile, unreadable);

        AddABone(_folder.OpenPet());

        Assert.Equal(unreadable, _folder.Read(FirstKeptCopy));
        Assert.Equal(1, _folder.OpenPet().Load().Bones);
    }

    [Fact]
    public void KeepsEveryUnreadableFileUnderItsOwnName()
    {
        _folder.Write(FirstKeptCopy, FromANewerBuild);
        _folder.Write(PetFile, CutOff);

        AddABone(_folder.OpenPet());

        Assert.Equal(FromANewerBuild, _folder.Read(FirstKeptCopy));
        Assert.Equal(CutOff, _folder.Read(SecondKeptCopy));
    }

    [Theory]
    [InlineData("")]
    [InlineData(CutOff)]
    public void GoesOnFromTheSaveBeforeWhenTheLastOneIsUnreadable(string unreadable)
    {
        JsonPetMemoryStore store = _folder.OpenPet();
        AddABone(store);
        AddABone(store);
        _folder.Write(PetFile, unreadable);

        JsonPetMemoryStore next = _folder.OpenPet();

        Assert.Equal(1, next.Load().Bones);
        AddABone(next);
        Assert.Equal(2, _folder.OpenPet().Load().Bones);
        Assert.Equal(unreadable, _folder.Read(FirstKeptCopy));
    }

    [Fact]
    public void GoesOnFromTheSaveBeforeWhenTheLastOneIsMissing()
    {
        _folder.Write(PreviousFile, TwelveBones);

        Assert.Equal(12, _folder.OpenPet().Load().Bones);
    }

    [Fact]
    public void AFailedSaveIsMadeGoodByTheNextFeatureThatSaves()
    {
        _folder.Write(PetFile, TwelveBones);
        JsonPetMemoryStore store = _folder.OpenPet();
        Bones bones = new(store);
        Wardrobe wardrobe = new(store, new RondaSettings());

        using (_folder.Lock(PetFile))
        {
            Assert.True(bones.TrySpend(3));
            wardrobe.Receive(ClothesPiece.Scarf);
        }

        Assert.Equal(TwelveBones, _folder.Read(PetFile));
        wardrobe.PutOnOrTakeOff(ClothesPiece.Beanie);

        PetMemory saved = _folder.OpenPet().Load();
        Assert.Equal(9, saved.Bones);
        Assert.Equal([ClothesPiece.Scarf], saved.Bought);
    }

    [Fact]
    public void AFailedSaveIsTriedAgain()
    {
        _folder.Write(PetFile, TwelveBones);
        JsonPetMemoryStore store = _folder.OpenPet();
        Assert.Equal(12, store.Load().Bones);
        using (_folder.Lock(PetFile))
        {
            AddABone(store);
            store.SaveUnsaved();
        }

        store.SaveUnsaved();

        Assert.Equal(13, _folder.OpenPet().Load().Bones);
    }

    [Fact]
    public void GoesOnWhenWritingIsNotAllowed()
    {
        JsonPetMemoryStore store = _folder.OpenPet();
        string blocked = _folder.FileAt(PetFile + ".new");
        _ = Directory.CreateDirectory(blocked);
        AddABone(store);
        Directory.Delete(blocked);

        AddABone(store);

        Assert.Equal(2, _folder.OpenPet().Load().Bones);
    }

    [Fact]
    public async Task WaitsAtTheStartForAFileThatIsLockedForAMoment()
    {
        _folder.Write(PetFile, TwelveBones);
        FileStream locked = _folder.Lock(PetFile);
        Task unlocks = Task.Run(async () =>
        {
            await Task.Delay(100);
            await locked.DisposeAsync();
        });

        JsonPetMemoryStore store = _folder.OpenPet(wait: TimeSpan.FromMinutes(1));

        Assert.Equal(12, store.Load().Bones);
        await unlocks;
        AddABone(store);
        Assert.Equal(13, _folder.OpenPet().Load().Bones);
    }

    [Fact]
    public void NeverSavesOverAFileItCouldNotReadAtTheStart()
    {
        _folder.Write(PetFile, TwelveBones);
        JsonPetMemoryStore store = _folder.OpenPet();
        using (_folder.Lock(PetFile))
        {
            Assert.Equal(0, store.Load().Bones);
        }

        AddABone(store);
        store.SaveUnsaved();

        Assert.Equal(1, store.Load().Bones);
        Assert.Equal(TwelveBones, _folder.Read(PetFile));
        Assert.Equal([PetFile], _folder.Files);
    }

    [Fact]
    public void ShowsTheSaveBeforeWhileTheLastOneStaysLocked()
    {
        _folder.Write(PreviousFile, "{ \"bones\": 11 }");
        _folder.Write(PetFile, TwelveBones);
        JsonPetMemoryStore store = _folder.OpenPet();
        using (_folder.Lock(PetFile))
        {
            Assert.Equal(11, store.Load().Bones);
        }

        AddABone(store);

        Assert.Equal(TwelveBones, _folder.Read(PetFile));
    }

    [Theory]
    [InlineData(TwelveBones, 13)]
    [InlineData(CutOff, 1)]
    public void ASecondCopyLeavesTheFilesAsTheyAre(string saved, int bonesAfterOneMore)
    {
        _folder.Write(PetFile, saved);
        JsonPetMemoryStore store = _folder.OpenPet(isReadOnly: true);

        AddABone(store);

        Assert.Equal(bonesAfterOneMore, store.Load().Bones);
        Assert.Equal(saved, _folder.Read(PetFile));
        Assert.Equal([PetFile], _folder.Files);
    }

    private static void AddABone(JsonPetMemoryStore store)
    {
        _ = store.Change(memory => memory with { Bones = memory.Bones + 1 });
    }
}

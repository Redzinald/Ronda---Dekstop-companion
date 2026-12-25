using Core.Clothes;
using Core.Ground;
using Core.Pet;

namespace Core.ClothesCollect;

public record WaitingPiece(ClothesItem Item, Coordinates From, SpaceWithoutTaskbar WorkArea, double Scale, bool MakesHimBark);

using Avalonia.Media;

using Core.Clothes;

namespace App.Controls;

public record DogLook(IImage Body, Outfit Outfit, IReadOnlyList<ClothesLayer> Clothes);

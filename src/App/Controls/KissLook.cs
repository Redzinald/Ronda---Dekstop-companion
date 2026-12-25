using App.Services;

using Core.Tricks;

namespace App.Controls;

public record KissLook(IReadOnlyList<KissDraw> Draws, KissPictures Pictures, double Scaling);

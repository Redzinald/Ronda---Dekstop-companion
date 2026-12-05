using Avalonia.Controls;
using Avalonia.Media;

using Core.Pet;

namespace App.Extensions;

public static class FacingExtensions
{
    public static void ShowFacing(this Control sprite, Facing facing)
    {
        bool mirrored = facing == Facing.Right;
        if (mirrored != (sprite.RenderTransform is not null))
        {
            sprite.RenderTransform = mirrored ? new ScaleTransform(-1, 1) : null;
        }
    }
}

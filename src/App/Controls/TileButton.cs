using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace App.Controls;

public class TileButton : Button
{
    public static readonly StyledProperty<IImage?> PictureProperty =
        AvaloniaProperty.Register<TileButton, IImage?>(nameof(Picture));

    public static readonly StyledProperty<bool> HasStripProperty =
        AvaloniaProperty.Register<TileButton, bool>(nameof(HasStrip), defaultValue: true);

    public IImage? Picture
    {
        get => GetValue(PictureProperty);
        set => SetValue(PictureProperty, value);
    }

    public bool HasStrip
    {
        get => GetValue(HasStripProperty);
        set => SetValue(HasStripProperty, value);
    }
}

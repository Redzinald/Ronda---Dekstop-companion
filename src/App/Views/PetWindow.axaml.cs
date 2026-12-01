using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform;

using Core.Ground;
using Core.Pet;

namespace App.Views;

public partial class PetWindow : Window
{
    public PetWindow()
    {
        InitializeComponent();
        StandOnGround();
    }

    // Runs before the window is shown, so he never flashes somewhere else first.
    // Core decides where he stands; this only passes it the screen and moves the window.
    private void StandOnGround()
    {
        Screen? screen = Screens.Primary;
        if (screen is null)
        {
            return;
        }

        Measure(Size.Infinity);
        PixelSize size = PixelSize.FromSize(DesiredSize, screen.Scaling);
        PixelRect area = screen.WorkingArea;

        Coordinates position = GroundPlacement.StartPosition(
            new SpaceWithoutTaskbar(area.X, area.Y, area.Width, area.Height),
            new DogWindowDimensions(size.Width, size.Height));

        Position = new PixelPoint(position.X, position.Y);
    }
}

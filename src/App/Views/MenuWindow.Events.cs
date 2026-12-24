using Avalonia.Controls;
using Avalonia.Input;

using App.Extensions;

namespace App.Views;

public partial class MenuWindow
{
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            _menu.Close();
            e.Handled = true;
        }
#if DEBUG
        else if (e.Key == Key.T)
        {
            _viewModel.SwitchDayAndNightCommand.Execute(null);
            e.Handled = true;
        }
        else if (e.Key == Key.B)
        {
            _viewModel.Shop.AddDebugBonesCommand.Execute(null);
            e.Handled = true;
        }
        else if (e.Key == Key.S)
        {
            _viewModel.Stats.SetNextDebugStatsCommand.Execute(null);
            e.Handled = true;
        }
        else if (e.Key == Key.C && _pet.DogScreen is { } screen)
        {
            _viewModel.CollectDebugBone(_pet.DogPosition, _pet.DogDimensions, screen.ToSpaceWithoutTaskbar());
            e.Handled = true;
        }
#endif

        base.OnKeyDown(e);
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        if (e.CloseReason == WindowCloseReason.WindowClosing && !e.IsProgrammatic)
        {
            e.Cancel = true;
            _menu.Close();
        }

        base.OnClosing(e);
    }
}

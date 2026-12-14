using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

using Microsoft.Extensions.DependencyInjection;

using App.Services;
using App.Views;

using Core.Sound;

namespace App;

public partial class App(IServiceProvider services) : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            services.GetRequiredService<FrameSounds>().Start();
            desktop.MainWindow = services.GetRequiredService<PetWindow>();
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void OnMuteClicked(object? sender, EventArgs e)
    {
        SoundChooser sounds = services.GetRequiredService<SoundChooser>();
        sounds.IsMuted = !sounds.IsMuted;
        if (sender is NativeMenuItem item)
        {
            item.IsChecked = sounds.IsMuted;
        }
    }

    private void OnQuitClicked(object? sender, EventArgs e)
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.Shutdown();
        }
    }
}

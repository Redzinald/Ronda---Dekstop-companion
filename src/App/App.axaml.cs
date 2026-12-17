using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

using Microsoft.Extensions.DependencyInjection;

using App.Services;
using App.ViewModels;
using App.Views;

using Core.Menu;

namespace App;

public partial class App(IServiceProvider services) : Application
{
    private SettingsWindow? _settingsWindow;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            DataContext = services.GetRequiredService<TrayViewModel>();
            services.GetRequiredService<FrameSounds>().Start();
            _ = services.GetRequiredService<LookAtYou>();   // he looks at you while the menu is open
            desktop.ShutdownMode = ShutdownMode.OnMainWindowClose;
            desktop.MainWindow = services.GetRequiredService<PetWindow>();
            services.GetRequiredService<MenuWindow>().RenderOnceOffScreen();
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void OnSettingsClicked(object? sender, EventArgs e)
    {
        if (_settingsWindow is null)
        {
            _settingsWindow = services.GetRequiredService<SettingsWindow>();
            _settingsWindow.Closed += (_, _) => _settingsWindow = null;
            _settingsWindow.Show();
        }

        _settingsWindow.Activate();
    }

    private void OnQuitClicked(object? sender, EventArgs e)
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.Shutdown();
        }
    }
}

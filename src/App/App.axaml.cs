using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

using Microsoft.Extensions.DependencyInjection;

using App.Services;
using App.ViewModels;
using App.Views;

using Core.BoneFetch;
using Core.Interfaces;
using Core.Menu;
using Core.Rope;
using Core.Settings;
using Core.Stats;
using Core.WindowGrab;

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
#if !DEBUG
            // Debug builds write the Run key only when the switch is flipped, so a dev build never starts with Windows by itself.
            services.GetRequiredService<StartWithWindows>().Apply();
#endif
            _ = services.GetRequiredService<LookAtYou>();
            _ = services.GetRequiredService<CareEffects>();
            services.GetRequiredService<MeterTicker>().Start();
            desktop.Exit += (_, _) =>
            {
                services.GetRequiredService<Meters>().Save();
                services.GetRequiredService<ISettingsStore>().SaveUnsaved();
            };
            desktop.ShutdownMode = ShutdownMode.OnMainWindowClose;
            desktop.MainWindow = services.GetRequiredService<PetWindow>();
            services.GetRequiredService<NoGravityWindow>().RenderOnceOffScreen();
            services.GetRequiredService<BallWindow>().RenderOnceOffScreen();
            services.GetRequiredService<DuckWindow>().RenderOnceOffScreen();
            services.GetRequiredService<SqueakLinesWindow>().RenderOnceOffScreen();
            services.GetRequiredService<MenuWindow>().RenderOnceOffScreen();
            services.GetRequiredService<BoneWindow>().RenderOnceOffScreen();
            services.GetRequiredService<ClothesCollectWindow>().RenderOnceOffScreen();
            services.GetRequiredService<SnackWindow>().RenderOnceOffScreen();
            services.GetRequiredService<SnackHintWindow>().RenderOnceOffScreen();
            services.GetRequiredService<KissWindow>().RenderOnceOffScreen();
            services.GetRequiredService<TrickSignWindow>().RenderOnceOffScreen();
            services.GetRequiredService<RavenWindow>().RenderOnceOffScreen();
            services.GetRequiredService<HandWindow>().RenderOnceOffScreen();
            services.GetRequiredService<RopeWindow>().RenderOnceOffScreen();
            services.GetRequiredService<BookWindow>().RenderOnceOffScreen();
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

    private void OnFetchBoneClicked(object? sender, EventArgs e)
    {
        services.GetRequiredService<BoneTrip>().SendNow();
    }

    private void OnBringPresentClicked(object? sender, EventArgs e)
    {
        services.GetRequiredService<BoneTrip>().SendNow(forPresent: true);
    }

    private void OnGrabWindowClicked(object? sender, EventArgs e)
    {
        services.GetRequiredService<WindowTrip>().SendNow();
    }

    private void OnQuitClicked(object? sender, EventArgs e)
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.Shutdown();
        }
    }
}

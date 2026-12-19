using Avalonia;

using Microsoft.Extensions.DependencyInjection;

using App.Services;
using App.ViewModels;
using App.Views;

using Core.Animation;
using Core.DragAndDrop;
using Core.Feeding;
using Core.Ground;
using Core.Interfaces;
using Core.Menu;
using Core.Menu.Scene;
using Core.Pet;
using Core.Settings;
using Core.Sound;
using Core.Wander;

using Platform.Windows;

namespace App;

sealed class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args) => BuildAvaloniaApp()
        .StartWithClassicDesktopLifetime(args);

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure(() => new App(CreateServices()))
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont()
            .LogToTrace();

    private static ServiceProvider CreateServices()
    {
        ServiceCollection services = new();

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(Random.Shared);
        services.AddSingleton<RondaSettings>();
        services.AddSingleton<ISettingsStore, JsonSettingsStore>();
        services.AddSingleton<CurrentUserSettings>();
        services.AddSingleton<StartWithWindows>();
        services.AddSingleton<PetStateMachine>();
        services.AddSingleton<Turning>();
        services.AddSingleton<Drag>();
        services.AddSingleton<Fall>();
        services.AddSingleton<GrabAndDrop>();
        services.AddSingleton<PetMenu>();
        services.AddSingleton<MenuNavigation>();
        services.AddSingleton<LookAtYou>();
        services.AddSingleton<DayNightClock>();
        services.AddSingleton<LivingScene>();
        services.AddSingleton<SceneClock>();
        services.AddSingleton<ScenePictures>();
        services.AddSingleton<SceneViewModel>();
        services.AddSingleton<RefreshLoop>();
        services.AddSingleton<SpriteLoader>();
        services.AddSingleton(_ => ClipCatalog.Parse(AssetFiles.ReadText("Sprites/ronda_anim.json")));
        services.AddSingleton<ClipPlayer>();
        services.AddSingleton<TickSchedule>();
        services.AddSingleton<WalkPlanner>();
        services.AddSingleton<Wandering>();
        services.AddSingleton<Feeding>();
        services.AddSingleton<FrameTicker>();
        services.AddSingleton<ClickThroughWatcher>();
        services.AddSingleton<SoundLoader>();
        services.AddSingleton(_ => SoundCatalog.Parse(AssetFiles.ReadText("Sounds/sounds.json")));
        services.AddSingleton<QuietTimes>();
        services.AddSingleton<SoundChooser>();
        services.AddSingleton<SoundPlayer>();
        services.AddSingleton<FrameSounds>();
        services.AddSingleton<OptionsViewModel>();
        services.AddSingleton<PetWindow>();
        services.AddSingleton<MenuViewModel>();
        services.AddSingleton<MenuWindow>();
        services.AddSingleton<TrayViewModel>();
        services.AddTransient<SettingsViewModel>();
        services.AddTransient<SettingsWindow>();

        if (OperatingSystem.IsWindows())
        {
            services.AddSingleton<IScreenRefresh, DwmScreenRefresh>();
            services.AddSingleton<IPreciseTimer, WindowsPreciseTimer>();
            services.AddSingleton<IMouseCursor, WindowsMouseCursor>();
            services.AddSingleton<IClickThrough, WindowsClickThrough>();
            services.AddSingleton<ISoundOutput, WindowsSoundOutput>();
            services.AddSingleton<ISystemAnimations, WindowsSystemAnimations>();
            services.AddSingleton<IAutostart, RegistryAutostart>();
            services.AddSingleton<IForegroundApp, WindowsForegroundApp>();
            services.AddSingleton<IMicrophone, WindowsMicrophone>();
        }

        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });
    }
}

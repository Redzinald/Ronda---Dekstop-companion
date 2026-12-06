using Avalonia;

using Microsoft.Extensions.DependencyInjection;

using App.Services;
using App.Views;

using Core.Abstractions;
using Core.Animation;
using Core.Ground;
using Core.Pet;
using Core.Settings;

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
        services.AddSingleton<Turning>();
        services.AddSingleton<Drag>();
        services.AddSingleton<Fall>();
        services.AddSingleton<GrabAndDrop>();
        services.AddSingleton<RefreshLoop>();
        services.AddSingleton<SpriteLoader>();
        services.AddSingleton(_ => ClipCatalog.Parse(SpriteLoader.ReadAnimationData()));
        services.AddSingleton<ClipPlayer>();
        services.AddSingleton<FrameTicker>();
        services.AddSingleton<ClickThroughWatcher>();
        services.AddSingleton<PetWindow>();

        if (OperatingSystem.IsWindows())
        {
            services.AddSingleton<IScreenRefresh, DwmScreenRefresh>();
            services.AddSingleton<IMouseCursor, WindowsMouseCursor>();
            services.AddSingleton<IClickThrough, WindowsClickThrough>();
        }

        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });
    }
}

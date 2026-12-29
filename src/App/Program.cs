using Avalonia;

using Microsoft.Extensions.DependencyInjection;

using App.Services;
using App.ViewModels;
using App.ViewModels.Clothes;
using App.ViewModels.Shop;
using App.ViewModels.Stats;
using App.ViewModels.Tricks;
using App.Views;

using Core.Animation;
using Core.Attention;
using Core.BoneCollect;
using Core.BoneFetch;
using Core.BowlFetch;
using Core.Clothes;
using Core.ClothesCollect;
using Core.DragAndDrop;
using Core.Duck;
using Core.Feeding;
using Core.Ground;
using Core.Hiding;
using Core.Interfaces;
using Core.Menu;
using Core.Menu.Scene;
using Core.NoGravity;
using Core.Pet;
using Core.Petting;
using Core.Play;
using Core.Presents;
using Core.Rest;
using Core.Rope;
using Core.Rulebook;
using Core.Saving;
using Core.Settings;
using Core.Shop;
using Core.Snacks;
using Core.Sound;
using Core.Startup;
using Core.Stats;
using Core.Tricks;
using Core.Wander;
using Core.WindowGrab;

using Platform.Windows;

namespace App;

sealed class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        using RunningCopy copy = new("Ronda is running", args);
        if (copy.MayStart)
        {
            _ = Build(copy.MaySave).StartWithClassicDesktopLifetime(args);
        }
    }

    public static AppBuilder BuildAvaloniaApp() => Build(maySave: false);

    private static AppBuilder Build(bool maySave)
        => AppBuilder.Configure(() => new App(CreateServices(maySave)))
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont()
            .LogToTrace();

    private static ServiceProvider CreateServices(bool maySave)
    {
        string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        ServiceCollection services = new();

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(Random.Shared);
        services.AddSingleton<RondaSettings>();
        services.AddSingleton(new SaveFolder(Path.Combine(appData, "Ronda"), IsReadOnly: !maySave));
        services.AddSingleton<ISettingsStore, JsonSettingsStore>();
        services.AddSingleton<IPetMemoryStore, JsonPetMemoryStore>();
        services.AddSingleton<CurrentUserSettings>();
        services.AddSingleton<StartWithWindows>();
        services.AddSingleton<PetStateMachine>();
        services.AddSingleton<Turning>();
        services.AddSingleton<Drag>();
        services.AddSingleton<Fall>();
        services.AddSingleton<BoneSpot>();
        services.AddSingleton<RopeSpot>();
        services.AddSingleton<DuckSpot>();
        services.AddSingleton<GrabAndDrop>();
        services.AddSingleton<PetMenu>();
        services.AddSingleton<MenuNavigation>();
        services.AddSingleton<LookAtYou>();
        services.AddSingleton<DayNightClock>();
        services.AddSingleton<LivingScene>();
        services.AddSingleton<SceneClock>();
        services.AddSingleton<ScenePictures>();
        services.AddSingleton<SceneViewModel>();
        services.AddTransient<RefreshLoop>();
        services.AddSingleton<SpriteLoader>();
        services.AddSingleton<ClothesLoader>();
        services.AddSingleton<DogDresser>();
        services.AddSingleton(_ => KissShow.Parse(AssetFiles.ReadText("Sprites/kiss/kiss.json")));
        services.AddSingleton(each => ClipCatalog.Parse(AssetFiles.ReadText("Sprites/ronda_anim.json")).With(PuppyClips.All).With(each.GetRequiredService<KissShow>().Clips));
        services.AddSingleton<ClipPlayer>();
        services.AddSingleton<TickSchedule>();
        services.AddSingleton<WalkPlanner>();
        services.AddSingleton<Wandering>();
        services.AddSingleton<Hunger>();
        services.AddSingleton(_ => ClothesOverlays.Parse(AssetFiles.ReadText("Sprites/wear.json")));
        services.AddSingleton<Wardrobe>();
        services.AddSingleton(each => new CoatChoice(each.GetRequiredService<IPetMemoryStore>(), AssetFiles.Exists("Sprites/strips_silver/idle_loop.png")));
        services.AddTransient<RowPager>();
        services.AddSingleton<ClothesBrowser>();
        services.AddSingleton<Bones>();
        services.AddSingleton<ShopStall>();
        services.AddSingleton<ToyBox>();
        services.AddSingleton<ToyInPlay>();
        services.AddSingleton<ToyStall>();
        services.AddSingleton<SnackStock>();
        services.AddSingleton<SnackOrder>();
        services.AddSingleton<StallPieces>();
        services.AddSingleton<EnergyBar>();
        services.AddSingleton<Meters>();
        services.AddSingleton<MenuTiles>();
        services.AddSingleton<CareEffects>();
        services.AddSingleton<CurrentStats>();
        services.AddSingleton<DebugStats>();
        services.AddSingleton<MeterTicker>();
        services.AddSingleton<Feeding>();
        services.AddSingleton<Stroking>();
        services.AddSingleton<CursorPetting>();
        services.AddSingleton<PettingWatcher>();
        services.AddSingleton<KnownTricks>();
        services.AddSingleton<Performing>();
        services.AddSingleton<Kissing>();
        services.AddSingleton<Stumble>();
        services.AddSingleton<Raven>();
        services.AddSingleton(_ => SignShow.Parse(AssetFiles.ReadText("Sprites/trick_sign.json")));
        services.AddSingleton<TrickSign>();
        services.AddSingleton<PawShaking>();
        services.AddSingleton<HighFive>();
        services.AddSingleton<WallFlipPlanner>();
        services.AddSingleton<WallFlip>();
        services.AddSingleton<TeachChance>();
        services.AddSingleton<Teaching>();
        services.AddSingleton<TrickBoard>();
        services.AddSingleton<TrickPager>();
        services.AddSingleton<SnackAim>();
        services.AddSingleton<Biscuit>();
        services.AddSingleton<Snacking>();
        services.AddSingleton<SnackOffer>();
        services.AddSingleton<Resting>();
        services.AddSingleton<Tiredness>();
        services.AddSingleton<WalkToSpot>();
        services.AddSingleton<ComingToYou>();
        services.AddSingleton<FrameSteps>();
        services.AddSingleton<Ball>();
        services.AddSingleton<BallPlay>();
        services.AddSingleton<CatchPlanner>();
        services.AddSingleton<Fetch>();
        services.AddSingleton<ThrowWait>();
        services.AddSingleton<BallPutAway>();
        services.AddSingleton<BoneShow>();
        services.AddSingleton<BoneCollecting>();
        services.AddSingleton<ClothesShow>();
        services.AddSingleton<BookShow>();
        services.AddSingleton<BookPainter>();
        services.AddSingleton<BoneClock>();
        services.AddSingleton<PresentSchedule>();
        services.AddSingleton<PresentOpening>();
        services.AddSingleton<BoneTrip>();
        services.AddSingleton<TugRope>();
        services.AddSingleton<TugOfWar>();
        services.AddSingleton<RopeTrip>();
        services.AddSingleton(each => new DuckShape(each.GetRequiredService<SpriteLoader>().SolidPixelsOf(DuckWindow.PictureFile)));
        services.AddSingleton<SqueakyDuck>();
        services.AddSingleton<SqueakLines>();
        services.AddSingleton<DuckPlay>();
        services.AddSingleton<DuckTrip>();
        services.AddSingleton<Playing>();
        services.AddSingleton<BowlTrip>();
        services.AddSingleton<WindowGrabPlanner>();
        services.AddSingleton<WindowInTeeth>();
        services.AddSingleton<WindowGrabClock>();
        services.AddSingleton<WindowTrip>();
        services.AddSingleton(_ => FloatClipCatalog.Parse(AssetFiles.ReadText("Sprites/no_gravity.json")));
        services.AddSingleton<FloatEffects>();
        services.AddSingleton<FloatingBody>();
        services.AddSingleton<Flight>();
        services.AddSingleton<ScruffSwing>();
        services.AddSingleton<NoGravityTrip>();
        services.AddSingleton<FrameTicker>();
        services.AddSingleton<ClickThroughWatcher>();
        services.AddSingleton<AlwaysOnTopWatcher>();
        services.AddSingleton<FullscreenFinder>();
        services.AddSingleton<FullscreenHiding>();
        services.AddSingleton<FullscreenWatcher>();
        services.AddSingleton<SoundLoader>();
        services.AddSingleton(each => SoundCatalog.Parse(AssetFiles.ReadText("Sounds/sounds.json")).With(each.GetRequiredService<KissShow>().Cues));
        services.AddSingleton<QuietTimes>();
        services.AddSingleton<SoundChooser>();
        services.AddSingleton<SoundPlayer>();
        services.AddSingleton<FrameSounds>();
        services.AddSingleton<OptionsViewModel>();
        services.AddSingleton<ClothesPictures>();
        services.AddSingleton<MenuDogFactory>();
        services.AddSingleton<ClothesViewModel>();
        services.AddSingleton<ShopViewModel>();
        services.AddSingleton<StallPictures>();
        services.AddSingleton<ShopFrontViewModel>();
        services.AddSingleton<ToyPictures>();
        services.AddSingleton<ToysViewModel>();
        services.AddSingleton<StatsViewModel>();
        services.AddSingleton<PetWindow>();
        services.AddSingleton<FloatSheets>();
        services.AddSingleton<NoGravityWindow>();
        services.AddSingleton<BallWindow>();
        services.AddSingleton<DuckWindow>();
        services.AddSingleton<SqueakLinesWindow>();
        services.AddSingleton<BoneWindow>();
        services.AddSingleton<ClothesCollectWindow>();
        services.AddSingleton<BookWindow>();
        services.AddSingleton<SnackWindow>();
        services.AddSingleton<SnackHintWindow>();
        services.AddSingleton<KissPictures>();
        services.AddSingleton<KissWindow>();
        services.AddSingleton<TrickSignWindow>();
        services.AddSingleton<RavenWindow>();
        services.AddSingleton<HandWindow>();
        services.AddSingleton<RopeWindow>();
        services.AddSingleton<MenuIcons>();
        services.AddSingleton<TrickPhotos>();
        services.AddSingleton<TricksViewModel>();
        services.AddSingleton<CareViewModel>();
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
            services.AddSingleton<IEscapeKey, WindowsEscapeKey>();
            services.AddSingleton<IRightClicks, WindowsRightClicks>();
            services.AddSingleton<IIdleMonitor, WindowsIdleMonitor>();
            services.AddSingleton<IClickThrough, WindowsClickThrough>();
            services.AddSingleton<IAlwaysOnTop, WindowsAlwaysOnTop>();
            services.AddSingleton<ISoundOutput, WindowsSoundOutput>();
            services.AddSingleton<ISystemAnimations, WindowsSystemAnimations>();
            services.AddSingleton<IAutostart, RegistryAutostart>();
            services.AddSingleton<IForegroundApp, WindowsForegroundApp>();
            services.AddSingleton<IAppWindows, WindowsAppWindows>();
            services.AddSingleton<IMicrophone, WindowsMicrophone>();
        }

        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });
    }
}

using Core.Animation;
using Core.Clothes;
using Core.Energy;
using Core.Menu.Scene;
using Core.Petting;
using Core.Play;
using Core.Stats;
using Core.Tricks;
using Core.Wander;

namespace Core.Settings;

public record RondaSettings
{
    public double Gravity { get; init; } = 1500;

    public TimeSpan CursorCheckInterval { get; init; } = TimeSpan.FromMilliseconds(30);

    public TimeSpan AlwaysOnTopCheckInterval { get; init; } = TimeSpan.FromSeconds(1);

    public int PixelDiffOnDragTurn { get; init; } = 4;

    public int DragStartDistance { get; init; } = 2;

    public TimeSpan ClickMaxDuration { get; init; } = TimeSpan.FromMilliseconds(250);

    public TimeSpan DoubleClickWithin { get; init; } = TimeSpan.FromMilliseconds(300);

    public TimeSpan MenuPopIn { get; init; } = TimeSpan.FromSeconds(0.32);

    public TimeSpan MenuPopOut { get; init; } = TimeSpan.FromSeconds(0.18);

    public TimeSpan MenuPopLongestFrame { get; init; } = TimeSpan.FromMilliseconds(50);

    public double MenuPopStartScale { get; init; } = 0.2;

    public CubicBezier MenuPopEasing { get; init; } = new(0.2, 1.5, 0.4, 1);

    public bool CloseMenuOnDrag { get; init; } = true;

    public TimeOnly NightStarts { get; init; } = new(20, 0);

    public TimeOnly NightEnds { get; init; } = new(7, 0);

    public TimeSpan DayNightCheckInterval { get; init; } = TimeSpan.FromMinutes(1);

    public SceneSettings Scene { get; init; } = new();

    public TimeSpan ClothesSlide { get; init; } = TimeSpan.FromSeconds(0.25);

    public IReadOnlySet<ClothesPiece> StartingClothes { get; init; } = new HashSet<ClothesPiece> { ClothesPiece.Collar, ClothesPiece.TrailBoots, ClothesPiece.Beanie };

    public IReadOnlyDictionary<ClothesPiece, int> ClothesPrices { get; init; } = new Dictionary<ClothesPiece, int>
    {
        [ClothesPiece.Bandana] = 2,
        [ClothesPiece.Scarf] = 2,
        [ClothesPiece.Cone] = 2,
        [ClothesPiece.Visor] = 2,
        [ClothesPiece.BowTie] = 3,
        [ClothesPiece.RainBoots] = 3,
        [ClothesPiece.Box] = 3,
        [ClothesPiece.Collar] = 3,
        [ClothesPiece.TrailBoots] = 3,
        [ClothesPiece.Beanie] = 4,
        [ClothesPiece.PartyHat] = 4,
        [ClothesPiece.DogTags] = 4,
        [ClothesPiece.SilkTie] = 4,
        [ClothesPiece.TuxedoBowTie] = 4,
        [ClothesPiece.PropellerHat] = 5,
        [ClothesPiece.NewYearGlasses] = 5,
        [ClothesPiece.HiVisVest] = 5,
        [ClothesPiece.Harness] = 5,
        [ClothesPiece.CombatBoots] = 5,
        [ClothesPiece.SocksAndSlides] = 5,
        [ClothesPiece.PufferVest] = 6,
        [ClothesPiece.Raincoat] = 6,
        [ClothesPiece.TwoToneShoes] = 6,
        [ClothesPiece.SixSevenGlasses] = 6,
        [ClothesPiece.Plunger] = 6,
        [ClothesPiece.MoonBoots] = 6,
        [ClothesPiece.Fedora] = 7,
        [ClothesPiece.CamoHelmet] = 7,
        [ClothesPiece.MoonHelmet] = 8,
        [ClothesPiece.BomberJacket] = 9,
        [ClothesPiece.Tracksuit] = 9,
        [ClothesPiece.HotDog] = 12,
        [ClothesPiece.CamoJacket] = 12,
        [ClothesPiece.ClassicSuit] = 12,
        [ClothesPiece.BananaPeel] = 13,
        [ClothesPiece.PinstripeSuit] = 15,
        [ClothesPiece.MoonSuit] = 18,
    };

    public double CostumeDiscount { get; init; } = 0.2;

    public int DebugBones { get; init; } = 10;

    public int EnergyHighAbove { get; init; } = 50;

    public int EnergyLowBelow { get; init; } = 20;

    public EnergyLevel TiredWalksLike { get; init; } = EnergyLevel.VeryLow;

    public int TiredYawnEveryFidgets { get; init; } = 2;

    public int TiredLiesDownEveryWalks { get; init; } = 3;

    public TimeSpan TiredLiesForMin { get; init; } = TimeSpan.FromSeconds(30);

    public TimeSpan TiredLiesForMax { get; init; } = TimeSpan.FromSeconds(60);

    public double EnergyAtFirst { get; init; } = 100;

    public double MoodAtFirst { get; init; } = 70;

    public double BondAtFirst { get; init; }

    public double EnergyPerMinuteWhilePcInUse { get; init; } = -0.2;

    public TimeSpan PcInUseWithin { get; init; } = TimeSpan.FromMinutes(3);

    public double EnergyPerMinuteWalking { get; init; } = -0.2;

    public double EnergyPerMinuteTugging { get; init; } = -30;

    public double EnergyPerMinuteWithDuck { get; init; } = -6;

    public double EnergyPerMinuteAsleep { get; init; } = 100.0 / 30;

    public double EnergyPerMinuteHidden { get; init; } = 0.5;

    public double CrashSleepsUntil { get; init; } = 50;

    public double EnergyPerBoneTrip { get; init; } = -0.5;

    public IReadOnlyDictionary<Care, double> EnergyFromCare { get; init; } = new Dictionary<Care, double>
    {
        [Care.Catch] = -2,
        [Care.Meal] = 10,
    };

    public IReadOnlyDictionary<Trick, double> EnergyFromTrick { get; init; } = new Dictionary<Trick, double>
    {
        [Trick.GivePaw] = -1,
        [Trick.Spin] = -2,
        [Trick.RollOver] = -5,
        [Trick.HighFive] = -1,
        [Trick.Backflip] = -5,
        [Trick.Kiss] = -5,
    };

    public IReadOnlyDictionary<Care, double> FoodUsedByCare { get; init; } = new Dictionary<Care, double>
    {
        [Care.Catch] = 1,
        [Care.Trick] = 1,
    };

    public TimeSpan MoodEmptyAfter { get; init; } = TimeSpan.FromHours(5.5);

    public IReadOnlyDictionary<Care, double> MoodFromCare { get; init; } = new Dictionary<Care, double>
    {
        [Care.Petting] = 25,
        [Care.Meal] = 30,
        [Care.Catch] = 10,
        [Care.Bone] = 3,
        [Care.Trick] = 8,
    };

    public double MoodFromTreat { get; init; } = 12;

    public double MoodFromSnack { get; init; } = 5;

    public double FoodFromSnack { get; init; } = 10;

    public IReadOnlyDictionary<Care, double> MoodKeptOnRepeat { get; init; } = new Dictionary<Care, double>
    {
        [Care.Petting] = 0.5,
        [Care.Catch] = 0.8,
        [Care.Trick] = 0.5,
        [Care.Snack] = 0.5,
    };

    public TimeSpan RepeatsWithin { get; init; } = TimeSpan.FromMinutes(30);

    public double MoodFromLateMeal { get; init; } = 15;

    public TimeSpan MealIsLateAfter { get; init; } = TimeSpan.FromHours(1);

    public double MoodFromGoodSleep { get; init; } = 10;

    public double MoodFromSeeingYouAgain { get; init; } = 40;

    public TimeSpan MissesYouAfter { get; init; } = TimeSpan.FromHours(6);

    public int MoodHighAbove { get; init; } = 70;

    public int FoodLowBelow { get; init; } = 20;

    public double DropsFasterWhenHungry { get; init; } = 1.5;

    public double BondPerCare { get; init; } = 0.9;

    public double BondGrowsFasterWhenHappy { get; init; } = 1.5;

    public double BondMostPerDay { get; init; } = 3.5;

    public int BondFreeMissedDays { get; init; } = 1;

    public double BondLostPerMissedDay { get; init; } = 2;

    public TimeSpan MetersCheckInterval { get; init; } = TimeSpan.FromSeconds(1);

    public TimeSpan MetersSaveEvery { get; init; } = TimeSpan.FromMinutes(1);

    public TimeSpan MetersAwayAfter { get; init; } = TimeSpan.FromMinutes(1);

    public TimeSpan SaveFileWaitAtStart { get; init; } = TimeSpan.FromSeconds(5);

    public int DaysToGrow { get; init; }

    public int MoodLowBelow { get; init; } = 20;

    public double UnderCursorWithin { get; init; } = 20;

    public double FollowsCursorPast { get; init; } = 48;

    public int PuppyHeightCm { get; init; } = 29;

    public int GrownHeightCm { get; init; } = 48;

    public TimeSpan TickInterval { get; init; } = TimeSpan.FromMilliseconds(31.25);

    public TimeSpan PaceFrame { get; init; } = TimeSpan.FromMilliseconds(62.5);

    public TimeSpan BlinkEveryMin { get; init; } = TimeSpan.FromSeconds(3);

    public TimeSpan BlinkEveryMax { get; init; } = TimeSpan.FromSeconds(6);

    public TimeSpan FidgetEveryMin { get; init; } = TimeSpan.FromSeconds(8);

    public TimeSpan FidgetEveryMax { get; init; } = TimeSpan.FromSeconds(20);

    public IReadOnlyDictionary<string, int> FidgetWeights { get; init; } = new Dictionary<string, int>
    {
        ["ear_flick"] = 3,
        ["glance"] = 3,
        ["head_tilt"] = 2,
        ["sniff"] = 2,
        ["yawn"] = 1,
    };

    public IReadOnlyDictionary<string, int> HappyFidgetWeights { get; init; } = new Dictionary<string, int>
    {
        [ClipNames.HappyBow] = 1,
        [ClipNames.HappyFeet] = 1,
        [ClipNames.HappySpin] = 1,
    };

    public IReadOnlyDictionary<EnergyLevel, WanderHabit> WanderHabits { get; init; } = new Dictionary<EnergyLevel, WanderHabit>
    {
        [EnergyLevel.Strong] = new(TimeSpan.FromSeconds(3), TimeSpan.FromSeconds(8), CyclesMin: 12, CyclesMax: 26),
        [EnergyLevel.High] = new(TimeSpan.FromSeconds(8), TimeSpan.FromSeconds(20), CyclesMin: 6, CyclesMax: 14),
        [EnergyLevel.Medium] = new(TimeSpan.FromSeconds(15), TimeSpan.FromSeconds(40), CyclesMin: 3, CyclesMax: 8),
        [EnergyLevel.Low] = new(TimeSpan.FromSeconds(40), TimeSpan.FromSeconds(90), CyclesMin: 2, CyclesMax: 4),
        [EnergyLevel.VeryLow] = new(TimeSpan.FromMinutes(2), TimeSpan.FromMinutes(4), CyclesMin: 1, CyclesMax: 2),
    };

    public int FeedBites { get; init; } = 40;

    public double LastBiteLoudness { get; init; } = 0.45;

    public TimeSpan MealEvery { get; init; } = TimeSpan.FromHours(6);

    public TimeSpan FoodEmptyAfter { get; init; } = TimeSpan.FromHours(8);

    public double PushEndWithin { get; init; } = 15;

    public double BallThrowHeight { get; init; } = 55;

    public double BallThrowDistance { get; init; } = 170;

    public double BallBounce { get; init; } = 0.6;

    public double BallSpeedKeptOnBounce { get; init; } = 0.7;

    public double BallWallBounce { get; init; } = 0.6;

    public double BallRollsBelowSpeed { get; init; } = 60;

    public double BallHeardFromSpeed { get; init; } = 60;

    public double BallLoudestAtSpeed { get; init; } = 405;

    public double BallRollFriction { get; init; } = 400;

    public double BallRollsPicturePer { get; init; } = 2.8;

    public TimeSpan BallSimulationStep { get; init; } = TimeSpan.FromMilliseconds(1);

    public TimeSpan BallLongestFrame { get; init; } = TimeSpan.FromMilliseconds(50);

    public TimeSpan BallFlingMeasuredOver { get; init; } = TimeSpan.FromMilliseconds(60);

    public double BallMaxFlingSpeed { get; init; } = 1500;

    public IReadOnlyDictionary<string, int> BallThrowWeights { get; init; } = new Dictionary<string, int>
    {
        [ClipNames.CatchHigh] = 1,
        [ClipNames.CatchMid] = 1,
        [ClipNames.CatchLow] = 1,
    };

    public int AimedThrowLoops { get; init; } = 1;

    public double AimedStrideMin { get; init; } = 0.85;

    public double AimedStrideMax { get; init; } = 1.2;

    public int FetchCommitStrides { get; init; } = 3;

    public double RunStretchMin { get; init; } = 0.8;

    public double RunStretchMax { get; init; } = 1.25;

    public double PounceStretchMax { get; init; } = 2;

    public double CatchPlanReach { get; init; } = 8;

    public double CatchReach { get; init; } = 32;

    public TimeSpan FetchLookAhead { get; init; } = TimeSpan.FromSeconds(6);

    public int FetchTries { get; init; } = 3;

    public int BallHoldLoops { get; init; } = 2;

    public int BallWaitFeetLoops { get; init; } = 2;

    public double BallWaitTurnPast { get; init; } = 6;

    public TimeSpan BallWaitGiveUpAfter { get; init; } = TimeSpan.FromSeconds(10);

    public TimeSpan BallPutAwayAfter { get; init; } = TimeSpan.FromSeconds(15);

    public TimeSpan DuckPutAwayAfter { get; init; } = TimeSpan.FromSeconds(30);

    public double DuckWiggleChance { get; init; } = 0.5;

    public double DuckThrowSideMin { get; init; } = 330;

    public double DuckThrowSideMax { get; init; } = 520;

    public double DuckThrowUpMin { get; init; } = 480;

    public double DuckThrowUpMax { get; init; } = 640;

    public double DuckBounce { get; init; } = 0.56;

    public double DuckBounceVaries { get; init; } = 0.05;

    public double DuckWallBounce { get; init; } = 0.62;

    public double DuckWallSlowest { get; init; } = 120;

    public double DuckWallSpin { get; init; } = 0.5;

    public double DuckWallSpinFromFall { get; init; } = 0.8;

    public double DuckCeilingBounce { get; init; } = 0.6;

    public double DuckCeilingSpin { get; init; } = 0.6;

    public double DuckFloorKeeps { get; init; } = 0.82;

    public double DuckKickSideways { get; init; } = 0.17;

    public double DuckKickSpin { get; init; } = 0.5;

    public double DuckSpin { get; init; } = 1.9;

    public double DuckAirDrag { get; init; } = 0.0009;

    public double DuckStopsBouncingBelow { get; init; } = 75;

    public double DuckRollKeepsSpin { get; init; } = 0.5;

    public double DuckRollSlowsBy { get; init; } = 520;

    public double DuckRightsItself { get; init; } = 170;

    public double DuckRightingDrag { get; init; } = 9;

    public double DuckRestsWithinAngle { get; init; } = 3;

    public double DuckRestsBelowSpin { get; init; } = 25;

    public double DuckEdgeMargin { get; init; } = 22;

    public double DuckRollsInwardAt { get; init; } = 40;

    public double DuckMaxFlingSpeed { get; init; } = 950;

    public double DuckFlingSpin { get; init; } = 1.4;

    public TimeSpan DuckFlingMeasuredOver { get; init; } = TimeSpan.FromMilliseconds(90);

    public double DuckStepsPerSecond { get; init; } = 960;

    public TimeSpan DuckLongestFrame { get; init; } = TimeSpan.FromMilliseconds(50);

    public TimeSpan DuckForeseenFor { get; init; } = TimeSpan.FromSeconds(20);

    public double DuckSmallSqueakUpTo { get; init; } = 210;

    public double DuckLongSqueakFrom { get; init; } = 640;

    public double DuckLoudestAt { get; init; } = 420;

    public double DuckQuietest { get; init; } = 0.22;

    public double DuckPitchSoft { get; init; } = 1.22;

    public double DuckPitchDrop { get; init; } = 0.22;

    public double DuckPitchMin { get; init; } = 0.95;

    public double DuckPitchMax { get; init; } = 1.06;

    public double DuckSquashLeast { get; init; } = 0.3;

    public double DuckSquashFades { get; init; } = 7;

    public double DuckNudgeSquash { get; init; } = 0.7;

    public double DuckShakeSquash { get; init; } = 0.7;

    public double DuckShakeLoudness { get; init; } = 0.7;

    public double DuckLetGoLoudness { get; init; } = 0.8;

    public double DuckClickReach { get; init; } = 26;

    public double DuckDragStart { get; init; } = 10;

    public double DuckShakeTurn { get; init; } = 16;

    public TimeSpan DuckShakeEvery { get; init; } = TimeSpan.FromMilliseconds(187.5);

    public double DuckStopsShort { get; init; } = 46;

    public double DuckRunsPast { get; init; } = 74;

    public double DuckRunsTo { get; init; } = 58;

    public double DuckPickWithin { get; init; } = 10;

    public double DuckStepsFrom { get; init; } = 3;

    public double DuckSniffColumn { get; init; } = 14;

    public int DuckSniffLoopsMin { get; init; } = 1;

    public int DuckSniffLoopsMax { get; init; } = 2;

    public double DuckDiveLeast { get; init; } = 0.3;

    public double DuckDiveMost { get; init; } = 1.9;

    public double DuckCatchWithin { get; init; } = 9;

    public double DuckDigSideMin { get; init; } = 230;

    public double DuckDigSideMax { get; init; } = 330;

    public double DuckDigUpMin { get; init; } = 230;

    public double DuckDigUpMax { get; init; } = 320;

    public double DuckSitOnSideMin { get; init; } = 150;

    public double DuckSitOnSideMax { get; init; } = 240;

    public double DuckSitOnUpMin { get; init; } = 170;

    public double DuckSitOnUpMax { get; init; } = 260;

    public double DuckTurnsPast { get; init; } = 12;

    public double DuckTiltAngle { get; init; } = 22;

    public int DuckTiltTicks { get; init; } = 24;

    public double DuckTiltStep { get; init; } = 4;

    public double DuckTiltPull { get; init; } = 0.3;

    public double DuckTiltKeeps { get; init; } = 0.6;

    public TimeSpan DuckSitsFor { get; init; } = TimeSpan.FromSeconds(2);

    public TimeSpan DuckWowFor { get; init; } = TimeSpan.FromSeconds(0.5);

    public int DuckChompsMost { get; init; } = 8;

    public double FallSidewaysDrag { get; init; } = 3;

    public double NoGravityMaxThrow { get; init; } = 900;

    public double NoGravityAirDrag { get; init; } = 0.04;

    public double NoGravityMaxSpin { get; init; } = 9;

    public double NoGravityInertia { get; init; } = 520;

    public double NoGravityPawsKeep { get; init; } = 1;

    public double NoGravityBackKeep { get; init; } = 0.88;

    public double NoGravityNoseKeep { get; init; } = 0.8;

    public double NoGravityBumKeep { get; init; } = 0.88;

    public double NoGravityPushOff { get; init; } = 120;

    public double NoGravitySoftHit { get; init; } = 40;

    public TimeSpan NoGravityLookAhead { get; init; } = TimeSpan.FromSeconds(0.5);

    public double NoGravitySeesItComing { get; init; } = 0.6;

    public double NoGravityFlyFrom { get; init; } = 170;

    public double NoGravityFloatUnder { get; init; } = 120;

    public TimeSpan NoGravitySwimAfter { get; init; } = TimeSpan.FromSeconds(2.5);

    public TimeSpan NoGravitySwimsForMin { get; init; } = TimeSpan.FromSeconds(1.6);

    public TimeSpan NoGravitySwimsForMax { get; init; } = TimeSpan.FromSeconds(2.8);

    public double NoGravitySwimSpeed { get; init; } = 34;

    public double NoGravitySwimUpDown { get; init; } = 9;

    public TimeSpan NoGravityRestsMin { get; init; } = TimeSpan.FromSeconds(4);

    public TimeSpan NoGravityRestsMax { get; init; } = TimeSpan.FromSeconds(8);

    public double NoGravityPullFrom { get; init; } = 110;

    public double NoGravityPullHardFrom { get; init; } = 330;

    public TimeSpan NoGravityGrabFade { get; init; } = TimeSpan.FromSeconds(0.1);

    public TimeSpan NoGravityThrowMeasuredOver { get; init; } = TimeSpan.FromMilliseconds(70);

    public TimeSpan NoGravityLiftFor { get; init; } = TimeSpan.FromSeconds(0.5);

    public double NoGravityLiftHeight { get; init; } = 44;

    public double NoGravityKeepsWhenOff { get; init; } = 0.4;

    public double NoGravityStepsPerSecond { get; init; } = 120;

    public TimeSpan NoGravityLongestFrame { get; init; } = TimeSpan.FromMilliseconds(50);

    public int PetLoops { get; init; } = 3;

    public IReadOnlyDictionary<PetKind, int> PetKindWeights { get; init; } = new Dictionary<PetKind, int>
    {
        [PetKind.Strokes] = 1,
        [PetKind.Pats] = 1,
        [PetKind.Belly] = 1,
    };

    public int CursorPetLoops { get; init; } = 1;

    public TimeSpan CursorPetFirstFor { get; init; } = TimeSpan.FromSeconds(1.2);

    public RubArea RubArea { get; init; } = new(6, 14, 46, 50);

    public double RubDistance { get; init; } = 40;

    public int RubTurns { get; init; } = 1;

    public TimeSpan RubWithin { get; init; } = TimeSpan.FromSeconds(1.2);

    public TimeSpan RubKeepsPettingFor { get; init; } = TimeSpan.FromSeconds(0.8);

    public IReadOnlyDictionary<Trick, int> TrickPrices { get; init; } = new Dictionary<Trick, int>
    {
        [Trick.GivePaw] = 3,
        [Trick.Spin] = 8,
        [Trick.RollOver] = 15,
        [Trick.HighFive] = 5,
        [Trick.Backflip] = 25,
        [Trick.Kiss] = 15,
    };

    public double TeachChanceBase { get; init; } = 35;

    public double TeachChanceYoung { get; init; } = 20;

    public double TeachChanceCare { get; init; } = 45;

    public double TeachChancePerFail { get; init; } = 10;

    public double TeachChanceMin { get; init; } = 5;

    public double TeachChanceMax { get; init; } = 95;

    public TimeSpan TrickPraiseFor { get; init; } = TimeSpan.FromSeconds(1.6);

    public double PawHandNear { get; init; } = 30;

    public double PawReach { get; init; } = 22;

    public int PawShakeTurns { get; init; } = 2;

    public double PawShakeMove { get; init; } = 3;

    public double PawFollowSpeed { get; init; } = 140;

    public double PawBackSpeed { get; init; } = 50;

    public double PawSlipsPast { get; init; } = 30;

    public TimeSpan PawWaitFor { get; init; } = TimeSpan.FromSeconds(10);

    public double HighFiveReach { get; init; } = 11;

    public double HighFiveAway { get; init; } = 16;

    public double HighFiveHandWithin { get; init; } = 24;

    public TimeSpan HighFiveWaitFor { get; init; } = TimeSpan.FromSeconds(10);

    public TimeSpan HighFiveAgainFor { get; init; } = TimeSpan.FromSeconds(1.4);

    public IReadOnlyDictionary<Toy, int> ToyPrices { get; init; } = new Dictionary<Toy, int>
    {
        [Toy.TennisBall] = 5,
        [Toy.Rope] = 6,
        [Toy.Duck] = 10,
    };

    public int SnacksPerBone { get; init; } = 3;

    public int SnackBonesMost { get; init; } = 9;

    public double SnackReach { get; init; } = 13;

    public double SnackTurnPast { get; init; } = 60;

    public TimeSpan SnackTurnAfter { get; init; } = TimeSpan.FromSeconds(0.3);

    public TimeSpan SnackWaitFor { get; init; } = TimeSpan.FromSeconds(30);

    public TimeSpan SnackOfferFor { get; init; } = TimeSpan.FromSeconds(10);

    public double SnackClickMovesUnder { get; init; } = 10;

    public TimeSpan BoredAfter { get; init; } = TimeSpan.FromMinutes(3);

    public TimeSpan AsleepAfterLyingFor { get; init; } = TimeSpan.FromMinutes(1);

    public TimeSpan NapAtLeast { get; init; } = TimeSpan.FromMinutes(5);

    public TimeSpan WelcomeBarkAfterAsleep { get; init; } = TimeSpan.FromMinutes(15);

    public bool SleepWithZzz { get; init; } = true;

    public double DreamChance { get; init; } = 0.15;

    public TimeSpan BoneEveryWhenLowest { get; init; } = TimeSpan.FromMinutes(40);

    public TimeSpan BoneEveryWhenHappiest { get; init; } = TimeSpan.FromMinutes(10);

    public int QuickBonesPerDay { get; init; } = 3;

    public double QuickBoneWaitShare { get; init; } = 0.5;

    public double BoneWaitCutAtFullBond { get; init; } = 0.5;

    public TimeSpan BoneGoneMin { get; init; } = TimeSpan.FromSeconds(1.5);

    public TimeSpan BoneGoneMax { get; init; } = TimeSpan.FromSeconds(3);

    public int BoneTrotLoopsMin { get; init; } = 4;

    public int BoneTrotLoopsMax { get; init; } = 8;

    public double BoneTossChance { get; init; } = 0.5;

    public int BoneLyingLoopsMin { get; init; } = 3;

    public int BoneLyingLoopsMax { get; init; } = 6;

    public double BoneChewChance { get; init; } = 0.5;

    public double BoneClickReach { get; init; } = 12;

    public int BonesPerTake { get; init; } = 1;

    public double BowlPawChance { get; init; } = 0.35;

    public int BowlWalkInLoopsMin { get; init; } = 3;

    public IReadOnlyList<int> PresentsAtBond { get; init; } = [20, 50, 75, 100];

    public TimeSpan DailyParcelWithin { get; init; } = TimeSpan.FromHours(6);

    public int DailyParcelBonesMin { get; init; } = 2;

    public int DailyParcelBonesMax { get; init; } = 3;

    public int PresentOfferLoopsMin { get; init; } = 2;

    public int PresentOfferLoopsMax { get; init; } = 5;

    public int PresentBones { get; init; } = 15;

    public double RopeThrowHeight { get; init; } = 55;

    public double RopeThrowDistance { get; init; } = 120;

    public TimeSpan RopeOfferFor { get; init; } = TimeSpan.FromSeconds(3);

    public TimeSpan RopeLiesForYouFor { get; init; } = TimeSpan.FromSeconds(10);

    public double RopeBitesBelow { get; init; } = 10;

    public double RopeClickReach { get; init; } = 14;

    public double RopeUpAboveRow { get; init; } = 44;

    public double RopeLength { get; init; } = 34;

    public double RopeGive { get; init; } = 7;

    public double RopeFollowsBy { get; init; } = 14;

    public double RopeStretchMost { get; init; } = 12;

    public double RopeLooseAcross { get; init; } = 6;

    public double RopeDragsFrom { get; init; } = 1;

    public double RopeSnapsPast { get; init; } = 20;

    public double RopeLosesAfter { get; init; } = 3000;

    public double RopeHardTugFrom { get; init; } = 500;

    public double RopeHardTugCosts { get; init; } = 8;

    public double RopeHardTugMost { get; init; } = 30;

    public double RopeTugFeltBy { get; init; } = 50;

    public double RopeWinsBackPerFrame { get; init; } = 1.2;

    public double RopePull { get; init; } = 4.6;

    public double RopeTautWithin { get; init; } = 8;

    public double RopeShakeChance { get; init; } = 0.5;

    public TimeSpan RopeTiresIn { get; init; } = TimeSpan.FromSeconds(16);

    public double RopeStrengthLeast { get; init; } = 0.35;

    public double RopeSlackToStepBack { get; init; } = 9;

    public double RopeSlackToStop { get; init; } = 1;

    public double RopeBackShare { get; init; } = 0.25;

    public double RopeBackSlowest { get; init; } = 2;

    public double RopeBackFastest { get; init; } = 4;

    public double RopeStandingMouthRow { get; init; } = 62;

    public double RopeRearsPast { get; init; } = 7;

    public double RopeHangsPast { get; init; } = 36;

    public double RopeLandsPast { get; init; } = 22;

    public int RopeHangFrames { get; init; } = 32;

    public double RopeRestsPerFrame { get; init; } = 0.25;

    public double RopeTurnsPast { get; init; } = 12;

    public int RopeModeFrames { get; init; } = 3;

    public int RopeLoopFrames { get; init; } = 2;

    public TimeSpan RopeLiesFor { get; init; } = TimeSpan.FromSeconds(0.4);

    public int WindowGrabEnergyFrom { get; init; } = 80;

    public TimeSpan WindowGrabAfter { get; init; } = TimeSpan.FromMinutes(10);

    public TimeSpan WindowGrabEvery { get; init; } = TimeSpan.FromMinutes(30);

    public TimeSpan WindowLookAgainAfter { get; init; } = TimeSpan.FromMinutes(1);

    public double WindowWalkOffChance { get; init; } = 0.5;

    public int WindowWalkLoopsMin { get; init; } = 2;

    public int WindowWalkLoopsMax { get; init; } = 5;

    public int WindowBackLoopsMin { get; init; } = 3;

    public int WindowBackLoopsMax { get; init; } = 8;

    public double WindowShakeChance { get; init; } = 0.5;

    public double WindowGapKeptPerFrame { get; init; } = 0.55;

    public double WindowSmallestSide { get; init; } = 50;

    public double WindowWalkStretchMin { get; init; } = 0.75;

    public double WindowWalkStretchMax { get; init; } = 1.35;

    public int WindowMayLagMoves { get; init; } = 16;

    public int WindowTakenPast { get; init; } = 3;

    public TimeSpan BoneFlight { get; init; } = TimeSpan.FromSeconds(2);

    public CubicBezier BoneFlightEasing { get; init; } = new(0.45, 0.05, 0.3, 1);

    public double BoneFlightBend { get; init; } = 0.2;

    public TimeSpan BoneStillShown { get; init; } = TimeSpan.FromSeconds(3);

    public TimeSpan HappyBarkAfterLanding { get; init; } = TimeSpan.FromSeconds(1);

    public int BookPressFrames { get; init; } = 5;

    public int BookFallFrames { get; init; } = 15;

    public int BookSettleFrames { get; init; } = 12;

    public int BookWaitFrames { get; init; } = 7;

    public int BookOpenFrames { get; init; } = 22;

    public int BookCollarFrames { get; init; } = 9;

    public int BookTurnFrames { get; init; } = 15;

    public int BookTurnStaggerFrames { get; init; } = 4;

    public int BookTurnsAtMost { get; init; } = 3;

    public int BookCollarGoesFrames { get; init; } = 5;

    public int BookCloseFrames { get; init; } = 18;

    public int BookClosedFrames { get; init; } = 5;

    public int BookHoldFrames { get; init; } = 13;

    public IReadOnlyList<int> BookBiteFrames { get; init; } = [10, 9, 9, 9, 9, 10, 12, 9, 9, 8, 9];

    public int BookTagFrames { get; init; } = 18;

    public int BookDustFrames { get; init; } = 20;

    public IReadOnlyList<TimeSpan> BookOpenRunUps { get; init; } = [TimeSpan.FromSeconds(0.642), TimeSpan.FromSeconds(0.523)];

    public IReadOnlyList<TimeSpan> BookCloseRunUps { get; init; } = [TimeSpan.FromSeconds(0.49), TimeSpan.FromSeconds(0.518)];

    public TimeSpan BookCatchUpAtMost { get; init; } = TimeSpan.FromMilliseconds(200);

    public IReadOnlySet<int> StopWalkCanFollowFrames { get; init; } = new HashSet<int> { 14, 15, 0, 1, 2, 3 };

    public TimeSpan GrabOffsetFade { get; init; } = TimeSpan.FromMilliseconds(300);

    public int DraggedBlinkEverySwingsMin { get; init; } = 3;

    public int DraggedBlinkEverySwingsMax { get; init; } = 6;

    public double SoundPitchJitter { get; init; } = 0.05;

    public TimeSpan QuietRecheckAfter { get; init; } = TimeSpan.FromSeconds(2);

    public TimeSpan FullscreenCheckInterval { get; init; } = TimeSpan.FromSeconds(1);

    public TimeSpan FullscreenSilenceGrace { get; init; } = TimeSpan.FromSeconds(5);

    public TimeSpan WhineAfterHeld { get; init; } = TimeSpan.FromSeconds(6);

    public TimeSpan SadWhineEvery { get; init; } = TimeSpan.FromMinutes(10);

    public IReadOnlyDictionary<string, double> SoundLoudness { get; init; } = new Dictionary<string, double>
    {
        ["crunch"] = 0.35,
    };

    public IReadOnlyDictionary<string, TimeSpan> SoundCooldowns { get; init; } = new Dictionary<string, TimeSpan>
    {
        ["yip"] = TimeSpan.FromSeconds(2.5),
        ["bark"] = TimeSpan.FromSeconds(1.5),
        ["happy_bark"] = TimeSpan.FromSeconds(1.5),
        ["boof"] = TimeSpan.FromSeconds(3),
        ["whine"] = TimeSpan.FromSeconds(10),
        ["sniff"] = TimeSpan.FromSeconds(3),
        ["yawn"] = TimeSpan.FromSeconds(8),
        ["sigh"] = TimeSpan.FromSeconds(8),
        ["growl"] = TimeSpan.FromSeconds(4),
        ["squeak"] = TimeSpan.FromSeconds(0.4),
        ["whoosh"] = TimeSpan.FromSeconds(0.5),
        ["land"] = TimeSpan.FromSeconds(0.5),
        ["grumble"] = TimeSpan.FromSeconds(10),
        ["scrape"] = TimeSpan.FromSeconds(60),
    };
}

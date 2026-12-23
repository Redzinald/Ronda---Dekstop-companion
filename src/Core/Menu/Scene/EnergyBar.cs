using Core.Settings;

namespace Core.Menu.Scene;

public class EnergyBar(RondaSettings settings)
{
    public const int Slots = 10;
    private const int FirstSlotX = 54;
    private const int SlotStep = 8;
    private const int SlotY = 162;
    private const int SlotWidth = 6;
    private const int SlotHeight = 14;
    private const int LightTop = 4;

    private const uint HighLight = 0xFFB6E67A;
    private const uint HighMain = 0xFF6FB83F;
    private const uint MiddleLight = 0xFFFFD98A;
    private const uint MiddleMain = 0xFFF0A02E;
    private const uint LowLight = 0xFFFF9C8A;
    private const uint LowMain = 0xFFD9402F;

    public static (uint Light, uint Main) BondColors => (0xFFA9D6FF, 0xFF4A93DC);

    public static int FilledSlots(int energy)
    {
        return Math.Clamp((energy + (100 / Slots) - 1) / (100 / Slots), 0, Slots);
    }

    public (uint Light, uint Main) ColorsFor(int energy)
    {
        return LevelOf(energy) switch
        {
            MeterLevel.High => (HighLight, HighMain),
            MeterLevel.Low => (LowLight, LowMain),
            _ => (MiddleLight, MiddleMain),
        };
    }

    public MeterLevel LevelOf(int value)
    {
        if (value > settings.EnergyHighAbove)
        {
            return MeterLevel.High;
        }

        return value < settings.EnergyLowBelow ? MeterLevel.Low : MeterLevel.Middle;
    }

    public IEnumerable<SceneBlock> Blocks(int energy)
    {
        return Blocks(energy, ColorsFor(energy), FirstSlotX, SlotY);
    }

    public static IEnumerable<SceneBlock> Blocks(int value, (uint Light, uint Main) colors, int left, int top)
    {
        for (int slot = 0; slot < FilledSlots(value); slot++)
        {
            int x = left + (SlotStep * slot);
            yield return new SceneBlock(colors.Light, x, top, SlotWidth, LightTop);
            yield return new SceneBlock(colors.Main, x, top + LightTop, SlotWidth, SlotHeight - LightTop);
        }
    }
}

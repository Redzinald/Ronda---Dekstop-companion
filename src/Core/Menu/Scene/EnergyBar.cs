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

    public static int FilledSlots(int energy)
    {
        return Math.Clamp((energy + (100 / Slots) - 1) / (100 / Slots), 0, Slots);
    }

    public (uint Light, uint Main) ColorsFor(int energy)
    {
        if (energy > settings.EnergyHighAbove)
        {
            return (HighLight, HighMain);
        }

        return energy < settings.EnergyLowBelow ? (LowLight, LowMain) : (MiddleLight, MiddleMain);
    }

    public IEnumerable<SceneBlock> Blocks(int energy)
    {
        (uint light, uint main) = ColorsFor(energy);
        for (int slot = 0; slot < FilledSlots(energy); slot++)
        {
            int x = FirstSlotX + (SlotStep * slot);
            yield return new SceneBlock(light, x, SlotY, SlotWidth, LightTop);
            yield return new SceneBlock(main, x, SlotY + LightTop, SlotWidth, SlotHeight - LightTop);
        }
    }
}

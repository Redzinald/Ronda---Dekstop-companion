using Core.Menu.Scene;
using Core.Settings;

namespace Tests.Menu.Scene;

public class EnergyBarTests
{
    private readonly EnergyBar _bar = new(new RondaSettings());

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(10, 1)]
    [InlineData(11, 2)]
    [InlineData(70, 7)]
    [InlineData(99, 10)]
    [InlineData(100, 10)]
    public void FillsEnergyDividedByTenRoundedUp(int energy, int slots)
    {
        Assert.Equal(slots, EnergyBar.FilledSlots(energy));
    }

    [Theory]
    [InlineData(100, 0xFFB6E67A, 0xFF6FB83F)]
    [InlineData(51, 0xFFB6E67A, 0xFF6FB83F)]
    [InlineData(50, 0xFFFFD98A, 0xFFF0A02E)]
    [InlineData(20, 0xFFFFD98A, 0xFFF0A02E)]
    [InlineData(19, 0xFFFF9C8A, 0xFFD9402F)]
    [InlineData(1, 0xFFFF9C8A, 0xFFD9402F)]
    public void ColoursTheBarByTheEnergyLimits(int energy, uint light, uint main)
    {
        Assert.Equal((light, main), _bar.ColorsFor(energy));
    }

    [Fact]
    public void DrawsEachSlotWithALighterTop()
    {
        SceneBlock[] blocks = [.. _bar.Blocks(70)];

        Assert.Equal(14, blocks.Length);
        Assert.Equal(new SceneBlock(0xFFB6E67A, 54, 162, 6, 4), blocks[0]);
        Assert.Equal(new SceneBlock(0xFF6FB83F, 54, 166, 6, 10), blocks[1]);
        Assert.Equal(new SceneBlock(0xFFB6E67A, 54 + (8 * 6), 162, 6, 4), blocks[12]);
    }

    [Fact]
    public void DrawsAnotherMeterWhereItIsAskedTo()
    {
        SceneBlock[] blocks = [.. EnergyBar.Blocks(28, EnergyBar.BondColors, 318, 590)];

        Assert.Equal(6, blocks.Length);
        Assert.Equal(new SceneBlock(0xFFA9D6FF, 318, 590, 6, 4), blocks[0]);
        Assert.Equal(new SceneBlock(0xFF4A93DC, 318 + (8 * 2), 594, 6, 10), blocks[5]);
    }
}

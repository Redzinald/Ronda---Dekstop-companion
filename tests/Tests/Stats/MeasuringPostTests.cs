using Core.Stats;

namespace Tests.Stats;

public class MeasuringPostTests
{
    [Theory]
    [InlineData(29, 368, 369)]
    [InlineData(48, 330, 331)]
    public void PutsTheArmAndTheDateAtHisHeight(int cm, int armTop, int dateTop)
    {
        Assert.Equal(armTop, MeasuringPost.ArmTop(cm));
        Assert.Equal(dateTop, MeasuringPost.DateTop(cm));
    }
}

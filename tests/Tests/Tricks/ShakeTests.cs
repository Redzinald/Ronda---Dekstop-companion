using Core.Settings;
using Core.Tricks;

namespace Tests.Tricks;

public class ShakeTests
{
    [Theory]
    [InlineData(new double[] { 9 }, false)]
    [InlineData(new double[] { 9, 6 }, false)]
    [InlineData(new double[] { 9, 6, 9 }, true)]
    [InlineData(new double[] { 3, 12, 5 }, true)]
    [InlineData(new double[] { 9, 7, 9, 7, 9 }, false)]
    [InlineData(new double[] { 7, 8, 9, 10, 11, 12 }, false)]
    [InlineData(new double[] { 7, 8, 9, 8, 7, 6, 7, 8, 9 }, true)]
    public void TakesTwoChangesOfDirectionOfThreePixelsEach(double[] heights, bool isEnough)
    {
        Shake shake = new(new RondaSettings());

        shake.StartFrom(6);
        foreach (double height in heights)
        {
            shake.MoveTo(height);
        }

        Assert.Equal(isEnough, shake.IsEnough);
    }
}

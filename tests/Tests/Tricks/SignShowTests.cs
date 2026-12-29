using Core.Menu;
using Core.Tricks;

namespace Tests.Tricks;

public class SignShowTests
{
    private const int Left = 100;

    private static readonly SignShow Show = SignFile.Show;

    [Fact]
    public void EveryTrickHasItsPicturesDayAndNight()
    {
        foreach (Trick trick in Enum.GetValues<Trick>())
        {
            foreach (DayOrNight time in Enum.GetValues<DayOrNight>())
            {
                foreach (bool isLearned in new[] { true, false })
                {
                    for (int frame = 0; frame < Show.EndFrame; frame++)
                    {
                        _ = Show.LookAt(new SignMoment(trick, isLearned, time, Left, IsCalm: false, frame));
                    }
                }
            }
        }
    }

    [Theory]
    [InlineData(true, 134, 358, 284)]
    [InlineData(false, 128, 368, 272)]
    public void StandsAtItsFullHeightOnceItIsUp(bool isLearned, int height, int pictureWidth, int pictureHeight)
    {
        SignLook look = At(isLearned, Show.UpFrame);

        SignDraw board = look.Draws[0];
        Assert.Equal((Left * 2, (Show.HeightOf(isLearned) - height) * 2), (board.X, board.Y));
        Assert.Equal((pictureWidth, pictureHeight), (board.Width, board.Height));
        Assert.Equal((board.X + 136, board.Y + 17), (look.Draws[1].X, look.Draws[1].Y));
        Assert.Equal((board.X + 22, board.Y + 12), (look.Draws[2].X, look.Draws[2].Y));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void NothingIsLeftWhenItEnds(bool isLearned)
    {
        SignLook last = At(isLearned, Show.EndFrame - 1);
        int floor = Show.HeightOf(isLearned) * 2;

        Assert.All(last.Draws, draw => Assert.True(draw.Y >= floor - 1));
        Assert.All(last.Clods, clod => Assert.InRange(clod.Y, floor - 14, floor));
        Assert.Empty(At(isLearned, Show.EndFrame).Clods);
    }

    [Fact]
    public void NothingShakesOrFliesWithoutAnimations()
    {
        for (int frame = 0; frame < Show.EndFrame; frame++)
        {
            SignMoment calm = new(Trick.Spin, IsLearned: true, DayOrNight.Day, Left, IsCalm: true, frame);
            Assert.Equal(0, Show.HopAt(calm));
            Assert.Empty(Show.LookAt(calm).Clods);
        }
    }

    [Fact]
    public void ShakesHimHarderJustBeforeItComesUp()
    {
        List<int> hops = [.. Enumerable.Range(0, Show.EndFrame).Select(frame => Show.HopAt(new SignMoment(Trick.Spin, IsLearned: true, DayOrNight.Day, Left, IsCalm: false, frame)))];

        Assert.Equal(0, hops[..6].Max());
        Assert.Equal(1, hops[6..19].Max());
        Assert.Equal(2, hops[19..36].Max());
        Assert.Equal(0, hops[Show.UpFrame..Show.DropFrame].Max());
    }

    [Theory]
    [InlineData(500, 411)]
    [InlineData(20, 4)]
    [InlineData(950, 960 - 179 - 4)]
    public void StandsBehindHisMiddleButStaysOnTheScreen(double middle, int left)
    {
        Assert.Equal(left, Show.LeftFor(middle, screenWidth: 960, isLearned: true));
    }

    private static SignLook At(bool isLearned, int frame)
    {
        return Show.LookAt(new SignMoment(Trick.Spin, isLearned, DayOrNight.Day, Left, IsCalm: false, frame));
    }
}

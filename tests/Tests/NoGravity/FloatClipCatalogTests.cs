using Core.NoGravity;

namespace Tests.NoGravity;

public class FloatClipCatalogTests
{
    private const double SixDegrees = Math.Tau / 60;

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(14, 14, 0)]
    [InlineData(15, 0, 1)]
    [InlineData(-1, 14, 3)]
    [InlineData(61, 1, 0)]
    public void PicksTheRowAndTheQuarterTurnOfAnAngle(int steps, int row, int quarterTurns)
    {
        FloatPose pose = FloatFile.Clips.PoseAt(FloatClipNames.Floating, 3, steps * SixDegrees, facesRight: false);

        Assert.Equal((row, quarterTurns), (pose.Row, pose.QuarterTurns));
    }

    [Fact]
    public void FlipsTheAngleWhenHeFacesRight()
    {
        FloatPose left = FloatFile.Clips.PoseAt(FloatClipNames.Fly, 0, 4 * SixDegrees, facesRight: false);
        FloatPose right = FloatFile.Clips.PoseAt(FloatClipNames.Fly, 0, -4 * SixDegrees, facesRight: true);

        Assert.Equal(left with { FacesRight = true }, right);
    }

    [Fact]
    public void AQuarterTurnMovesHisTouchPointsAlong()
    {
        BodyEdges standing = new(-50, -40, 48, 36, -18, -30, 6, 15);

        Assert.Equal(new BodyEdges(-36, -50, 40, 48, 15, 18, -30, -6), standing.QuarterTurned());
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(false, 20)]
    [InlineData(true, 0)]
    [InlineData(true, 37)]
    [InlineData(true, 50)]
    public void ThePixelsUnderHisEdgesAreInHisPicture(bool facesRight, int steps)
    {
        FloatPose pose = FloatFile.Clips.PoseAt(FloatClipNames.Fly, 2, steps * SixDegrees, facesRight);
        BodyEdges edges = FloatFile.Clips.EdgesOf(pose);

        Assert.NotNull(FloatFile.Clips.PixelUnder(pose, edges.Left + 0.5, edges.Top + 0.5));
        Assert.NotNull(FloatFile.Clips.PixelUnder(pose, edges.Right - 0.5, edges.Bottom - 0.5));
        Assert.Null(FloatFile.Clips.PixelUnder(pose, edges.Left - 0.5, 0));
        Assert.Null(FloatFile.Clips.PixelUnder(pose, 0, edges.Bottom + 0.5));
    }
}

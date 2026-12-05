using Core.Animation;

namespace Tests.Animation;

public class ClipChooserTests
{
    [Fact]
    public void StandsIdleWhenNothingIsHappening()
    {
        Assert.Equal(ClipChooser.IdleLoop, ClipChooser.For(isDragged: false, isFalling: false));
    }

    [Fact]
    public void HangsWhileDragged()
    {
        Assert.Equal(ClipChooser.DraggedLoop, ClipChooser.For(isDragged: true, isFalling: false));
    }

    [Fact]
    public void KeepsHangingWhileFalling()
    {
        Assert.Equal(ClipChooser.DraggedLoop, ClipChooser.For(isDragged: false, isFalling: true));
    }
}

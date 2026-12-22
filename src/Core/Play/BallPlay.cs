using Core.Animation;
using Core.Ground;
using Core.Pet;

namespace Core.Play;

public class BallPlay(Ball ball, Turning turning)
{
    private bool _requested;

    public void Request()
    {
        _requested = true;
    }

    public void Step(Coordinates dog, SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        if (!_requested)
        {
            return;
        }

        _requested = false;
        int leftInFrame = turning.Facing == Facing.Left ? SpriteFacts.BallStartLeft : SpriteFacts.FrameSize - SpriteFacts.BallStartLeft - SpriteFacts.BallSize;
        Coordinates from = new(dog.X + window.ToScreen(leftInFrame), dog.Y + window.ToScreen(SpriteFacts.StandingBottomRow - SpriteFacts.BallSize));
        int leftRoom = from.X - workArea.X;
        int rightRoom = workArea.Right - from.X - window.ToScreen(SpriteFacts.BallSize);
        ball.Throw(from, leftRoom > rightRoom ? Facing.Left : Facing.Right, workArea, window.Scale);
    }
}

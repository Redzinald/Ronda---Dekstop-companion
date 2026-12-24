using Core.Animation;
using Core.Ground;
using Core.Pet;
using Core.Settings;
using Core.Stats;

namespace Core.Play;

public class BallPlay(Ball ball, Turning turning, PetStateMachine pet, ClipPlayer player, CatchPlanner planner, Meters meters, RondaSettings settings, Random random)
{
    private bool _requested;

    public void Request()
    {
        _requested = true;
    }

    public void Step(Coordinates dog, SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        _requested &= !meters.IsTired;
        if (!_requested || pet.State != PetState.Idle || player.CurrentClip is not (ClipNames.IdleLoop or ClipNames.IdleBlink))
        {
            return;
        }

        _requested = false;
        int leftRoom = dog.X - workArea.X;
        int rightRoom = workArea.Right - dog.X - window.Width;
        Facing toward = leftRoom > rightRoom ? Facing.Left : Facing.Right;
        turning.Face(toward);

        int leftInFrame = toward == Facing.Left ? SpriteFacts.BallStartLeft : SpriteFacts.FrameSize - SpriteFacts.BallStartLeft - SpriteFacts.BallSize;
        Coordinates from = new(dog.X + window.ToScreen(leftInFrame), dog.Y + window.ToScreen(SpriteFacts.StandingBottomRow - SpriteFacts.BallSize));
        string throwFor = PickCatch();
        double stride = settings.AimedStrideMin + (random.NextDouble() * (settings.AimedStrideMax - settings.AimedStrideMin));
        if (throwFor != ClipNames.CatchLow && planner.AimFor(throwFor, dog, toward, stride, window, workArea) is { } aim)
        {
            ball.ThrowTo(from, aim.Target, aim.In, workArea, window.Scale);
        }
        else
        {
            ball.Throw(from, toward, workArea, window.Scale);
        }
    }

    private string PickCatch()
    {
        int roll = random.Next(settings.BallThrowWeights.Values.Sum());
        foreach ((string clip, int weight) in settings.BallThrowWeights)
        {
            if (roll < weight)
            {
                return clip;
            }

            roll -= weight;
        }

        return ClipNames.CatchLow;
    }
}

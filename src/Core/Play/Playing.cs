using Core.Rope;

namespace Core.Play;

public class Playing(ToyBox toys, BallPlay ballPlay, RopeTrip ropeTrip)
{
    public void Request()
    {
        if (toys.Picked == Toy.Rope)
        {
            ropeTrip.Request();
        }
        else
        {
            ballPlay.Request();
        }
    }
}

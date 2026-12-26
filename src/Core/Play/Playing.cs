using Core.Rope;

namespace Core.Play;

public class Playing(ToyBox toys, BallPlay ballPlay, RopeTrip ropeTrip)
{
    public void Request()
    {
        switch (toys.Picked)
        {
            case Toy.Rope:
                ropeTrip.Request();
                break;
            case Toy.Duck:
                break;
            default:
                ballPlay.Request();
                break;
        }
    }
}

using Core.Duck;
using Core.Rope;

namespace Core.Play;

public class Playing(ToyBox toys, BallPlay ballPlay, RopeTrip ropeTrip, DuckTrip duckTrip)
{
    public void Request()
    {
        switch (toys.Picked)
        {
            case Toy.Rope:
                ropeTrip.Request();
                break;
            case Toy.Duck:
                duckTrip.Request();
                break;
            default:
                ballPlay.Request();
                break;
        }
    }
}

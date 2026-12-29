using Core.Duck;
using Core.Pet;
using Core.Rope;

namespace Core.Play;

public class Playing(ToyBox toys, BallPlay ballPlay, RopeTrip ropeTrip, DuckTrip duckTrip, PetStateMachine pet)
{
    public void Request()
    {
        if (pet.State == PetState.NoGravity)
        {
            return;
        }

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

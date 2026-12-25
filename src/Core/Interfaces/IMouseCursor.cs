using Core.Pet;

namespace Core.Interfaces;

public interface IMouseCursor
{
    Coordinates? GetPosition();

    void MoveBy(Coordinates distance);
}

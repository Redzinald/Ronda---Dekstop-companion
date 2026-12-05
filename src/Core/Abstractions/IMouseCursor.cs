using Core.Pet;

namespace Core.Abstractions;

public interface IMouseCursor
{
    Coordinates? GetPosition();
}

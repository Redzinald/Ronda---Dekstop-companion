namespace Core.Abstractions;

public interface IClickThrough
{
    void LetClicksThrough(nint window, bool letThrough);
}

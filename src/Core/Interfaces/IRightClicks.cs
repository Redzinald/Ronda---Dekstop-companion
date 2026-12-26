namespace Core.Interfaces;

public interface IRightClicks
{
    /// <summary>Until <see cref="LetThrough"/>, right clicks anywhere come here and no other program gets them.</summary>
    void KeepForHim(Action pressed);

    void LetThrough();
}

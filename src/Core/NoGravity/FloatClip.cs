namespace Core.NoGravity;

public record FloatClip(string File, double Fps, int Frames, int TouchFrame, int LeaveFrame, IReadOnlyList<IReadOnlyList<FloatPicture>> Pictures)
{
    public int Angles => Pictures.Count;
}

namespace Core.NoGravity;

public static class FloatClipNames
{
    public const string Floating = "float";
    public const string Blink = "blink";
    public const string Mid = "mid";
    public const string Fly = "fly";
    public const string Pull = "pull1";
    public const string PullHard = "pull2";
    public const string Paddle = "paddle";
    public const string PaddleHalfway = "pad0";
    public const string Lift = "lift";

    public static string BounceOff(BodyPart part)
    {
        return part switch
        {
            BodyPart.Paws => "paws",
            BodyPart.Back => "back",
            BodyPart.Nose => "nose",
            _ => "bum",
        };
    }
}

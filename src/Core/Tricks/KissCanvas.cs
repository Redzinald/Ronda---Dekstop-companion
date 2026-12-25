namespace Core.Tricks;

public record KissCanvas(double Left, double Top, double Scale)
{
    public KissCanvas Toward(KissCanvas other, double share)
    {
        return new KissCanvas(
            double.Lerp(Left, other.Left, share),
            double.Lerp(Top, other.Top, share),
            double.Lerp(Scale, other.Scale, share));
    }
}

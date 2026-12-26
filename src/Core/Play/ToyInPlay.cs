namespace Core.Play;

public class ToyInPlay
{
    private readonly Ball _ball;

    public ToyInPlay(Ball ball, ToyBox toys)
    {
        _ball = ball;
        Toy = PickedBall(toys) ?? Toy.TennisBall;
        ball.Placed += () => Toy = PickedBall(toys) ?? Toy;
    }

    public Toy Toy { get; private set; }

    public int Picture => Toy == Toy.TennisBall ? _ball.RollPicture : 0;

    private static Toy? PickedBall(ToyBox toys)
    {
        return toys.Picked is Toy.Rope or Toy.Duck ? null : toys.Picked;
    }
}

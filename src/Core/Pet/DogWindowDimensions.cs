using Core.Animation;

namespace Core.Pet;

public record DogWindowDimensions(int Width, int Height)
{
    public double Scale => Height / (double)SpriteFacts.FrameSize;

    public int ToScreen(double spritePixels) => (int)Math.Round(spritePixels * Scale);

    public Coordinates CenterOf(Coordinates position) => new(position.X + (Width / 2), position.Y + (Height / 2));
}

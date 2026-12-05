using Core.Animation;

namespace Core.Pet;

public record DogWindowDimensions(int Width, int Height)
{
    public double Scale => Height / (double)SpriteFacts.FrameSize;

    public int ToScreen(int spritePixels) => (int)Math.Round(spritePixels * Scale);
}

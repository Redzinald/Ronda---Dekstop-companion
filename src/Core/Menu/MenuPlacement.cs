using Core.Ground;
using Core.Pet;

namespace Core.Menu;

public static class MenuPlacement
{
    public static MenuSpot Place(Coordinates petPosition, DogWindowDimensions pet, SpaceWithoutTaskbar workArea, double scaling)
    {
        double width = MenuLayout.CardWidth * scaling;
        double height = MenuLayout.CardHeight * scaling;
        double gap = MenuLayout.GapToPet * scaling;
        int petBottom = petPosition.Y + pet.Height;

        double leftOfPet = petPosition.X - gap - width;
        double rightOfPet = petPosition.X + pet.Width + gap;
        double roomLeft = leftOfPet - workArea.X;
        double roomRight = workArea.Right - (rightOfPet + width);
        MenuSide side = roomLeft >= 0 || roomLeft >= roomRight ? MenuSide.LeftOfPet : MenuSide.RightOfPet;

        double left = KeepInside(side == MenuSide.LeftOfPet ? leftOfPet : rightOfPet, workArea.X, workArea.Right - width);
        double top = KeepInside(petBottom - ((MenuLayout.AbovePetBottom + MenuLayout.CardHeight) * scaling), workArea.Y, workArea.Bottom - height);

        double headY = petBottom - ((MenuLayout.AbovePetBottom + MenuLayout.CardHeight - MenuLayout.TailTipY) * scaling);
        double tailTipY = Math.Clamp((headY - top) / scaling, MenuLayout.TailTipMinY, MenuLayout.TailTipMaxY);

        double margin = MenuLayout.WindowMargin * scaling;
        Coordinates window = new((int)Math.Round(left - margin), (int)Math.Round(top - margin));
        return new MenuSpot(window, scaling, side, (int)Math.Round(tailTipY));
    }

    private static double KeepInside(double value, double min, double max)
    {
        return Math.Max(min, Math.Min(value, max));
    }
}

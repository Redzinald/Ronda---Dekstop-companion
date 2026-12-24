namespace Core.Snacks;

public static class SnackClips
{
    public const int Level = 3;
    public const int Strips = 9;

    public static string Look(int strip)
    {
        return $"snack_look_{strip}";
    }

    public static string Take(int strip)
    {
        return $"snack_take_{strip}";
    }
}

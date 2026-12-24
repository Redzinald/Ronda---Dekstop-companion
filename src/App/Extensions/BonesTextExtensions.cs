namespace App.Extensions;

public static class BonesTextExtensions
{
    public static string ToBonesText(this int bones) => $"{bones} {NounFor(bones)}";

    public static string ToMissingBonesText(this int bones) => $"{bones} more {NounFor(bones)} to go";

    private static string NounFor(int bones) => bones == 1 ? "bone" : "bones";
}

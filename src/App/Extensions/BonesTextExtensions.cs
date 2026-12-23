namespace App.Extensions;

public static class BonesTextExtensions
{
    public static string ToBonesText(this int bones) => bones == 1 ? "1 bone" : $"{bones} bones";
}

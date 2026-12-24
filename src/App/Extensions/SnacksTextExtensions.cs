namespace App.Extensions;

public static class SnacksTextExtensions
{
    public static string ToSnacksText(this int snacks) => $"{snacks} {(snacks == 1 ? "snack" : "snacks")}";
}

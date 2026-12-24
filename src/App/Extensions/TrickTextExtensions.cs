using Core.Tricks;

namespace App.Extensions;

public static class TrickTextExtensions
{
    public static string ToText(this Trick trick) => trick switch
    {
        Trick.Spin => "Spin",
        Trick.RollOver => "Roll over",
        _ => "Give paw",
    };

    public static string ToCommandText(this Trick trick) => trick switch
    {
        Trick.Spin => "Spin!",
        Trick.RollOver => "Roll over!",
        _ => "Paw!",
    };
}

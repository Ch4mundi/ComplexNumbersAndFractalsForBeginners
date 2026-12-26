using System.Numerics;
using Fractals.Web.Client.Controls;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Client.Demos;

/// <summary>What chapter 2 says about places in the plane, and which ones it asks for.</summary>
public static class Places
{
    /// <summary>All rings of the chapter move in steps of this size: exact numbers that can be hit with a finger.</summary>
    public const double Snap = 0.5;

    /// <summary>The numbers to look for, one after the other. The first one is the example of the text.</summary>
    public static IReadOnlyList<Complex> ToFind { get; } =
        [new(3, 2), new(-2, 1), new(0, -3), new(1.5, -2), new(-3, 0), new(-2.5, -1.5), new(0, 2.5), new(4, -1)];

    /// <summary>The way from 0: "3 to the right and 2 up". For 0 there is none, and the text is empty.</summary>
    public static string Way(Lang lang, Complex place)
    {
        double right = Math.Round(place.Real, 2, MidpointRounding.AwayFromZero);
        double up = Math.Round(place.Imaginary, 2, MidpointRounding.AwayFromZero);
        string sideways = $"{PlaneNumber.Write(lang, Math.Abs(right))} {(right > 0 ? lang.Pick("to the right", "nach rechts") : lang.Pick("to the left", "nach links"))}";
        string upright = $"{PlaneNumber.Write(lang, Math.Abs(up))} {(up > 0 ? lang.Pick("up", "nach oben") : lang.Pick("down", "nach unten"))}";
        return (right, up) switch
        {
            (0, 0) => "",
            (_, 0) => sideways,
            (0, _) => upright,
            _ => $"{sideways} {lang.Pick("and", "und")} {upright}",
        };
    }

    /// <summary>The way from 0, and if there is something special about the place, that as well.</summary>
    public static string Describe(Lang lang, Complex place) => (place.Real, place.Imaginary) switch
    {
        (0, 0) => lang.Pick("the beginning of all arrows", "der Anfang aller Pfeile"),
        (_, 0) => $"{Way(lang, place)}, {lang.Pick("on the number line", "auf der Zahlengeraden")}",
        (0, > 0) => $"{Way(lang, place)}, {lang.Pick("straight above 0", "senkrecht über der 0")}",
        (0, _) => $"{Way(lang, place)}, {lang.Pick("straight below 0", "senkrecht unter der 0")}",
        _ => Way(lang, place),
    };

    /// <summary>A sum of two ordinary numbers, as one writes it by hand: "2 − 1 = 1" and not "2 + −1 = 1".</summary>
    public static string Sum(Lang lang, double first, double second)
    {
        string sign = second < 0 ? lang.Culture().NumberFormat.NegativeSign : "+";
        return $"{PlaneNumber.Write(lang, first)}\u00A0{sign}\u00A0{PlaneNumber.Write(lang, Math.Abs(second))}\u00A0=\u00A0{PlaneNumber.Write(lang, first + second)}";
    }
}

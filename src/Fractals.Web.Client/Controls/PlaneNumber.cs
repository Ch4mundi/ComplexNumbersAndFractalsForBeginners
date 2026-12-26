using System.Numerics;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Client.Controls;

/// <summary>The only place that writes complex numbers, so that they look the same everywhere.</summary>
public static class PlaneNumber
{
    // The parts of a number stay on one line.
    private const char Space = '\u00A0';

    /// <summary>Writes a number as people do: 2 + 3i, -1.5 - i or 4i, in German -1,5 - i, and never "1i" or "2 + -3i".</summary>
    /// <param name="lang">The language of the page.</param>
    /// <param name="number">The number.</param>
    /// <param name="decimals">How many decimals at most. Zeros at the end are left out.</param>
    public static string Write(Lang lang, Complex number, int decimals = 2)
    {
        double real = Round(number.Real, decimals);
        double imaginary = Round(number.Imaginary, decimals);
        if (imaginary == 0)
        {
            return Part(lang, real);
        }

        string size = Math.Abs(imaginary) == 1 ? "i" : Part(lang, Math.Abs(imaginary)) + "i";
        string sign = imaginary < 0 ? lang.Culture().NumberFormat.NegativeSign : "";
        return real == 0 ? sign + size : $"{Part(lang, real)}{Space}{(imaginary < 0 ? sign : "+")}{Space}{size}";
    }

    /// <summary>Writes a number as a part of a calculation, with brackets if it needs some: (2 + i) + (−1 + 2i), but 2 + i.</summary>
    /// <param name="lang">The language of the page.</param>
    /// <param name="number">The number.</param>
    /// <param name="isFirst">At the beginning, a minus sign needs no brackets: −2 + i.</param>
    /// <param name="decimals">How many decimals at most.</param>
    public static string WriteInside(Lang lang, Complex number, bool isFirst = false, int decimals = 2)
    {
        double real = Round(number.Real, decimals);
        double imaginary = Round(number.Imaginary, decimals);
        bool isSum = real != 0 && imaginary != 0;
        string text = Write(lang, number, decimals);
        return isSum || (!isFirst && (real < 0 || imaginary < 0)) ? $"({text})" : text;
    }

    /// <summary>Writes a number as length and direction: 3.61 at 56°. The number 0 has no direction.</summary>
    /// <param name="lang">The language of the page.</param>
    /// <param name="number">The number.</param>
    /// <param name="decimals">How many decimals the length has at most.</param>
    public static string WriteTurned(Lang lang, Complex number, int decimals = 2)
    {
        double length = Round(number.Magnitude, decimals);
        return length == 0 ? "0" : $"{Part(lang, length)}{Space}{lang.Pick("at", "bei")}{Space}{WriteDirection(lang, number)}";
    }

    /// <summary>Writes only the direction, in whole degrees from 0 to 359.</summary>
    public static string WriteDirection(Lang lang, Complex number) =>
        $"{lang.Format(Math.Round(double.RadiansToDegrees(Direction(number))) % 360, "0")}°";

    /// <summary>
    /// The direction in radians, from 0 to almost 2π, always counted to the left. Complex.Phase goes from -π to π: an arc of -27°
    /// would not match the text "333°".
    /// </summary>
    public static double Direction(Complex number) => number.Phase < 0 ? number.Phase + Math.Tau : number.Phase + 0.0;

    // "+ 0.0" turns -0 into 0. Halves are rounded away from 0, as people learn it at school.
    private static double Round(double value, int decimals) => Math.Round(value, decimals, MidpointRounding.AwayFromZero) + 0.0;

    // As in Lang.Count: a separator only for numbers with at least five digits.
    private static string Part(Lang lang, double value) =>
        lang.Format(value, Math.Abs(value) < 10_000 ? "0.###############" : "#,0.###############");
}

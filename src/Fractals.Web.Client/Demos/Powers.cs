using System.Numerics;
using Fractals.Web.Client.Controls;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Client.Demos;

/// <summary>What chapter 3 says about multiplying, once and again and again.</summary>
public static class Powers
{
    /// <summary>The ring for w in "Again and again times w" moves in tenths.</summary>
    public const double Snap = 0.1;

    /// <summary>The ring for w in "Back at 1" moves in steps of three degrees: enough for 3, 4, 5, 6, 8, 10 and 12 steps.</summary>
    public const int SnapInDegrees = 3;

    /// <summary>After so many steps, the experiment ends. It does so earlier if the number is far away or almost 0.</summary>
    public const int Most = 60;

    private const double FarAway = 100;
    private const double AlmostZero = 0.01;

    /// <summary>1, w, w · w and so on, together one more than there are steps.</summary>
    public static Complex[] Way(Complex w, int steps)
    {
        var way = new Complex[steps + 1];
        way[0] = Complex.One;
        for (int i = 1; i <= steps; i++)
        {
            way[i] = way[i - 1] * w;
        }

        return way;
    }

    /// <summary>How many steps make sense for this w.</summary>
    public static int End(Complex w)
    {
        Complex[] way = Way(w, Most);
        int end = Array.FindIndex(way, place => place.Magnitude is > FarAway or < AlmostZero);
        return end < 0 ? Most : end;
    }

    /// <summary>
    /// 1 if w is longer than 1, -1 if it is shorter, 0 if it is exactly 1 long. Decided with whole tenths: for 0.6 + 0.8i, rounding could
    /// say something else.
    /// </summary>
    public static int CompareWithOne(Complex w)
    {
        int right = (int)Math.Round(w.Real / Snap);
        int up = (int)Math.Round(w.Imaginary / Snap);
        return (right * right + up * up).CompareTo(100);
    }

    /// <summary>"After 3 steps: −2 + 2i, length 2.828". Small numbers have one more decimal, so that they do not look like 0.</summary>
    public static string After(Lang lang, Complex w, int steps)
    {
        Complex place = Way(w, steps)[steps];
        string number = PlaneNumber.Write(lang, place, place.Magnitude < 1 ? 3 : 2);
        string length = PlaneNumber.Write(lang, place.Magnitude, 3);
        return steps == 1
            ? lang.Pick($"After one step: {number}, length {length}", $"Nach einem Schritt: {number}, Länge {length}")
            : lang.Pick($"After {steps} steps: {number}, length {length}", $"Nach {steps} Schritten: {number}, Länge {length}");
    }

    /// <summary>After how many steps a number on the circle with the radius 1 is back at 1, and how many times it has been around.</summary>
    /// <param name="degrees">Its direction, from 0 to 359.</param>
    public static (int Steps, int Rounds) Return(int degrees)
    {
        int common = (int)BigInteger.GreatestCommonDivisor(360, degrees);
        return (360 / common, degrees / common);
    }

    /// <summary>All the turns until then: "5 · 144° = 720°".</summary>
    public static string Turns(Lang lang, int degrees)
    {
        int steps = Return(degrees).Steps;
        return $"{steps}\u00A0·\u00A0{degrees}°\u00A0=\u00A0{lang.Count(steps * degrees)}°";
    }

    /// <summary>The same in rounds: "that is twice around".</summary>
    public static string Rounds(Lang lang, int degrees)
    {
        int rounds = Return(degrees).Rounds;
        string around = rounds switch
        {
            1 => lang.Pick("once", "einmal"),
            2 => lang.Pick("twice", "zweimal"),
            _ => lang.Pick($"{rounds} times", $"{rounds}-mal"),
        };
        return lang.Pick($"that is {around} around", $"also {around} herum");
    }

    /// <summary>The lengths of two numbers and of their product: "2 · 1.5 = 3".</summary>
    public static string Lengths(Lang lang, double first, double second) =>
        $"{PlaneNumber.Write(lang, first)}\u00A0·\u00A0{PlaneNumber.Write(lang, second)}\u00A0=\u00A0{PlaneNumber.Write(lang, first * second)}";

    /// <summary>The directions: "30° + 45° = 75°", and with a full turn "180° + 180° = 360°, the same as 0°".</summary>
    public static string Directions(Lang lang, int first, int second)
    {
        int sum = first + second;
        string text = $"{first}°\u00A0+\u00A0{second}°\u00A0=\u00A0{sum}°";
        return sum < 360 ? text : text + lang.Pick($", the same as {sum - 360}°", $", dasselbe wie {sum - 360}°");
    }

    /// <summary>The direction of a number in whole degrees, from 0 to 359.</summary>
    public static int Degrees(Complex number) => (int)Math.Round(double.RadiansToDegrees(PlaneNumber.Direction(number))) % 360;

    /// <summary>"w", "w²", "w¹²".</summary>
    public static string Name(int steps) => steps == 1 ? "w" : "w" + string.Concat($"{steps}".Select(digit => "⁰¹²³⁴⁵⁶⁷⁸⁹"[digit - '0']));
}

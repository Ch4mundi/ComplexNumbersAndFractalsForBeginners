using System.Numerics;
using Fractals.Core;
using Fractals.Web.Client.Controls;
using Fractals.Web.Client.Interop;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Client.Demos;

/// <summary>What chapter 5 says about squaring a number again and again.</summary>
/// <remarks>
/// A place is kept as a length and whole degrees. Multiplying two parts would not do: on the unit circle, squaring doubles every
/// rounding error, and after 50 steps the path would leave the circle.
/// </remarks>
public static class Squares
{
    /// <summary>The lengths of the start are multiples of this, so that exactly 1 can be hit.</summary>
    public const double Snap = 0.05;

    /// <summary>Where the start may be: between 0.1 and 1.5 away from 0, in every whole degree.</summary>
    public static readonly Track TrackOfTheStart = Track.Polar(shortest: 0.1, longest: 1.5, snap: Snap, snapInDegrees: 1);

    private const double FarAway = 100;
    private const double AlmostZero = 0.01;

    /// <summary>1 if the start is longer than 1, -1 if it is shorter, 0 if it is exactly 1 long.</summary>
    public static int CompareWithOne(Complex start) => ((int)Math.Round(start.Magnitude / Snap)).CompareTo((int)Math.Round(1 / Snap));

    /// <summary>The length after so many steps.</summary>
    public static double Length(Complex start, int steps) => CompareWithOne(start) == 0 ? 1 : Math.Pow(Math.Round(start.Magnitude, 6), Math.Pow(2, steps));

    /// <summary>The direction after so many steps, from 0 to 359.</summary>
    public static int Degrees(Complex start, int steps)
    {
        int degrees = Powers.Degrees(start);
        for (int i = 0; i < steps; i++)
        {
            degrees = degrees * 2 % 360;
        }

        return degrees;
    }

    /// <summary>The start and the places after it, together one more than there are steps.</summary>
    public static Complex[] Way(Complex start, int steps) =>
        [.. Enumerable.Range(0, steps + 1).Select(step => Polar.At(Degrees(start, step), Length(start, step)))];

    /// <summary>How many steps make sense: until the path is almost at 0, far away, or on the circle at a place where it has been before.</summary>
    public static int End(Complex start)
    {
        int end = 1;
        while (CompareWithOne(start) == 0 ? !HasBeenThere(start, end) : Length(start, end) is >= AlmostZero and <= FarAway)
        {
            end++;
        }

        return end;
    }

    /// <summary>The places that the path visits again and again. Empty if it does not stay on the circle.</summary>
    public static Complex[] Loop(Complex start)
    {
        if (CompareWithOne(start) != 0)
        {
            return [];
        }

        int end = End(start);
        int first = Enumerable.Range(0, end).First(step => Degrees(start, step) == Degrees(start, end));
        return Way(start, end - 1)[first..];
    }

    /// <summary>What the last step has done, and where the path leads.</summary>
    public static string Sentence(Lang lang, Complex start, int steps)
    {
        if (steps == 0)
        {
            return lang.Pick("This is the start: length ", "Das ist der Start: Länge ")
                + $"{Write(lang, Length(start, 0))}, {lang.Pick("direction", "Richtung")} {Degrees(start, 0)}°.";
        }

        int before = Degrees(start, steps - 1);
        int doubled = 2 * before;
        string around = doubled < 360 ? "" : lang.Pick($", the same as {doubled - 360}°", $", also {doubled - 360}°");
        string turn = lang.Pick($"the direction {before}° becomes {doubled}°{around}.", $"aus der Richtung {before}° wird {doubled}°{around}.");
        if (CompareWithOne(start) == 0)
        {
            return lang.Pick("The length stays 1, and ", "Die Länge bleibt 1, und ") + turn + " " + OnTheCircle(lang, start, steps);
        }

        (string from, string to) = (Write(lang, Length(start, steps - 1)), Write(lang, Length(start, steps)));
        return lang.Pick($"The length {from} becomes {to}, and ", $"Aus der Länge {from} wird {to}, und ") + turn + " " + (CompareWithOne(start) > 0
            ? lang.Pick("The path flees.", "Der Weg flieht.")
            : lang.Pick("The path leads to 0.", "Der Weg führt zur 0."));
    }

    private static string OnTheCircle(Lang lang, Complex start, int steps)
    {
        int stops = Loop(start).Length;
        return steps < End(start) ? ""
            : stops == 1 ? lang.Pick("From now on it stays there.", "Ab jetzt bleibt er dort.")
            : lang.Pick($"It has been there before: a loop of {stops} stops.", $"Dort war er schon: eine Schleife mit {stops} Stopps.");
    }

    private static bool HasBeenThere(Complex start, int step) => Enumerable.Range(0, step).Any(earlier => Degrees(start, earlier) == Degrees(start, step));

    // Small lengths have one more decimal, so that they do not look like 0.
    private static string Write(Lang lang, double length) => PlaneNumber.Write(lang, length, length switch { < 0.01 => 4, > 10 => 1, _ => 3 });
}

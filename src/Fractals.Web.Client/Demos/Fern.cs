using System.Numerics;
using Fractals.Core;
using Fractals.Web.Client.Interop;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Client.Demos;

/// <summary>
/// Michael Barnsley's fern. Of its four copies, the largest is made by a multiplication and an addition: times w, plus 1.6i. So the
/// pieces of its stem are the powers of w, placed one after the other, and the stem is a spiral.
/// </summary>
public static class Fern
{
    public const int Most = 40_000;

    private const double Step = 0.01; // of w
    private const double Longest = 0.9; // w

    /// <summary>The number w with which it looks like a fern.</summary>
    public static Complex Largest { get; } = new(0.85, -0.04);

    /// <summary>The first piece of the stem, from 0 to where the second one begins.</summary>
    public static Complex Shoot => Patterns.Shoot;

    /// <summary>
    /// The end of the second piece of the stem moves around the end of the first. It stays clearly shorter than the first one: with a
    /// w that is 1 long, the fern would never end.
    /// </summary>
    public static Track TrackOfTheRing { get; } =
        Track.Disc(radius: Longest * Shoot.Imaginary, snap: Step * Shoot.Imaginary, centre: Shoot, keySteps: 2);

    /// <summary>For each of <see cref="Patterns.Fern"/> how often the point jumps into it: about as often as it has a share in the picture.</summary>
    public static Jumps DrawLots() => new(Most, [85, 7, 7, 1], Random.Shared);

    public static Complex PlaceOf(Complex w) => Shoot + w * Shoot;

    public static Complex NumberAt(Complex place)
    {
        Complex w = (place - Shoot) / Shoot;
        return new Complex(Math.Round(w.Real, 2) + 0.0, Math.Round(w.Imaginary, 2) + 0.0);
    }

    /// <summary>How the pieces of the stem follow each other: length and direction of w.</summary>
    public static string Sentence(Lang lang, Complex w)
    {
        if (w == Complex.Zero)
        {
            return lang.Pick("Times 0, nothing is left of the second piece. The stem ends after the first one.",
                "Mal 0 bleibt vom zweiten Stück nichts übrig. Der Stängel endet nach dem ersten.");
        }

        string times = lang.Times(w.Magnitude);
        string degrees = $"{Math.Round(Math.Abs(double.RadiansToDegrees(w.Phase)))}°";
        bool isRight = w.Imaginary < 0;
        return w is { Imaginary: 0, Real: > 0 }
            ? lang.Pick(
                $"Each piece of the stem is {times} as long as the one before it and points in the same direction.",
                $"Jedes Stück des Stängels ist {times} so lang wie das davor und zeigt in dieselbe Richtung.")
            : lang.Pick(
                $"Each piece of the stem is {times} as long as the one before it and turned by {degrees} to the {(isRight ? "right" : "left")}.",
                $"Jedes Stück des Stängels ist {times} so lang wie das davor und um {degrees} nach {(isRight ? "rechts" : "links")} gedreht.");
    }
}

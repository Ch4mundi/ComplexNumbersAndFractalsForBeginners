using System.Numerics;
using Fractals.Core;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Client.Demos;

/// <summary>The heart of the Mandelbrot set or one of the round bulbs on it.</summary>
/// <param name="Stops">The path from 0 ends in a loop with so many stops, wherever c lies in it.</param>
/// <param name="Centre">The value of c with which this loop leads through 0 itself.</param>
/// <param name="Radius">About how large it is.</param>
/// <param name="Name">Where its number is written: inside the heart, where everything is black.</param>
public sealed record Bulb(int Stops, Complex Centre, double Radius, Complex Name);

/// <summary>The heart and its largest bulbs, and what the experiment says about them.</summary>
/// <remarks>
/// Every point on the edge of the heart belongs to an angle: walk once around, and it goes from 0 to a whole turn. At p/q of a turn sits
/// a bulb whose loop has q stops. Its radius is about sin(πp/q) / q². The largest bulb between two neighbours is the one with the sum of
/// their stops, because the fraction with the smallest q between p/q and r/s is (p + r)/(q + s).
/// </remarks>
public static class Bulbs
{
    // The path from 0 to the circle and back runs along the number line, so the numbers of the heart and the circle stand below it.
    private static readonly Complex s_below = new(0, -0.14);

    // Those in the upper half with a radius above 0.013, from the left to the right. Smaller ones cannot be hit on a phone.
    private static readonly (int P, int Q)[] s_turns = [(1, 2), (3, 7), (2, 5), (3, 8), (1, 3), (2, 7), (1, 4), (1, 5), (1, 6)];

    /// <summary>The heart itself, where the path from 0 comes to rest.</summary>
    public static Bulb Heart { get; } = new(1, 0, 0.5, s_below - 0.13);

    /// <summary>The bulbs from the left to the right, and the heart at the end.</summary>
    public static IReadOnlyList<Bulb> All { get; } = [.. s_turns.Select(turn => Find(turn.P, turn.Q)), Heart];

    /// <summary>The bulb with this centre.</summary>
    public static Bulb At(Complex centre) => All.First(bulb => bulb.Centre == centre);

    /// <summary>The loop: from 0 through all its stops back to 0.</summary>
    public static Complex[] Loop(Bulb bulb) => [.. Orbit.Points(Family.Mandelbrot, 0, bulb.Centre, bulb.Stops), 0];

    public static string Sentence(Lang lang, Bulb bulb) => bulb.Stops == 1
        ? lang.Pick("In the heart, the path from 0 comes to rest: one stop.", "Im Herzen kommt der Weg ab der 0 zur Ruhe: ein Stopp.")
        : lang.Pick($"Here the path from 0 is a loop of {bulb.Stops} stops.", $"Hier ist der Weg ab der 0 eine Schleife mit {bulb.Stops} Stopps.");

    // Begins where the bulb must be, and then goes to the c with which the path is exactly at 0 again after q steps.
    private static Bulb Find(int p, int q)
    {
        Complex turn = Complex.FromPolarCoordinates(1, Math.Tau * p / q);
        Complex edge = turn / 2 - turn * turn / 4;
        Complex outwards = (turn - turn * turn) / (turn - turn * turn).Magnitude;
        double radius = Math.Sin(Math.PI * p / q) / (q * q);
        Complex c = edge + radius * outwards;
        for (int i = 0; i < 30; i++)
        {
            (Complex z, Complex slope) = (0, 0);
            for (int step = 0; step < q; step++)
            {
                (z, slope) = (z * z + c, 2 * z * slope + 1);
            }

            c -= z / slope;
        }

        return new Bulb(q, c, radius, edge - 0.055 * outwards + (q == 2 ? s_below : 0));
    }
}

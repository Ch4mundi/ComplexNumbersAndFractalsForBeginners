using System.Numerics;

namespace Fractals.Core;

/// <summary>Counts how many steps an orbit needs until it is further away from 0 than 2.</summary>
/// <remarks>
/// As long as c itself is not further away than 2, nothing that has passed this distance ever comes back: the orbit flees.
/// All pictures and texts count in this one way, first look and then step. Otherwise they would differ by one.
/// </remarks>
public static class Escape
{
    /// <summary>The distance from 0 at which an orbit counts as fleeing.</summary>
    public const double Radius = 2;

    /// <summary>
    /// The distance up to which <see cref="Smooth"/> goes on. The larger, the smaller the jumps between two bands: here a few
    /// hundred-thousandths of a step. On the graphics card 100⁸, squared once more, still has to fit into a float.
    /// </summary>
    public const double SmoothRadius = 100;

    // From just above 2 to SmoothRadius takes about 30 steps. An orbit that needs longer does not flee at all, which is
    // possible only if c is further away than 2.
    private const int StepsToSmoothRadius = 64;

    /// <summary>How many steps the orbit takes until it is further away from 0 than 2, or the limit if it stays inside so long.</summary>
    /// <param name="family">The rule.</param>
    /// <param name="start">The first point: 0 for a Mandelbrot picture, the point of the picture for a Julia picture.</param>
    /// <param name="c">The number that is added in every step: the point of the picture for a Mandelbrot picture.</param>
    /// <param name="limit">After so many steps the search ends.</param>
    public static int Count(Family family, Complex start, Complex c, int limit) => Flee(family, start, c, limit).Steps;

    /// <summary>
    /// Like <see cref="Count"/>, but with decimals, for colours without visible bands: about the moment at which the orbit
    /// passes the distance 2 in the middle of a step. If it starts far outside, that moment lies before the beginning, and the
    /// number is negative. It is null exactly where <see cref="Count"/> reaches the limit.
    /// </summary>
    /// <param name="family">The rule.</param>
    /// <param name="start">The first point.</param>
    /// <param name="c">The number that is added in every step.</param>
    /// <param name="limit">After so many steps the search ends.</param>
    public static double? Smooth(Family family, Complex start, Complex c, int limit)
    {
        (int steps, double x, double y) = Flee(family, start, c, limit);
        if (steps == limit)
        {
            return null;
        }

        // Far away from 0, c no longer matters, and each step multiplies the logarithm of the distance by the power. So the
        // part of a step can be read from the logarithm.
        int last = steps + StepsToSmoothRadius;
        while (x * x + y * y <= SmoothRadius * SmoothRadius)
        {
            if (steps == last)
            {
                return null;
            }

            (x, y) = family.Next(x, y, c.Real, c.Imaginary);
            steps++;
        }

        double doublings = Math.Log(double.Hypot(x, y)) / Math.Log(Radius);
        return steps - Math.Log(doublings) / Math.Log(family.Power);
    }

    private static (int Steps, double X, double Y) Flee(Family family, Complex start, Complex c, int limit)
    {
        (double x, double y) = (start.Real, start.Imaginary);
        if (family == Family.Mandelbrot && start == Complex.Zero && IsInHeartOrCircle(c.Real, c.Imaginary))
        {
            return (limit, x, y);
        }

        int steps = 0;
        for (; steps < limit && x * x + y * y <= Radius * Radius; steps++)
        {
            (x, y) = family.Next(x, y, c.Real, c.Imaginary);
        }

        return (steps, x, y);
    }

    /// <summary>True in the two largest areas of the Mandelbrot set. Every c in them would need all steps up to the limit.</summary>
    internal static bool IsInHeartOrCircle(double x, double y)
    {
        double fromTip = x - 0.25;
        double q = fromTip * fromTip + y * y;
        return q * (q + fromTip) <= y * y / 4 || (x + 1) * (x + 1) + y * y <= 1.0 / 16;
    }
}

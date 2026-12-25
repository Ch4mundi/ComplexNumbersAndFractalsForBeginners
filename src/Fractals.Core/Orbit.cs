using System.Numerics;

namespace Fractals.Core;

/// <summary>The way of a point when the same rule is applied again and again.</summary>
public static class Orbit
{
    // So many steps an orbit gets to come close to its circle. Enough for c = 0.25, where it creeps towards 0.5.
    private const int StepsToSettle = 10_000;

    /// <summary>The first points of an orbit.</summary>
    /// <param name="family">The rule.</param>
    /// <param name="start">The first point.</param>
    /// <param name="c">The number that is added in every step.</param>
    /// <param name="count">
    /// How many points, including the start. There are fewer if the orbit flees so far that its numbers no longer fit into a
    /// double. This takes only about ten steps.
    /// </param>
    public static Complex[] Points(Family family, Complex start, Complex c, int count)
    {
        List<Complex> points = [];
        for (Complex z = start; points.Count < count && Complex.IsFinite(z); z = family.Next(z, c))
        {
            points.Add(z);
        }

        return [.. points];
    }

    /// <summary>
    /// How many points the circle has in which an orbit ends: 1 if it comes to rest, 2 if it jumps back and forth, and so on.
    /// Null if it flees or never repeats.
    /// </summary>
    /// <param name="family">The rule.</param>
    /// <param name="start">The first point.</param>
    /// <param name="c">The number that is added in every step.</param>
    /// <param name="longest">Longer circles are not found.</param>
    /// <param name="tolerance">
    /// Two points closer than this count as the same. Exactly where one circle turns into another, for example at c = -0.75, an
    /// orbit needs so long to settle that the answer can be either of the two.
    /// </param>
    public static int? CircleLength(Family family, Complex start, Complex c, int longest = 64, double tolerance = 1e-6)
    {
        Complex settled = start;
        for (int i = 0; i < StepsToSettle; i++)
        {
            settled = family.Next(settled, c);
        }

        // An orbit that flees has overflowed by now.
        if (!Complex.IsFinite(settled))
        {
            return null;
        }

        Complex z = settled;
        for (int length = 1; length <= longest; length++)
        {
            z = family.Next(z, c);
            if (Complex.Abs(z - settled) < tolerance)
            {
                return length;
            }
        }

        return null;
    }
}

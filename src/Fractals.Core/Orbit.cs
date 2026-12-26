using System.Numerics;

namespace Fractals.Core;

/// <summary>The way of a point when the same rule is applied again and again.</summary>
public static class Orbit
{
    // So many steps an orbit gets to come close to its circle. Enough for c = 0.25, where it creeps towards 0.5.
    private const int StepsToSettle = 10_000;

    // The square of a distance from 0. For every rule and every c that the pictures use, an orbit out there flees.
    private const double FarOutside = 1e6;

    // An orbit that has reached its circle repeats up to rounding errors. One that still moves by more is on its way.
    private const double Settled = 1e-12;
    private const double NearlyTheSame = 0.05;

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
    /// Null if it flees or never repeats. The parameters are those of <see cref="Circle"/>.
    /// </summary>
    public static int? CircleLength(Family family, Complex start, Complex c, int longest = 64, double tolerance = 1e-6) =>
        Circle(family, start, c, longest, tolerance)?.Length;

    /// <summary>
    /// The points of the circle in which an orbit ends, in the order in which it visits them: one if it comes to rest, two if it
    /// jumps back and forth, and so on. Null if it flees, or if no circle can be seen after 10,000 steps.
    /// </summary>
    /// <param name="family">The rule.</param>
    /// <param name="start">The first point.</param>
    /// <param name="c">The number that is added in every step.</param>
    /// <param name="longest">Longer circles are not found.</param>
    /// <param name="tolerance">Two points closer than this count as the same.</param>
    public static Complex[]? Circle(Family family, Complex start, Complex c, int longest = 64, double tolerance = 1e-6)
    {
        (double x, double y) = (start.Real, start.Imaginary);
        for (int i = 0; i < StepsToSettle; i++)
        {
            (x, y) = family.Next(x, y, c.Real, c.Imaginary);

            // Far outside, nothing comes back.
            if (!(x * x + y * y < FarOutside))
            {
                return null;
            }
        }

        List<Complex> stops = [new(x, y)];
        while (true)
        {
            Complex next = family.Next(stops[^1], c);
            double difference = (next - stops[0]).Magnitude;
            if (difference < tolerance)
            {
                return difference < Settled ? [.. stops] : Shorten(stops);
            }

            if (stops.Count == longest)
            {
                return null;
            }

            stops.Add(next);
        }
    }

    // Where one circle turns into another, an orbit approaches its end so slowly that 10,000 steps are not enough: at c = -0.75 it
    // still jumps back and forth around the point where it will come to rest. Its stops nearly coincide. So the shortest circle
    // counts that fits at every stop.
    private static Complex[] Shorten(List<Complex> stops)
    {
        int length = Enumerable.Range(1, stops.Count).First(length => stops.Count % length == 0
            && stops.Select((stop, i) => (stops[(i + length) % stops.Count] - stop).Magnitude).All(distance => distance < NearlyTheSame));
        return [.. stops.Take(length)];
    }
}

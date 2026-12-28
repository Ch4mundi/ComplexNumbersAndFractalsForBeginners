using System.Numerics;

namespace Fractals.Core;

/// <summary>By which rule a point jumps.</summary>
public enum AttractorRule
{
    /// <summary>x' = sin(a·y) + c·cos(a·x) and y' = sin(b·x) + d·cos(b·y), by Clifford Pickover.</summary>
    Clifford,

    /// <summary>x' = sin(a·y) - cos(b·x) and y' = sin(c·x) - cos(d·y), by Peter de Jong.</summary>
    DeJong,
}

/// <summary>
/// A point that jumps by a strict rule and still in a way that nobody can foresee. The places where it lands make a picture that hardly
/// depends on the start: the attractor.
/// </summary>
/// <param name="Rule">The rule.</param>
/// <param name="A">The first setting.</param>
/// <param name="B">The second setting.</param>
/// <param name="C">The third setting.</param>
/// <param name="D">The fourth setting.</param>
public sealed record Attractor(AttractorRule Rule, double A, double B, double C, double D)
{
    // After so many, the way to the attractor is over.
    private const int JumpsToArrive = 1000;

    // A point that ends in a loop comes closer to it with every jump. After so many, only rounding errors are left.
    private const int JumpsToSettle = 20_000;
    private const int LongestLoop = 500;
    private const double SamePlace = 1e-9;

    /// <summary>Where the point begins in every picture. It hardly ever matters: only a few settings have two attractors.</summary>
    public static Complex Start { get; } = new(0.1, 0.1);

    /// <summary>
    /// No jump leads further away from 0 than this, to the right or left and up or down: sine and cosine lie between -1 and 1.
    /// </summary>
    public (double Right, double Up) Reach => Rule == AttractorRule.Clifford ? (1 + Math.Abs(C), 1 + Math.Abs(D)) : (2, 2);

    /// <summary>Where the point is after the next jump.</summary>
    public Complex Next(Complex place)
    {
        (double x, double y) = (place.Real, place.Imaginary);
        return Rule == AttractorRule.Clifford
            ? new(Math.Sin(A * y) + C * Math.Cos(A * x), Math.Sin(B * x) + D * Math.Cos(B * y))
            : new(Math.Sin(A * y) - Math.Cos(B * x), Math.Sin(C * x) - Math.Cos(D * y));
    }

    /// <summary>The start and the places where the point lands after it.</summary>
    /// <param name="start">Where the point is before the first jump.</param>
    /// <param name="count">How many places, including the start.</param>
    public Complex[] Places(Complex start, int count)
    {
        var places = new Complex[count];
        for (int i = 0; i < count; i++, start = Next(start))
        {
            places[i] = start;
        }

        return places;
    }

    /// <summary>Where the point is when it has arrived at the attractor. The places on the way there do not belong into a picture.</summary>
    /// <param name="start">Where the point is before the first jump.</param>
    public Complex Arrive(Complex start) => Places(start, JumpsToArrive + 1)[^1];

    /// <summary>Jumps many times and counts every landing.</summary>
    /// <param name="place">Where the point is.</param>
    /// <param name="jumps">How many times it jumps.</param>
    /// <param name="map">The picture.</param>
    /// <returns>Where the point is then.</returns>
    public Complex Jump(Complex place, int jumps, HitMap map)
    {
        // The same as Next, but without looking at the rule and making a new number for each jump: this loop runs a hundred million times.
        (double a, double b, double c, double d) = (A, B, C, D);
        (double x, double y) = (place.Real, place.Imaginary);
        if (Rule == AttractorRule.Clifford)
        {
            for (int i = 0; i < jumps; i++)
            {
                double right = Math.Sin(a * y) + c * Math.Cos(a * x);
                y = Math.Sin(b * x) + d * Math.Cos(b * y);
                x = right;
                map.Hit(x, y);
            }
        }
        else
        {
            for (int i = 0; i < jumps; i++)
            {
                double right = Math.Sin(a * y) - Math.Cos(b * x);
                y = Math.Sin(c * x) - Math.Cos(d * y);
                x = right;
                map.Hit(x, y);
            }
        }

        return new Complex(x, y);
    }

    /// <summary>
    /// The places of the loop in which the point ends, in the order in which it visits them. Null if none can be seen: then it goes on to
    /// new places forever, or the loop has more than 500 stops.
    /// </summary>
    /// <param name="start">Where the point is before the first jump.</param>
    public Complex[]? Loop(Complex start)
    {
        Complex place = start;
        for (int i = 0; i < JumpsToSettle; i++)
        {
            place = Next(place);
        }

        List<Complex> stops = [place];
        while (stops.Count <= LongestLoop)
        {
            Complex next = Next(stops[^1]);
            if ((next - place).Magnitude < SamePlace)
            {
                return [.. stops];
            }

            stops.Add(next);
        }

        return null;
    }
}

using System.Numerics;

namespace Fractals.Core;

/// <summary>What a rule does with z before it multiplies.</summary>
public enum Fold
{
    /// <summary>Nothing.</summary>
    None,

    /// <summary>Both parts of z become positive.</summary>
    MakePositive,

    /// <summary>z is mirrored at the horizontal axis.</summary>
    Mirror,
}

/// <summary>One member of the Mandelbrot family: the rule that leads from one point to the next.</summary>
/// <remarks>
/// A rule makes two kinds of pictures. In a Mandelbrot picture every orbit starts at 0, and c is the point of the picture. In
/// a Julia picture c is the same everywhere, and the orbit starts at the point of the picture. Everything in this library
/// takes a start and c, and so works for both.
/// </remarks>
public sealed class Family
{
    /// <summary>The largest power that <see cref="WithPower"/> accepts.</summary>
    public const int HighestPower = 8;

    private Family(int power, Fold fold = Fold.None)
    {
        Power = power;
        Fold = fold;
    }

    private static readonly Family[] Powers = [.. Enumerable.Range(2, HighestPower - 1).Select(power => new Family(power))];

    /// <summary>z² + c, the rule of the Mandelbrot set.</summary>
    public static Family Mandelbrot => Powers[0];

    /// <summary>Like the Mandelbrot set, but both parts of z are made positive before squaring.</summary>
    public static Family BurningShip { get; } = new(2, Fold.MakePositive);

    /// <summary>Like the Mandelbrot set, but z is mirrored at the horizontal axis before squaring.</summary>
    public static Family Tricorn { get; } = new(2, Fold.Mirror);

    /// <summary>The rule z³ + c, z⁴ + c and so on. The power 2 is the Mandelbrot set.</summary>
    /// <param name="power">How often z is multiplied, from 2 to <see cref="HighestPower"/>.</param>
    public static Family WithPower(int power)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(power, 2);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(power, HighestPower);
        return Powers[power - 2];
    }

    /// <summary>The power in the rule: 2 where z is squared.</summary>
    public int Power { get; }

    /// <summary>What happens to z before.</summary>
    public Fold Fold { get; }

    /// <summary>The point after z.</summary>
    public Complex Next(Complex z, Complex c)
    {
        (double x, double y) = Next(z.Real, z.Imaginary, c.Real, c.Imaginary);
        return new Complex(x, y);
    }

    /// <summary>The point after x + yi, for loops with millions of steps.</summary>
    public (double X, double Y) Next(double x, double y, double cx, double cy)
    {
        switch (Fold)
        {
            case Fold.MakePositive: (x, y) = (Math.Abs(x), Math.Abs(y)); break;
            case Fold.Mirror: y = -y; break;
        }

        // The square is written out because it is by far the most frequent case.
        (double powerX, double powerY) = (x * x - y * y, 2 * x * y);
        for (int i = 2; i < Power; i++)
        {
            (powerX, powerY) = (powerX * x - powerY * y, powerX * y + powerY * x);
        }

        return (powerX + cx, powerY + cy);
    }
}

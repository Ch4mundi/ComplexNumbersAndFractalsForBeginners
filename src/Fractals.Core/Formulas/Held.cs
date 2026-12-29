using System.Numerics;

namespace Fractals.Core.Formulas;

/// <summary>Calculates with complex numbers that never become infinite.</summary>
/// <remarks>
/// A formula of a visitor may divide by 0, or become larger than anything that the graphics card can write down. What happens then differs from card
/// to card, and some do not know "no number" at all. So every result is held: neither part goes beyond <see cref="Largest"/>, and dividing by 0 leads
/// there. js/fractal.js does exactly the same with seven digits. Both have to change together.
/// </remarks>
public static class Held
{
    /// <summary>No part of a number is larger. Two products of such parts and their sum still fit into a number of the graphics card.</summary>
    public const double Largest = 1e18;

    // The square of the smallest number that can be told from 0.
    private const double SmallestSquare = 1e-36;

    // Beyond this, a number of the graphics card has no decimals left, and nobody knows its angle any more.
    private const double LargestAngle = 1e6;

    // Where exp, sinh and cosh reach the largest number, and where tan has long arrived at i.
    private const double LargestExponent = 42, LargestForTan = 20;

    /// <summary>The number itself, or the nearest one that is allowed.</summary>
    public static Complex Hold(double x, double y) => new(Math.Clamp(x, -Largest, Largest), Math.Clamp(y, -Largest, Largest));

    public static Complex Plus(Complex a, Complex b) => Hold(a.Real + b.Real, a.Imaginary + b.Imaginary);

    public static Complex Minus(Complex a, Complex b) => Hold(a.Real - b.Real, a.Imaginary - b.Imaginary);

    public static Complex Times(Complex a, Complex b) =>
        Hold(a.Real * b.Real - a.Imaginary * b.Imaginary, a.Real * b.Imaginary + a.Imaginary * b.Real);

    public static Complex DividedBy(Complex a, Complex b)
    {
        double size = Math.Max(Math.Abs(b.Real), Math.Abs(b.Imaginary));
        if (size < 1 / Largest)
        {
            return Largest;
        }

        // First without its size, or the square of a small number would be 0 on the card.
        (double x, double y) = (b.Real / size, b.Imaginary / size);
        double square = x * x + y * y;
        return Hold((a.Real * x + a.Imaginary * y) / square / size, (a.Imaginary * x - a.Real * y) / square / size);
    }

    /// <summary>A whole power, from minus to plus <see cref="PairTerm.HighestWholePower"/>.</summary>
    public static Complex Power(Complex z, int power)
    {
        Complex result = 1;
        for (int rest = Math.Abs(power); rest > 0; rest >>= 1)
        {
            result = (rest & 1) == 1 ? Times(result, z) : result;
            z = Times(z, z);
        }

        return power < 0 ? DividedBy(1, result) : result;
    }

    /// <summary>Any other power.</summary>
    public static Complex Power(Complex z, Complex power) => Exp(Times(power, Log(z)));

    public static Complex Exp(Complex z)
    {
        double size = Math.Exp(Math.Min(z.Real, LargestExponent)), angle = Angle(z.Imaginary);
        return Hold(size * Math.Cos(angle), size * Math.Sin(angle));
    }

    /// <summary>The logarithm whose angle lies between minus and plus half a turn. For 0 it is a number far to the left.</summary>
    public static Complex Log(Complex z) => new(
        Math.Log(Math.Max(z.Real * z.Real + z.Imaginary * z.Imaginary, SmallestSquare)) / 2,
        Math.Atan2(z.Imaginary + 0.0, z.Real)); // a zero with a minus would lead to the other side of the cut

    public static Complex Sqrt(Complex z)
    {
        double half = Math.Sqrt((Length(z) + Math.Abs(z.Real)) / 2);
        return half == 0 ? 0
            : z.Real >= 0 ? new Complex(half, z.Imaginary / (2 * half))
            : new Complex(Math.Abs(z.Imaginary) / (2 * half), z.Imaginary < 0 ? -half : half);
    }

    public static Complex Sin(Complex z)
    {
        (double angle, double exponent) = (Angle(z.Real), Exponent(z.Imaginary));
        return Hold(Math.Sin(angle) * Math.Cosh(exponent), Math.Cos(angle) * Math.Sinh(exponent));
    }

    public static Complex Cos(Complex z)
    {
        (double angle, double exponent) = (Angle(z.Real), Exponent(z.Imaginary));
        return Hold(Math.Cos(angle) * Math.Cosh(exponent), -Math.Sin(angle) * Math.Sinh(exponent));
    }

    public static Complex Tan(Complex z)
    {
        double angle = 2 * Angle(z.Real), exponent = 2 * Math.Clamp(z.Imaginary, -LargestForTan, LargestForTan);
        double below = Math.Max(Math.Cos(angle) + Math.Cosh(exponent), 1 / Largest);
        return Hold(Math.Sin(angle) / below, Math.Sinh(exponent) / below);
    }

    public static Complex Sinh(Complex z)
    {
        (double exponent, double angle) = (Exponent(z.Real), Angle(z.Imaginary));
        return Hold(Math.Sinh(exponent) * Math.Cos(angle), Math.Cosh(exponent) * Math.Sin(angle));
    }

    public static Complex Cosh(Complex z)
    {
        (double exponent, double angle) = (Exponent(z.Real), Angle(z.Imaginary));
        return Hold(Math.Cosh(exponent) * Math.Cos(angle), Math.Sinh(exponent) * Math.Sin(angle));
    }

    /// <summary>The distance from 0.</summary>
    public static double Length(Complex z) => Math.Sqrt(z.Real * z.Real + z.Imaginary * z.Imaginary);

    private static double Angle(double angle) => Math.Abs(angle) > LargestAngle ? 0 : angle;

    private static double Exponent(double exponent) => Math.Clamp(exponent, -LargestExponent, LargestExponent);
}

using System.Globalization;
using System.Numerics;

namespace Fractals.Core.Tests;

/// <summary>
/// The truth for the tests: whole numbers of any length that stand for number · 2^digits. Slow, but there is nothing to get
/// wrong.
/// </summary>
internal sealed class Exact(int digits)
{
    public BigInteger Of(double value)
    {
        double scaled = Math.ScaleB(value, digits);
        Assert.That(scaled, Is.EqualTo(Math.Floor(scaled)), "too few digits for this number");
        return new BigInteger(scaled);
    }

    public BigInteger Of(TwoDoubles value) => Of(value.High) + Of(value.Low);

    /// <summary>A pair of doubles for a decimal number with any number of digits.</summary>
    public TwoDoubles Pair(string text)
    {
        int decimals = text.Length - 1 - text.IndexOf('.');
        BigInteger all = BigInteger.Parse(text.Replace(".", ""), CultureInfo.InvariantCulture);
        BigInteger value = (all << digits) / BigInteger.Pow(10, decimals);
        double high = ToDouble(value);
        return new TwoDoubles(high, ToDouble(value - Of(high)));
    }

    public double ToDouble(BigInteger value) => Math.ScaleB((double)value, -digits);

    public (BigInteger X, BigInteger Y) Next(BigInteger x, BigInteger y, BigInteger cx, BigInteger cy) =>
        ((x * x >> digits) - (y * y >> digits) + cx, (x * y >> (digits - 1)) + cy);

    /// <summary>The same as <see cref="Escape.Count"/> for the Mandelbrot set.</summary>
    public int Count(BigInteger cx, BigInteger cy, int limit)
    {
        BigInteger four = new BigInteger(4) << digits;
        (BigInteger x, BigInteger y) = (0, 0);
        int n = 0;
        for (; n < limit && (x * x >> digits) + (y * y >> digits) <= four; n++)
        {
            (x, y) = Next(x, y, cx, cy);
        }

        return n;
    }
}

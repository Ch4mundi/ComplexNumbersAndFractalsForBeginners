using System.Globalization;

namespace Fractals.Core;

/// <summary>
/// A number with about 32 digits: the sum of two doubles, of which the second holds what no longer fits into the first.
/// </summary>
/// <remarks>
/// At a zoom of 10¹³ two neighbouring pixels differ only in the 16th digit, where a double ends. The methods for adding and
/// multiplying are those of Knuth and Dekker. They need nothing but doubles, and so they are fast in the browser too.
/// </remarks>
public readonly record struct TwoDoubles
{
    // 2²⁷ + 1. Multiplying with it cuts a double into two halves of 26 digits, whose products are exact.
    // Math.FusedMultiplyAdd would do without the cut, but in the browser it may be emulated and slow.
    private const double Splitter = 134217729;

    /// <summary>The number high + low.</summary>
    /// <param name="high">The larger part.</param>
    /// <param name="low">The smaller part.</param>
    public TwoDoubles(double high, double low = 0) => (High, Low) = ExactSum(high, low);

    /// <summary>The number as precisely as one double can hold it.</summary>
    public double High { get; }

    /// <summary>What is missing in <see cref="High"/>.</summary>
    public double Low { get; }

    /// <summary>A double is always exactly representable.</summary>
    public static implicit operator TwoDoubles(double value) => new(value);

    /// <summary>The nearest double.</summary>
    public static explicit operator double(TwoDoubles value) => value.High;

    /// <summary>The same number with the other sign.</summary>
    public static TwoDoubles operator -(TwoDoubles value) => new(-value.High, -value.Low);

    /// <summary>The sum.</summary>
    public static TwoDoubles operator +(TwoDoubles a, TwoDoubles b)
    {
        (double sum, double error) = ExactSum(a.High, b.High);
        (double lowSum, double lowError) = ExactSum(a.Low, b.Low);
        (sum, error) = ExactSum(sum, error + lowSum);
        return new TwoDoubles(sum, error + lowError);
    }

    /// <summary>The difference.</summary>
    public static TwoDoubles operator -(TwoDoubles a, TwoDoubles b) => a + -b;

    /// <summary>The product.</summary>
    public static TwoDoubles operator *(TwoDoubles a, TwoDoubles b)
    {
        (double product, double error) = ExactProduct(a.High, b.High);
        return new TwoDoubles(product, error + (a.High * b.Low + a.Low * b.High));
    }

    /// <summary>
    /// The number as text from which <see cref="TryParse"/> makes exactly the same number again, such as 0.1 or 0.1~3E-18.
    /// It consists only of characters that may stand in an address.
    /// </summary>
    public override string ToString() => Low == 0 ? Text(High) : $"{Text(High)}~{Text(Low)}";

    /// <summary>Reads a text written by <see cref="ToString"/>, or a plain decimal number.</summary>
    /// <param name="text">The text. It may come from a link, and so from anyone.</param>
    /// <param name="value">The number, or 0 if the text is not one.</param>
    /// <returns>False if the text is not a finite number.</returns>
    public static bool TryParse(string? text, out TwoDoubles value)
    {
        value = default;
        string[] parts = (text ?? "").Split('~');
        double low = 0;
        if (parts.Length > 2 || !TryParseDouble(parts[0], out double high) || (parts.Length == 2 && !TryParseDouble(parts[1], out low)))
        {
            return false;
        }

        // Very large numbers become infinite when they are read or added.
        if (!double.IsFinite(high) || !double.IsFinite(low) || !double.IsFinite(high + low))
        {
            return false;
        }

        value = new TwoDoubles(high, low);
        return true;
    }

    private static string Text(double value) => value.ToString("R", CultureInfo.InvariantCulture).Replace("+", "");

    private static bool TryParseDouble(string text, out double value) =>
        double.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent, CultureInfo.InvariantCulture, out value);

    // The rounded sum, and what rounding took away. Both together are exact.
    private static (double Sum, double Error) ExactSum(double a, double b)
    {
        double sum = a + b;
        double partOfB = sum - a;
        return (sum, (a - (sum - partOfB)) + (b - partOfB));
    }

    // The rounded product, and what rounding took away. Both together are exact.
    private static (double Product, double Error) ExactProduct(double a, double b)
    {
        double product = a * b;
        (double aHigh, double aLow) = Split(a);
        (double bHigh, double bLow) = Split(b);
        return (product, ((aHigh * bHigh - product) + aHigh * bLow + aLow * bHigh) + aLow * bLow);
    }

    private static (double High, double Low) Split(double value)
    {
        double t = Splitter * value;
        double high = t - (t - value);
        return (high, value - high);
    }
}

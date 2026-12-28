using System.Globalization;
using System.Numerics;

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
    /// The number as text with so many decimals at most, such as -0.743643887037158705. Zeros at the end are left out. It is the same in every
    /// language and consists only of characters that may stand in an address.
    /// </summary>
    public string ToText(int decimals)
    {
        // A double is a whole number times a power of 2. So everything can be calculated with whole numbers, and nothing is lost.
        (BigInteger high, int highShift) = Whole(High);
        (BigInteger low, int lowShift) = Whole(Low);
        int shift = Math.Max(highShift, lowShift);
        BigInteger all = (high << (shift - highShift)) + (low << (shift - lowShift));

        BigInteger scaled = BigInteger.Abs(all) * BigInteger.Pow(10, decimals);
        BigInteger rounded = shift == 0 ? scaled : (scaled + (BigInteger.One << (shift - 1))) >> shift;
        string digits = rounded.ToString(CultureInfo.InvariantCulture).PadLeft(decimals + 1, '0');
        string text = decimals == 0 ? digits : $"{digits[..^decimals]}.{digits[^decimals..]}".TrimEnd('0').TrimEnd('.');
        return all.Sign < 0 && !rounded.IsZero ? $"-{text}" : text;
    }

    /// <summary>Reads a decimal number. All its digits count, as long as they fit into two doubles.</summary>
    /// <param name="text">The text. It may come from a link, and so from anyone.</param>
    /// <param name="value">The number, or 0 if the text is not one.</param>
    /// <returns>False if the text is not a finite number.</returns>
    public static bool TryParse(string? text, out TwoDoubles value)
    {
        value = default;
        if (text is null or { Length: > LongestText }
            || !double.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent, CultureInfo.InvariantCulture, out double high)
            || !double.IsFinite(high))
        {
            return false;
        }

        value = high;
        string[] parts = text.TrimStart('-', '+').Split('.');
        if (parts.Length == 2 && text.All(sign => char.IsAsciiDigit(sign) || sign is '.' or '-' or '+'))
        {
            // What is missing between the double and the decimal number, as a fraction of whole numbers.
            BigInteger digits = BigInteger.Parse($"0{parts[0]}{parts[1]}", CultureInfo.InvariantCulture), one = BigInteger.Pow(10, parts[1].Length);
            (BigInteger whole, int shift) = Whole(high);
            BigInteger missing = ((text[0] == '-' ? -digits : digits) << shift) - whole * one;
            value = new TwoDoubles(high, Math.ScaleB((double)((missing << ExtraDigits) / one), -shift - ExtraDigits));
        }

        return true;
    }

    // Longer than any number that somebody could have meant.
    private const int LongestText = 60;

    // More than a double has, so that dividing whole numbers loses nothing.
    private const int ExtraDigits = 64;

    // The whole number and the shift with which value = whole / 2^shift.
    private static (BigInteger Whole, int Shift) Whole(double value)
    {
        const int DigitsOfADouble = 52;
        if (value == 0)
        {
            return (0, 0);
        }

        int shift = DigitsOfADouble - Math.ILogB(value);
        BigInteger whole = new(Math.ScaleB(value, shift));
        return shift >= 0 ? (whole, shift) : (whole << -shift, 0);
    }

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

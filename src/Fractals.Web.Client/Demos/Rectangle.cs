using System.Globalization;
using System.Numerics;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Client.Demos;

/// <summary>A rectangle with the area 2 that becomes a square: each new width is the average of width and height.</summary>
public sealed class Rectangle
{
    /// <summary>So many digits of each width are shown.</summary>
    public const int Digits = 24;

    // The side of the square, with all digits that this type has. The next ones would be 096.
    private const decimal Root = 1.4142135623730950488016887242m;

    private readonly List<decimal> _widths;

    /// <summary>Begins with a guess.</summary>
    /// <param name="width">The width, one of <see cref="Guesses"/>.</param>
    public Rectangle(decimal width) => _widths = [width];

    /// <summary>The widths that the visitor can choose, from 1 to 4.</summary>
    public static IReadOnlyList<decimal> Guesses { get; } = [.. Enumerable.Range(10, 31).Select(tenths => tenths / 10m)];

    /// <summary>The guess, and the width after each step.</summary>
    public IReadOnlyList<decimal> Widths => _widths;

    public int Steps => _widths.Count - 1;

    public decimal Width => _widths[^1];

    /// <summary>True if all digits that are shown are right.</summary>
    public bool IsDone => RightDigits(Width) == Digits;

    /// <summary>The height that belongs to a width, so that the area is 2.</summary>
    public static decimal Height(decimal width) => 2 / width;

    /// <summary>The upper right corner of the rectangle with this width. The lower left one is at 0.</summary>
    public static Complex Corner(double width) => new(width, 2 / width);

    /// <summary>Makes a better guess.</summary>
    public void Improve() => _widths.Add((Width + Height(Width)) / 2);

    /// <summary>How many digits are right, counted from the beginning until the first wrong one.</summary>
    public static int RightDigits(decimal width) => Write(width).Zip(Write(Root)).TakeWhile(pair => pair.First == pair.Second).Count(pair => pair.First != '.');

    /// <summary>A width as it is shown: the right digits, and the others.</summary>
    public static (string Right, string Wrong) Split(Lang lang, decimal width)
    {
        string text = Write(width);
        int digits = RightDigits(width);
        int end = digits > 1 ? digits + 1 : digits; // the point counts as soon as something right follows it
        text = text.Replace(".", lang.Culture().NumberFormat.NumberDecimalSeparator);
        return (text[..end], text[end..]);
    }

    /// <summary>How good the guess is.</summary>
    public string Sentence(Lang lang)
    {
        if (Steps == 0)
        {
            return lang.Pick(
                "One side is too long, the other one too short. The average of both is the next guess.",
                "Eine Seite ist zu lang, die andere zu kurz. Der Mittelwert von beiden ist die nächste Schätzung.");
        }

        string after = Steps == 1 ? lang.Pick("After one step", "Nach einem Schritt") : lang.Pick($"After {Steps} steps", $"Nach {Steps} Schritten");
        return RightDigits(Width) switch
        {
            0 => lang.Pick($"{after}, no digit is right yet.", $"{after} stimmt noch keine Ziffer."),
            1 => lang.Pick($"{after}, one digit is right.", $"{after} stimmt eine Ziffer."),
            Digits => lang.Pick($"{after}, all {Digits} digits are right.", $"{after} stimmen alle {Digits} Ziffern."),
            var digits => lang.Pick($"{after}, {digits} digits are right.", $"{after} stimmen {digits} Ziffern."),
        };
    }

    // Cut off, not rounded: the last digit of a number that goes on would otherwise be a wrong one.
    private static string Write(decimal width)
    {
        const decimal LastDigit = 1e-23m;
        return (width - width % LastDigit).ToString("F23", CultureInfo.InvariantCulture);
    }
}

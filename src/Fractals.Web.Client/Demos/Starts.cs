using System.Numerics;
using Fractals.Core;
using Fractals.Web.Client.Interop;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Client.Demos;

/// <summary>What chapter 6 says about a start and its colour, and the picture that all starts make together.</summary>
public static class Starts
{
    /// <summary>The visitor can drag the start in steps of this size.</summary>
    public const double Snap = 0.1;

    /// <summary>How far the start may go. Beyond a distance of 2 there is only one colour.</summary>
    public const double Reach = 2.1;

    /// <summary>The numbers c to choose from. The visitor knows all of them from chapter 5: a circle, and loops with two and three stops.</summary>
    public static readonly IReadOnlyList<Complex> Numbers = [0, -1, new(-0.12, 0.75)];

    /// <summary>The distances of the dots: at first a coarse picture, then finer ones.</summary>
    public static readonly IReadOnlyList<double> Distances = [0.1, 0.05, 0.025];

    /// <summary>So many colours for numbers of steps are explained beside the picture.</summary>
    public const int Explained = 10;

    // The slowest of all these starts flees after 59 steps, so nothing that is still there after 100 will ever leave.
    private const int Longest = 100;

    // The picture is wider than high. Beyond this, nothing can be seen even in the widest window.
    private const double HalfWidth = 5;
    private const double HalfHeight = 2.2;

    /// <summary>The number of the colour for a start that stays. All smaller numbers are numbers of steps.</summary>
    public const byte Black = Longest;

    /// <summary>
    /// The colours of all pictures in this chapter. With them, the picture for c = 0.26 is bright inside, just after everything there was
    /// black for c = 0.25.
    /// </summary>
    public static readonly Colouring Colouring = new(Palette.Classic, Density: 0.3, Shift: 0.6);

    /// <summary>One colour for each number of steps, and black at the end.</summary>
    public static readonly string[] Colours = [.. Enumerable.Range(0, Longest).Select(Hex), "#000000"];

    /// <summary>After how many steps the path is further away than 2, or null if it stays.</summary>
    public static int? Steps(Complex start, Complex c) => Kind(start, c) is var kind and < Black ? kind : null;

    /// <summary>The number of the colour: that of the steps, or <see cref="Black"/>.</summary>
    public static byte Kind(Complex start, Complex c) =>
        c == Complex.Zero ? KindWithoutC(start) : (byte)Escape.Count(Family.Mandelbrot, start, c, Longest);

    /// <summary>All starts at this distance from each other, row by row from the top.</summary>
    public static Complex[] Grid(double distance)
    {
        (int right, int up) = (Half(HalfWidth, distance), Half(HalfHeight, distance));
        return [.. from row in Enumerable.Range(-up, 2 * up + 1)
                   from column in Enumerable.Range(-right, 2 * right + 1)
                   select new Complex(Math.Round(column * distance, 3), Math.Round(-row * distance, 3))];
    }

    /// <summary>How many starts one row of the grid has.</summary>
    public static int RowLength(double distance) => 2 * Half(HalfWidth, distance) + 1;

    /// <summary>What has become of the path.</summary>
    public static string Sentence(Lang lang, int? steps) => steps switch
    {
        null => lang.Pick("The path stays, so the start is black.", "Der Weg bleibt, also ist der Start schwarz."),
        0 => lang.Pick("This start is already further away than 2.", "Schon der Start ist weiter weg als 2."),
        1 => lang.Pick("After one step, the path is further away than 2.", "Nach einem Schritt ist der Weg weiter weg als 2."),
        _ => lang.Pick($"After {steps} steps, the path is further away than 2.", $"Nach {steps} Schritten ist der Weg weiter weg als 2."),
    };

    // On the unit circle, a rounding error doubles with every step, and 0.6 + 0.8i would flee after 55 of them. Decimal numbers are exact.
    private static byte KindWithoutC(Complex start)
    {
        (decimal x, decimal y) = ((decimal)start.Real, (decimal)start.Imaginary);
        return x * x + y * y <= 1 ? Black : (byte)Escape.Count(Family.Mandelbrot, start, 0, Longest);
    }

    private static int Half(double length, double distance) => (int)Math.Round(length / distance);

    private static string Hex(int steps)
    {
        (byte red, byte green, byte blue) = (Colouring with { HasBands = true }).At(steps, steps);
        return $"#{red:x2}{green:x2}{blue:x2}";
    }
}

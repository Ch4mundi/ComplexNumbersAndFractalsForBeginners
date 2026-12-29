using System.Numerics;
using Fractals.Core;

namespace Fractals.Web.Client.Interop;

/// <summary>A picture of a fractal that C# calculates pixel by pixel, without the graphics card.</summary>
public static class StillPicture
{
    /// <summary>Calculates one row.</summary>
    /// <param name="pixels">Gets red, green, blue and 255 for each pixel of the row, or 0 for all four beside a body.</param>
    /// <param name="row">The number of the row.</param>
    /// <param name="rule">The fractal.</param>
    /// <param name="view">The part of the plane.</param>
    /// <param name="size">The size of the picture.</param>
    /// <param name="colouring">The colours.</param>
    /// <param name="isDust">The answer of <see cref="PictureRule.IsDust"/>, which would take too long for every row.</param>
    /// <param name="steps">After so many steps the search ends. Without it, the rule decides.</param>
    public static void DrawRow(Span<byte> pixels, int row, PictureRule rule, View view, PictureSize size, Colouring colouring, bool isDust, int? steps = null)
    {
        int limit = steps ?? rule.StepLimit(view);
        Photo? photo = (rule as BodyRule)?.PhotoOf(view, size);
        for (int column = 0; column < size.Width; column++)
        {
            (byte Red, byte Green, byte Blue)? colour = photo is null
                ? ColourInPlane(column) ?? (isDust ? colouring.At(limit, limit) : default)
                : photo.At(column + 0.5, row + 0.5) is { } seen ? colouring.At(seen) : null;

            // Beside a body, the board can be seen.
            int i = 4 * column;
            (pixels[i], pixels[i + 1], pixels[i + 2], pixels[i + 3]) = colour is var (red, green, blue) ? (red, green, blue, (byte)255) : default;
        }

        (byte, byte, byte)? ColourInPlane(int column)
        {
            (TwoDoubles x, TwoDoubles y) = view.At(column + 0.5, row + 0.5, size);
            return ((FlatRule)rule).ColourAt(new Complex(x.High, y.High), limit, colouring);
        }
    }
}

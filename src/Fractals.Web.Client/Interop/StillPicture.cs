using System.Numerics;
using Fractals.Core;

namespace Fractals.Web.Client.Interop;

/// <summary>A picture of a fractal that C# calculates pixel by pixel, without the graphics card.</summary>
public static class StillPicture
{
    /// <summary>Calculates one row.</summary>
    /// <param name="pixels">Red, green, blue and 255 of each pixel, row by row from the top.</param>
    /// <param name="row">The number of the row.</param>
    /// <param name="rule">The fractal.</param>
    /// <param name="view">The part of the plane.</param>
    /// <param name="size">The size of the picture.</param>
    /// <param name="colouring">The colours.</param>
    /// <param name="isDust">The answer of <see cref="FractalRule.IsDust"/>, which would take too long for every row.</param>
    public static void DrawRow(byte[] pixels, int row, FractalRule rule, View view, PictureSize size, Colouring colouring, bool isDust)
    {
        int limit = rule.StepLimit(view);
        for (int column = 0; column < size.Width; column++)
        {
            (TwoDoubles x, TwoDoubles y) = view.At(column + 0.5, row + 0.5, size);
            Complex point = new(x.High, y.High);
            (Complex start, Complex c) = rule.JuliaC is { } fixedC ? (point, fixedC) : (0, point);
            (byte Red, byte Green, byte Blue) colour = isDust ? colouring.At(limit, limit) : default;
            if (Escape.Smooth(rule.Family, start, c, limit) is { } smooth)
            {
                int steps = colouring.HasBands ? Escape.Count(rule.Family, start, c, limit) : 0;
                colour = colouring.At(steps, smooth);
            }

            int i = 4 * (row * size.Width + column);
            (pixels[i], pixels[i + 1], pixels[i + 2], pixels[i + 3]) = (colour.Red, colour.Green, colour.Blue, 255);
        }
    }
}

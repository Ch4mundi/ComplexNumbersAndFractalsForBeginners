namespace Fractals.Core;

/// <summary>How a number of steps becomes a colour.</summary>
/// <remarks>
/// The colours follow the square root of the steps. Close to the edge of a fractal the steps grow faster and faster, and colours that
/// followed the steps themselves would flicker there. Two is added before, because far outside there are up to two steps less than
/// none. The graphics card does the same (js/fractal.js).
/// </remarks>
/// <param name="Palette">The colours.</param>
/// <param name="Density">How often they are repeated: with 0.12, about once until step 70, and once more until step 280.</param>
/// <param name="Shift">Turns the circle of colours, from 0 to 1. With 0.91, a fractal is surrounded by the first and darkest colour.</param>
/// <param name="HasBands">One colour for each whole number of steps, instead of smooth transitions.</param>
public sealed record Colouring(Palette Palette, double Density = 0.12, double Shift = 0.91, bool HasBands = false)
{
    /// <summary>With a density above this, or below its negative, neighbouring points would have nothing to do with each other any more.</summary>
    public const double Densest = 3;

    /// <summary>The colour of a point that flees. Points that stay inside are black.</summary>
    /// <param name="steps">The result of <see cref="Escape.Count"/>.</param>
    /// <param name="smooth">The result of <see cref="Escape.Smooth"/>.</param>
    public (byte Red, byte Green, byte Blue) At(int steps, double smooth) =>
        Palette.At(Place(steps, smooth));

    /// <summary>The colour of a place in a picture of copies.</summary>
    /// <param name="tone">0 at the beginning of the way through the picture, and 1 at its end.</param>
    public (byte Red, byte Green, byte Blue) At(double tone) => Palette.At(tone * Density + Shift);

    /// <summary>The colour of a start that finds a solution: one of <see cref="Palette.ForSolutions"/>. All others are black.</summary>
    public (byte Red, byte Green, byte Blue) At(Found found) =>
        Palette.ForSolutions[found.Solution].At(Math.Clamp(Place(found.Steps, found.Smooth), Palette.BrightestOfSolution, Palette.Darkest));

    /// <summary>The colour of a place on a body in space. The brightness depends on its light.</summary>
    /// <param name="seen">What the camera sees there.</param>
    public (byte Red, byte Green, byte Blue) At(Seen seen)
    {
        (byte red, byte green, byte blue) = Palette.At(seen.Nearest * Density + Shift);
        return (Lit(red), Lit(green), Lit(blue));

        // The numbers of a screen are not proportional to its light.
        byte Lit(byte value) =>
            (byte)Math.Round(255 * Math.Pow(Math.Clamp(Math.Pow(value / 255.0, 2.2) * seen.Light + 0.08 * seen.Shine, 0, 1), 1 / 2.2));
    }

    private double Place(int steps, double smooth) => Math.Sqrt(Math.Max(0, (HasBands ? steps : smooth) + 2)) * Density + Shift;
}

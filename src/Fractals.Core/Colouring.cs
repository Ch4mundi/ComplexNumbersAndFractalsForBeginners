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
    /// <summary>The colour of a point that flees. Points that stay inside are black.</summary>
    /// <param name="steps">The result of <see cref="Escape.Count"/>.</param>
    /// <param name="smooth">The result of <see cref="Escape.Smooth"/>.</param>
    public (byte Red, byte Green, byte Blue) At(int steps, double smooth) =>
        Palette.At(Place(steps, smooth));

    /// <summary>The colour of a start that finds a solution. The palette is then that of the solution. All others are black.</summary>
    public (byte Red, byte Green, byte Blue) At(Found found) =>
        Palette.ForSolutions[found.Solution].At(Math.Min(Place(found.Steps, found.Smooth), Palette.Darkest));

    private double Place(int steps, double smooth) => Math.Sqrt(Math.Max(0, (HasBands ? steps : smooth) + 2)) * Density + Shift;
}

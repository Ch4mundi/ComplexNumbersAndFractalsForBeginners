using Fractals.Core;
using Fractals.Core.Recipes;

namespace Fractals.Web.Client.Generator;

/// <summary>What the two sliders for the colours can do. The same two numbers mean something else for each kind of picture.</summary>
/// <param name="Density">The ends of the first slider.</param>
/// <param name="Shift">The ends of the second slider.</param>
/// <param name="IsCircle">True if the colours are a circle, so that the second slider goes once around it.</param>
/// <param name="HasBands">True if the picture has whole numbers of steps, one colour for each of them.</param>
public sealed record ColourScale((double Min, double Max) Density, (double Min, double Max) Shift, bool IsCircle, bool HasBands)
{
    /// <summary>The colours follow the steps, and are repeated again and again.</summary>
    private static readonly ColourScale s_steps = new((0.02, 1.5), (0, 1), IsCircle: true, HasBands: true);

    /// <summary>A solution is bright, and everything only gets darker from there.</summary>
    private static readonly ColourScale s_solutions = new((0, 0.3), (-0.3, 0.5), IsCircle: false, HasBands: true);

    /// <summary>The colour says how close a path comes to 0. With a number below 0, the colours follow each other the other way round.</summary>
    private static readonly ColourScale s_bodies = new((-1.5, 1.5), (0, 1), IsCircle: true, HasBands: false);

    /// <summary>The colours follow the way through the picture once.</summary>
    private static readonly ColourScale s_copies = new((0.05, 2), (0, 1), IsCircle: true, HasBands: false);

    /// <summary>Black is where nothing is, and every hit makes it brighter.</summary>
    private static readonly ColourScale s_clouds = new((0.3, 2), (-0.3, 0.3), IsCircle: false, HasBands: false);

    public static ColourScale For(Kind kind) => kind switch
    {
        Kind.Copies => s_copies,
        Kind.Clouds => s_clouds,
        Kind.Newton => s_solutions,
        Kind.Space => s_bodies,
        _ => s_steps,
    };

    /// <summary>The place of a shift on the slider: on a circle, -0.1 is the same as 0.9.</summary>
    public double PlaceOf(double shift) => IsCircle && (shift < 0 || shift > 1) ? shift - Math.Floor(shift) : shift;
}

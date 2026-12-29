using System.Numerics;

namespace Fractals.Core.Recipes;

/// <summary>A picture that the visitor should rebuild. The page shows it without saying how it was made.</summary>
/// <param name="Key">A short name in English, only for the program.</param>
/// <param name="Recipe">The picture, and so the solution.</param>
public sealed record Riddle(string Key, Recipe Recipe)
{
    /// <summary>From easy to hard: one ring to drag, four rings, and a formula.</summary>
    public static IReadOnlyList<Riddle> All { get; } =
    [
        // The tip lies on the other side of its line.
        Of("inwards", new CopiesMotif(Pattern.Snowflake, [Complex.Conjugate(LineRule.SnowflakeTip)]), new(Palette.Embers, 0.5, 0.3), new(0, 0.145, 1.75)),

        // Three solutions in a triangle, and the fourth in its middle.
        Of("middle", new NewtonMotif([new(0, 1.2), new(-1.04, -0.6), new(1.04, -0.6), 0]), new(Palette.Classic, 0.1, -0.1), null),

        // Mandelbrot's rule, but z is mirrored before it is squared.
        Of("mirrored", new OwnMotif("conj(z)^2 + c"), new(Palette.Lagoon, 0.3, 0.6), new(-0.35, 0, 5.2)),
    ];

    /// <summary>The picture as it comes out of its link.</summary>
    public Recipe Recipe { get; } = RecipeLink.Read(RecipeLink.Write(Recipe))!.Recipe;

    private static Riddle Of(string key, Motif motif, Colouring colours, View? view) => new(key, new Recipe(motif, colours, Shape.Usual, view));
}

namespace Fractals.Core.Recipes;

/// <summary>Formulas that the text below the generator suggests, each with a picture that keeps what the text says.</summary>
public static class Suggestion
{
    /// <summary>Black on the left, with black fingers on the right.</summary>
    public static Recipe Fingers { get; } = Of(new OwnMotif("exp(z) + c"));

    /// <summary>Looks like lightning.</summary>
    public static Recipe Lightning { get; } = Of(new OwnMotif("sin(z)*z + c"));

    /// <summary>A place in <see cref="Lightning"/> with a whole Mandelbrot set.</summary>
    public static Recipe Hidden { get; } = Of(new OwnMotif("sin(z)*z + c"), new View(2.62, 0, 0.12));

    /// <summary>Between the powers 2 and 3. The number a can be dragged.</summary>
    public static Recipe BetweenPowers { get; } = Of(new OwnMotif("z^a + c", A: 2.5));

    /// <summary>Two rings to drag. At the beginning, everything is black, because b is only 0.5.</summary>
    public static Recipe TwoRings { get; } = Of(new OwnMotif("a*z^b + c"));

    /// <summary>All of them.</summary>
    public static IReadOnlyList<Recipe> All { get; } = [Fingers, Lightning, Hidden, BetweenPowers, TwoRings];

    private static Recipe Of(OwnMotif motif, View? view = null) =>
        RecipeLink.Read(RecipeLink.Write(new Recipe(motif, motif.UsualColours, Shape.Usual, view)))!.Recipe;
}

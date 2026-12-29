using System.Numerics;

namespace Fractals.Core.Recipes;

/// <summary>A picture that the visitor can begin with.</summary>
/// <param name="Key">A short name in English, only for the program.</param>
/// <param name="Recipe">The picture.</param>
public sealed record ReadyMade(string Key, Recipe Recipe)
{
    /// <summary>Five for each kind, the most typical one first. The generator begins with the very first.</summary>
    public static IReadOnlyList<ReadyMade> All { get; } =
    [
        Of("seahorses", new FamilyMotif(Family.Mandelbrot), Colours(Palette.Classic, 0.24, 0.35), new(-0.743643887, 0.131825904, 0.0053)),
        new("mandelbrot", new Recipe(new FamilyMotif(Family.Mandelbrot))),
        Of("ship", new FamilyMotif(Family.BurningShip), Colours(Palette.Embers, 0.3, 0.75), new(-1.7625, -0.03, 0.17)),
        Of("dust", new FamilyMotif(Family.Mandelbrot, IsJulia: true, new Complex(-0.8, 0.156)), Colours(Palette.Blossom, 0.2, 0.7), new(0, 0, 3.5)),
        Of("four", new FamilyMotif(Family.WithPower(4)), Colours(Palette.Lagoon, 0.3, 0.6)),

        new("newton-three", new Recipe(new NewtonMotif(NewtonMotif.Evenly(3)))),
        new("newton-five", new Recipe(new NewtonMotif([.. Enumerable.Range(0, 5).Select(i => Rounded(Polar.At(90 + 72 * i)))]))),
        new("newton-four", new Recipe(new NewtonMotif(NewtonMotif.Evenly(4)))),
        new("newton-long-steps", new Recipe(new NewtonMotif(NewtonMotif.Evenly(3), StepLength: 1.7))),
        Of("newton-moved", new NewtonMotif([new(-1.2, 0.9), new(0.7, 0.4), new(-0.3, -0.6)]), null, new(-0.1, 0.2, 4.4)),

        new("dragon", new Recipe(new CopiesMotif(Pattern.Dragon))),
        Of("snowflake", new CopiesMotif(Pattern.Snowflake), Colours(Palette.Lagoon, 0.5, 0.3)),
        Of("fern", new CopiesMotif(Pattern.Fern), Colours(Palette.Lagoon, 0.5, 0.28)),
        Of("triangle", new CopiesMotif(Pattern.Triangle), Colours(Palette.Embers, 0.35, 0.42)),
        Of("tree", new CopiesMotif(Pattern.Tree), Colours(Palette.Blossom, 0.4, 0.45)),

        new("cloud-rose", new Recipe(new CloudMotif(new(AttractorRule.Clifford, -1.4, 1.6, 1, 0.7)))),
        Of("cloud-veil", new CloudMotif(new(AttractorRule.DeJong, -2, -2, -1.2, 2)), Colours(Palette.Lagoon, 1, 0)),
        Of("cloud-ribbon", new CloudMotif(new(AttractorRule.DeJong, 1.4, -2.3, 2.4, -2.1)), Colours(Palette.Blossom, 1, 0)),
        Of("cloud-shell", new CloudMotif(new(AttractorRule.Clifford, 1.7, 1.7, 0.6, 1.2)), Colours(Palette.Embers, 1, 0)),
        new("buddhabrot", new Recipe(new CloudMotif(null))),

        new("bulb", new Recipe(new BodyMotif(new Mandelbulb(8)))),
        Of("bulb-three", new BodyMotif(new Mandelbulb(3), Steps: 10), Colours(Palette.Embers, 0.7, 0.1), new(-0.7, 0.4, 4.2)),
        Of("bulb-open", new BodyMotif(new Mandelbulb(8), knife: 0), Colours(Palette.Blossom, 0.75, 0), new(-1.1, 0.85, 4.2)),
        Of("julia-body", new BodyMotif(new JuliaBody(new(-0.12, 0.75)), Steps: 60), Colours(Palette.Lagoon, 0.75, 0.1), new(-1.1, 0.45, 4.4)),
        Of("julia-body-open", new BodyMotif(new JuliaBody(-1), Steps: 60, Knife: 0), Colours(Palette.Classic, 0.5, 0.15), new(-1.1, 0.75, 3.3)),

        new("own-sine", new Recipe(new OwnMotif("c*sin(z)", IsJulia: true, new Complex(1, 0.4)))),
        Of("own-cosine", new OwnMotif("c*cos(z)", C: new Complex(1.3, 0.5)), Colours(Palette.Embers, 0.3, 0.55), new(0, 0, 13)),
        Of("own-cube", new OwnMotif("z^3 + c*sin(z)", C: new Complex(-1.1, 0.6)), Colours(Palette.Lagoon, 0.6, 0.35), new(-0.35, 0, 3.4)),
        Of("own-sine-of-square", new OwnMotif("sin(z^2) + c", IsJulia: true, new Complex(0.3, 0.5)), Colours(Palette.Blossom, 0.3, 0.6), new(0, 0, 5.6)),
        Of("own-holes", new OwnMotif("z^2 + c/z^2", IsJulia: true, new Complex(0.05, 0.02)), null, new(0, 0, 3.8)),
    ];

    /// <summary>The picture as it comes out of its link. The two are equal then, and the page can say that this picture is chosen.</summary>
    public Recipe Recipe { get; } = RecipeLink.Read(RecipeLink.Write(Recipe))!.Recipe;

    /// <summary>The five pictures of one kind.</summary>
    public static IEnumerable<ReadyMade> Of(Kind kind) => All.Where(picture => picture.Recipe.Motif.Kind == kind);

    private static ReadyMade Of(string key, Motif motif, Colouring? colours, View? view = null) =>
        new(key, new Recipe(motif, colours ?? motif.UsualColours, Shape.Usual, view));

    private static Colouring Colours(Palette palette, double density, double shift) => new(palette, density, shift);

    // With all its digits, the link would be long, and nobody sees the difference.
    private static Complex Rounded(Complex number) => new(Math.Round(number.Real, 4) + 0.0, Math.Round(number.Imaginary, 4) + 0.0);
}

using System.Numerics;
using Fractals.Core.Recipes;

namespace Fractals.Core.Tests;

/// <summary>Any recipe that the workbench can make, by lot.</summary>
internal sealed class SomeRecipes(Random random)
{
    private const string Signs = "zcabipe0123456789 .,+-*/^()";

    public Recipe Next()
    {
        Motif motif = SomeMotif();
        Recipe recipe = new(motif, random.Next(3) == 0 ? motif.UsualColours : SomeColours(), Shape.All[random.Next(Shape.All.Count)]);
        return IsLeftOut ? recipe : recipe with { View = SomeView(recipe) };
    }

    private bool IsLeftOut => random.Next(3) == 0;

    private Motif SomeMotif()
    {
        Motif motif = random.Next(6) switch
        {
            0 => new FamilyMotif(SomeFamily(), random.Next(2) == 0, SomePlace(), SomeSteps()),
            1 => new NewtonMotif([.. Enumerable.Range(0, random.Next(2, 6)).Select(_ => Place())], Between(0.5, 1.9)),
            2 => SomeCopies(),
            3 => new CloudMotif(
                IsLeftOut ? null : new Attractor((AttractorRule)random.Next(2), Between(-3, 3), Between(-3, 3), Between(-3, 3), Between(-3, 3)),
                random.Next(2) == 0 ? Tone.Veils : Tone.Glow),
            4 => random.Next(2) == 0
                ? new BodyMotif(new Mandelbulb(random.Next(2, 11)), random.Next(2, 21), IsLeftOut ? null : Between(-1.3, 1.3))
                : new BodyMotif(new JuliaBody(Place()), random.Next(2, 101), IsLeftOut ? null : Between(-1.3, 1.3)),
            _ => new OwnMotif(
                string.Concat(Enumerable.Range(0, random.Next(1, 101)).Select(_ => Signs[random.Next(Signs.Length)])),
                random.Next(2) == 0, SomePlace(), SomePlace(), SomePlace(), SomePlace(), SomeSteps()),
        };
        return motif.IsPossible ? motif : SomeMotif();
    }

    private CopiesMotif SomeCopies()
    {
        Pattern pattern = (Pattern)random.Next(5);
        Complex[] numbers =
            [.. CopiesMotif.UsualNumbers(pattern).Select(number => IsLeftOut ? number : number + new Complex(Between(-0.2, 0.2), Between(-0.2, 0.2)))];
        return new CopiesMotif(pattern, numbers, IsLeftOut ? null : random.Next(0, 21));
    }

    // From wide to the end of the zoom, and everywhere in the part that can be seen at the beginning, with more digits than one double has.
    private View SomeView(Recipe recipe)
    {
        View home = recipe.Home;
        double width = 4 * home.Width / Math.Pow(4 * recipe.Motif.DeepestZoom, random.NextDouble());
        double up = recipe.Motif is BodyMotif ? 1 : home.Width;
        return new View(
            home.X + Between(-0.49, 0.49) * home.Width + Between(-1, 1) * 1e-17, home.Y + Between(-0.49, 0.49) * up + Between(-1, 1) * 1e-17, width);
    }

    private Colouring SomeColours() => new(
        random.Next(2) == 0
            ? Palette.All[random.Next(Palette.All.Count)]
            : Palette.Of([.. Enumerable.Range(0, random.Next(2, 7)).Select(_ => ((byte)random.Next(256), (byte)random.Next(256), (byte)random.Next(256)))]),
        Between(-3, 3), Between(-1, 1), random.Next(2) == 0);

    private Family SomeFamily() => random.Next(9) switch { 0 => Family.BurningShip, 1 => Family.Tricorn, var power => Family.WithPower(power) };

    private int? SomeSteps() => IsLeftOut ? null : random.Next(10, 20_001);

    private Complex? SomePlace() => IsLeftOut ? null : Place();

    private Complex Place() => new(Between(-2, 2), Between(-2, 2));

    private double Between(double least, double most) => least + random.NextDouble() * (most - least);
}

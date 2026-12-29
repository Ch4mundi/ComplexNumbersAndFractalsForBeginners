using Fractals.Core.Recipes;

namespace Fractals.Core.Tests;

public class SurpriseTests
{
    private const int Draws = 200;

    [TestCase(Kind.Mandelbrot)]
    [TestCase(Kind.Newton)]
    [TestCase(Kind.Copies)]
    [TestCase(Kind.Clouds)]
    [TestCase(Kind.Space)]
    [TestCase(Kind.Own)]
    public void Every_draw_is_possible_and_another_one(Kind kind)
    {
        Surprise surprise = new(new Random(1));
        List<string> links = [];
        for (int i = 0; i < Draws; i++)
        {
            Recipe recipe = surprise.Draw(kind, Shape.All[i % Shape.All.Count]);
            string link = RecipeLink.Write(recipe);
            links.Add(link);

            Assert.That(recipe.Motif.Kind, Is.EqualTo(kind));
            Assert.That(recipe.Shape, Is.EqualTo(Shape.All[i % Shape.All.Count]));
            Assert.That(recipe.Motif.IsPossible, link);
            Assert.That(recipe.Motif.Allows(recipe.Seen, recipe.Home), link);
            Assert.That(RecipeLink.Read(link)!.IsExact, link);
        }

        Assert.That(links.Distinct().Count(), Is.GreaterThan(Draws - 5));
        HashSet<string> known = [.. ReadyMade.All.Select(picture => RecipeLink.Write(picture.Recipe))];
        Assert.That(links.Count(known.Contains), Is.Zero, "a ready-made picture is only the last resort");
    }

    // With other points than those that the draw itself has looked at.
    [Test]
    public void Mandelbrot_pictures_are_not_nearly_black_and_no_sand()
    {
        Surprise surprise = new(new Random(2));
        PictureSize size = new(41, 25);
        for (int i = 0; i < Draws; i++)
        {
            Recipe recipe = surprise.Draw(Kind.Mandelbrot, Shape.Usual);
            var motif = (FamilyMotif)recipe.Motif;
            View view = recipe.SeenIn(size);
            int limit = view.StepLimit + (motif.IsJulia ? 700 : 0), black = 0, rough = 0;
            for (int row = 0; row < size.Height; row++)
            {
                for (int column = 0; column < size.Width; column++)
                {
                    double? here = StepsAt(column + 0.5, row + 0.5), beside = StepsAt(column + 0.541, row + 0.5);
                    black += here is null ? 1 : 0;
                    rough += here is { } a && !(beside is { } b && recipe.Colours.Density * Math.Abs(Math.Sqrt(a + 2) - Math.Sqrt(b + 2)) < 0.15) ? 1 : 0;
                }
            }

            Assert.That(black, Is.LessThan(0.72 * size.Width * size.Height), RecipeLink.Write(recipe));
            Assert.That(rough, Is.LessThan(0.72 * (size.Width * size.Height - black)), RecipeLink.Write(recipe));

            double? StepsAt(double right, double down)
            {
                (TwoDoubles x, TwoDoubles y) = view.At(right, down, size);
                System.Numerics.Complex point = new(x.High, y.High);
                return motif.IsJulia ? Escape.Smooth(motif.Family, point, motif.C!.Value, limit) : Escape.Smooth(motif.Family, 0, point, limit);
            }
        }
    }

    // The same for formulas, here with all steps. A little more is allowed, because the draw has counted fewer of them.
    [Test]
    public void Own_formulas_are_not_nearly_black_and_no_sand()
    {
        Surprise surprise = new(new Random(6));
        PictureSize size = new(41, 25);
        HashSet<string> formulas = [];
        for (int i = 0; i < Draws; i++)
        {
            Recipe recipe = surprise.Draw(Kind.Own, Shape.Usual);
            var motif = (OwnMotif)recipe.Motif;
            View view = recipe.SeenIn(size);
            int black = 0, rough = 0;
            for (int pixel = 0; pixel < size.Width * size.Height; pixel++)
            {
                double? here = StepsAt(0.5), beside = StepsAt(0.541);
                black += here is null ? 1 : 0;
                rough += here is { } a && !(beside is { } b && recipe.Colours.Density * Math.Abs(Math.Sqrt(a + 2) - Math.Sqrt(b + 2)) < 0.15) ? 1 : 0;

                double? StepsAt(double right)
                {
                    (TwoDoubles x, TwoDoubles y) = view.At(pixel % size.Width + right, pixel / size.Width + 0.5, size);
                    return motif.Flee(new(x.High, y.High), view.StepLimit)?.Smooth;
                }
            }

            Assert.That(black, Is.LessThan(0.75 * size.Width * size.Height), RecipeLink.Write(recipe));
            Assert.That(rough, Is.LessThan(0.75 * (size.Width * size.Height - black)), RecipeLink.Write(recipe));
            Assert.That(motif.A is not null, Is.EqualTo(motif.ReadFormula().Has(Formulas.Letter.A)), motif.Formula);
            formulas.Add(motif.Formula);
        }

        Assert.That(formulas, Has.Count.GreaterThan(30));
    }

    [Test]
    public void Newton_pictures_have_several_colours()
    {
        Surprise surprise = new(new Random(3));
        PictureSize size = new(41, 25);
        HashSet<Palette> palettes = [];
        for (int i = 0; i < 10 * Draws; i++)
        {
            Recipe recipe = surprise.Draw(Kind.Newton, Shape.Usual);
            var motif = (NewtonMotif)recipe.Motif;
            View view = recipe.SeenIn(size);
            int[] found =
            [
                .. from row in Enumerable.Range(0, size.Height)
                   from column in Enumerable.Range(0, size.Width)
                   let place = view.At(column + 0.5, row + 0.5, size)
                   select Newton.FindWith(motif.StepLength, new(place.X.High, place.Y.High), 300, [.. motif.Solutions])?.Solution ?? -1,
            ];
            Assert.That(found.CountBy(solution => solution).Max(pair => pair.Value), Is.LessThan(0.72 * found.Length), RecipeLink.Write(recipe));
            Assert.That(found.Zip(found.Skip(1), (left, right) => left != right).Count(isBorder => isBorder), Is.GreaterThan(0.05 * found.Length), RecipeLink.Write(recipe));
            palettes.Add(recipe.Colours.Palette);
        }

        Assert.That(palettes, Is.EquivalentTo(Palette.All));
    }

    [Test]
    public void Clouds_never_end_in_a_loop()
    {
        Surprise surprise = new(new Random(4));
        for (int i = 0; i < 40; i++)
        {
            // Not even after a much longer time than the draw has waited.
            var motif = (CloudMotif)surprise.Draw(Kind.Clouds, Shape.Usual).Motif;
            Assert.That(motif.Attractor?.Loop(motif.Attractor.Places(Attractor.Start, 300_000)[^1]), Is.Null, $"{motif}");
        }
    }

    [Test]
    public void The_same_lots_draw_the_same_picture()
    {
        foreach (Kind kind in Enum.GetValues<Kind>())
        {
            Assert.That(new Surprise(new Random(5)).Draw(kind, Shape.Usual), Is.EqualTo(new Surprise(new Random(5)).Draw(kind, Shape.Usual)));
        }
    }
}

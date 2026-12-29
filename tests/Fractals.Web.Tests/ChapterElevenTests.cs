using System.Numerics;
using Fractals.Core;
using Fractals.Core.Recipes;
using Fractals.Web.Client.Demos;
using Fractals.Web.Client.Generator;
using Fractals.Web.Client.Interop;

namespace Fractals.Web.Tests;

/// <summary>What the text of chapter 11 says, and the ways that lead into the generator.</summary>
public class ChapterElevenTests
{
    // An experiment on a computer, on a phone, and one that is very wide.
    private static readonly PictureSize[] Sizes = [new(1000, 600), new(358, 358), new(1000, 1000), new(1200, 400)];

    // ---------------------------------------------------------------- from the chapters

    [Test]
    public void EveryPictureOfAChapterArrivesAsItIs()
    {
        List<Recipe> recipes =
        [
            FromTheChapters.Lines(isDragon: true, new(0.5, 0.5), 0),
            FromTheChapters.Lines(isDragon: true, new(0.31, 0.42), 9),
            FromTheChapters.Lines(isDragon: true, new(0.31, 0.42), Growth.MostForDragon),
            FromTheChapters.Lines(isDragon: false, LineRule.SnowflakeTip, 3),
            FromTheChapters.Map(new(-0.8, 0.156)),
            FromTheChapters.Map(new(2, -2)),
            FromTheChapters.Body(new BodyRule(new Mandelbulb(8), 6), Bodies.BulbColours, null),
            .. Clouds.Examples.Select(example => FromTheChapters.Cloud(example.Attractor, example.Palette, Tone.Glow)),
            .. Clouds.Examples.Select(example => FromTheChapters.Cloud(example.Attractor, example.Palette, Tone.HitOrNot)),
            FromTheChapters.Cloud(new(AttractorRule.DeJong, -3, 3, -3, 3), Palette.Classic, Tone.Veils),
        ];
        foreach (PictureSize size in Sizes)
        {
            View flat = new(-0.743643887, 0.131825904, 0.0053);
            recipes.Add(FromTheChapters.Julia(new(-0.8, 0.156), Starts.Colouring, (new(0.4, -0.2, 0.5), size)));
            recipes.Add(FromTheChapters.Mandelbrot(Starts.Colouring, (flat, size)));
            recipes.Add(FromTheChapters.Newton([1, new(-0.5, 0.866), new(-0.5, -0.866)], Search.Colouring, (new(0.1, 0.2, 1.3), size)));
            recipes.Add(FromTheChapters.Body(new BodyRule(new Mandelbulb(2), 20, -1.3), Bodies.BulbColours, (new(-7.5, 1.2, 2), size)));
        }

        foreach (Recipe recipe in recipes)
        {
            ReadRecipe read = RecipeLink.Read(RecipeLink.Write(recipe))!;
            Assert.That(read.IsExact, RecipeLink.Write(recipe));
            Assert.That(read.Recipe.IsLike(recipe), RecipeLink.Write(recipe));
        }
    }

    // The chapters show their pictures in other shapes than the generator, and there, one can sometimes go a little further. The generator then opens
    // the closest view that it has, and says nothing about a wrong link.
    [Test]
    public void AlsoFromTheEndsOfTheZoomTheLinkIsRight()
    {
        foreach (PictureSize size in Sizes)
        {
            foreach (double part in new[] { 0.5, 1, 4, 5 })
            {
                foreach (double deepest in new[] { View.DeepestZoom, 200_000, BodyRule.DeepestZoom })
                {
                    foreach (double width in new[] { part * 5, 5 / deepest / part })
                    {
                        View view = new(2.5, -1.4, width);
                        Recipe[] recipes =
                        [
                            FromTheChapters.Mandelbrot(Starts.Colouring, (view, size)),
                            FromTheChapters.Julia(new(0.3, 0.5), Starts.Colouring, (view, size)),
                            FromTheChapters.Newton([1, -1], Search.Colouring, (view, size)),
                            FromTheChapters.Body(new BodyRule(new Mandelbulb(8), 6), Bodies.BulbColours, (view, size)),
                        ];
                        foreach (Recipe recipe in recipes)
                        {
                            Assert.That(RecipeLink.Read(RecipeLink.Write(recipe))!.IsExact, RecipeLink.Write(recipe));
                        }
                    }
                }
            }
        }
    }

    // Whatever is shown between the left and the right edge, or between the upper and the lower one, can also be seen in the generator.
    [Test]
    public void TheGeneratorShowsTheSamePartOfThePlane()
    {
        foreach (PictureSize size in Sizes)
        {
            View seen = new(-0.5, 0.3, 0.02);
            Recipe recipe = FromTheChapters.Mandelbrot(Starts.Colouring, (seen, size));
            Assert.That(recipe.SeenIn(size).IsLike(seen, size), $"{size}");
            Assert.That((recipe.Colours, recipe.Motif), Is.EqualTo((Starts.Colouring, (Motif)new FamilyMotif(Family.Mandelbrot))));
        }

        Assert.That(FromTheChapters.Mandelbrot(Starts.Colouring, null).View, Is.Null, "the beginning stays the beginning, in every window");
    }

    [Test]
    public void TheRulesOfTheChaptersAreThoseOfTheGenerator()
    {
        Complex c = new(-0.12, 0.75);
        Assert.That(Drawing.RuleFor(FromTheChapters.Julia(c, Starts.Colouring, null).Motif), Is.EqualTo(new FractalRule(Family.Mandelbrot, c)));
        Assert.That(FromTheChapters.Map(c).C, Is.EqualTo(c));
        Assert.That(((NewtonRule)Drawing.RuleFor(FromTheChapters.Newton([1, c], Search.Colouring, null).Motif)).Solutions, Is.EqualTo(new[] { 1, c }));

        BodyRule whole = new(new Mandelbulb(5), 7), cut = whole with { Knife = 0.25 };
        Assert.That(Drawing.RuleFor(FromTheChapters.Body(whole, Bodies.BulbColours, null).Motif), Is.EqualTo(whole));
        Assert.That(Drawing.RuleFor(FromTheChapters.Body(cut, Bodies.BulbColours, null).Motif), Is.EqualTo(cut));

        var lines = (CopiesMotif)FromTheChapters.Lines(isDragon: false, new(0.4, 0.2), 4).Motif;
        Assert.That((lines.Pattern, lines.Numbers.Single(), lines.Steps), Is.EqualTo((Pattern.Snowflake, new Complex(0.4, 0.2), (int?)4)));
        Assert.That(((CopiesMotif)FromTheChapters.Lines(isDragon: true, 0.5, 0).Motif).Steps, Is.Null, "a single line would be no picture");
    }

    [Test]
    public void ACloudKeepsItsColours()
    {
        foreach (Clouds.Example example in Clouds.Examples)
        {
            Recipe read = RecipeLink.Read(RecipeLink.Write(FromTheChapters.Cloud(example.Attractor, example.Palette, Tone.Veils)))!.Recipe;
            foreach (double place in new[] { 0, 0.2, 0.5, 0.8, Palette.Brightest })
            {
                Assert.That(read.Colours.Palette.ForACloud.At(place), Is.EqualTo(example.Palette.ForACloud.At(place)), example.NameEn);
            }

            Assert.That((read.Colours.Density, read.Colours.Shift), Is.EqualTo((1.0, 0.0)), "as bright as in the chapter");
        }
    }

    // ---------------------------------------------------------------- what the text says

    // "With z^3 + c*sin(z), a path from 0 would never get away." "a*z^b + c is all black at first. Drag b to 2. Do you recognise the picture?"
    [Test]
    public void SomeFormulasNeedTheRightStart()
    {
        var stuck = new OwnMotif("z^3 + c*sin(z)", Start: 0);
        var free = new OwnMotif("z^3 + c*sin(z)");
        var black = (OwnMotif)Suggestion.TwoRings.Motif;
        OwnMotif known = black with { B = 2 };
        Complex[] places = [.. from x in Enumerable.Range(-15, 31) from y in Enumerable.Range(-10, 21) select new Complex(x / 5.0 + 0.01, y / 5.0 + 0.01)];

        Assert.That(places.Where(c => stuck.Flee(c, 500) is not null), Is.Empty);
        Assert.That(places.Count(c => free.Flee(c, 500) is not null), Is.GreaterThan(places.Length / 4));
        Assert.That(places.Where(c => black.Flee(c, 500) is not null), Is.Empty);
        Assert.That(places.Where(c => known.Flee(c, 500) is null), Is.EqualTo(places.Where(c => Escape.Smooth(Family.Mandelbrot, 0, c, 500) is null)).And.Not.Empty);
    }

    // "It is always one more than the power." The shape comes so many times around the middle.
    [TestCase(2, 3)]
    [TestCase(3, 4)]
    [TestCase(4, 5)]
    public void AMirroredPowerHasOneTipMore(int power, int tips)
    {
        var motif = new OwnMotif($"conj(z)^{power} + c");
        const int Directions = 1200;
        bool[] stays = [.. Enumerable.Range(0, Directions).Select(i => motif.Flee(Polar.At(360.0 * i / Directions, 0.95), 300) is null)];
        int beginnings = Enumerable.Range(0, Directions).Count(i => stays[i] && !stays[(i + 1) % Directions]);
        Assert.That(beginnings, Is.GreaterThanOrEqualTo(tips).And.EqualTo(beginnings / tips * tips));
        for (int i = 0; i < Directions; i++)
        {
            Assert.That(stays[i], Is.EqualTo(stays[(i + Directions / tips) % Directions]), $"{i}");
        }
    }

    // "A whole Mandelbrot set hides there": laid over the real one, so that both ends of the heart meet, nearly every point agrees. Like all
    // small ones, it is a little out of shape.
    [Test]
    public void AMandelbrotSetHidesInTheLightning()
    {
        var motif = (OwnMotif)Suggestion.Hidden.Motif;
        const double Notch = 2.6286, End = 2.6692;
        View view = Suggestion.Hidden.Seen;
        Assert.That(new[] { Notch, End }, Has.All.InRange(view.X.High - view.Width / 2, view.X.High + view.Width / 2), "the link leads to it");

        (int right, int inside, int all) = (0, 0, 0);
        for (double x = -1.5; x < 0.5; x += 0.02)
        {
            for (double y = 0.005; y < 1; y += 0.02)
            {
                bool isInSet = Escape.Smooth(Family.Mandelbrot, 0, new(x, y), 2000) is null;
                bool isInSmallOne = motif.Flee(new Complex(End + (x - 0.25) * (End - Notch), y * (End - Notch)), 2000) is null;
                (right, inside, all) = (right + (isInSet == isInSmallOne ? 1 : 0), inside + (isInSet ? 1 : 0), all + 1);
            }
        }

        Assert.That((double)inside / all, Is.InRange(0.2, 0.6));
        Assert.That((double)right / all, Is.GreaterThan(0.9));
    }

    [Test]
    public void TheMandelbrotSetLiesBetweenItsPowers()
    {
        var motif = (OwnMotif)Suggestion.BetweenPowers.Motif;
        Assert.That(motif.A, Is.EqualTo((Complex?)2.5));

        // Just above and just below the number line on the left, two neighbours end up differently. With whole powers, they do not.
        Assert.That(Jump(2.5), Is.GreaterThan(0.5));
        Assert.That(Jump(2), Is.LessThan(1e-3));
        Assert.That(Jump(3), Is.LessThan(1e-3));

        double Jump(double power)
        {
            OwnMotif one = motif with { A = power };
            Complex above = one.ReadFormula().Next(new(-1.2, 1e-6), new(-1.2, 1e-6), one.Settings), below = one.ReadFormula().Next(new(-1.2, -1e-6), new(-1.2, -1e-6), one.Settings);
            return (above - below).Magnitude;
        }
    }
}

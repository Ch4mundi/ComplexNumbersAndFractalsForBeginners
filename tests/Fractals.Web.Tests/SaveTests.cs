using System.Numerics;
using Fractals.Core;
using Fractals.Core.Recipes;
using Fractals.Web.Client.Generator;
using Fractals.Web.Client.Interop;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Tests;

/// <summary>What can be saved, and what it is called. Whether the file shows the same as the page is tested in the browser.</summary>
public class SaveTests
{
    private static readonly Recipe Map = new(new FamilyMotif(Family.Mandelbrot));

    // ---------------------------------------------------------------- sizes

    [Test]
    public void EveryReadyMadePictureCanBeSavedInAllSizes()
    {
        foreach (ReadyMade picture in ReadyMade.All)
        {
            foreach (Shape shape in Shape.All)
            {
                IReadOnlyList<PictureSize> sizes = LargePicture.SizesFor(picture.Recipe.WithShape(shape), hasCard: true);
                Assert.That(sizes.Select(size => Math.Max(size.Width, size.Height)), Is.EqualTo(LargePicture.Sides), $"{picture.Key} {shape.Key}");
                Assert.That(sizes, Has.All.Matches<PictureSize>(size => Math.Abs((double)size.Width / size.Height - shape.Ratio) < 0.001), $"{picture.Key} {shape.Key}");
            }
        }
    }

    // Safari on a phone has room for no more than that.
    [Test]
    public void TheLargestPictureHasNoMoreThan16MillionPixels() =>
        Assert.That(Shape.All.Select(shape => shape.WithLongSide(LargePicture.Sides[^1])).Max(size => size.Width * size.Height), Is.LessThanOrEqualTo(16_777_216));

    // Deep inside, neighbouring pixels of a large picture would get the same number from the card.
    [Test]
    public void DeepInsideThereAreFewerSizes()
    {
        foreach (Shape shape in Shape.All)
        {
            List<int> counts = [];
            for (double width = 1; width > 3e-5; width /= 1.3)
            {
                Recipe recipe = new Recipe(new FamilyMotif(Family.BurningShip)) with { Shape = shape, View = new View(-1.76, -0.03, width) };
                PictureRule rule = Drawing.RuleFor(recipe.Motif);
                IReadOnlyList<PictureSize> sizes = LargePicture.SizesFor(recipe, hasCard: true);
                counts.Add(sizes.Count);

                Assert.That(sizes, Is.Not.Empty.And.All.Matches<PictureSize>(size => rule.Deepest(size) <= width * (1 + 1e-9)), $"{shape.Key}, {width}");
                Assert.That(Math.Max(sizes[0].Width, sizes[0].Height), Is.GreaterThan(200), $"{shape.Key}, {width}");
                if (sizes.Count < LargePicture.Sides.Count)
                {
                    PictureSize next = shape.WithLongSide(LargePicture.Sides[sizes.Count]);
                    Assert.That(rule.Deepest(next), Is.GreaterThan(width * (1 - 1e-9)), $"{shape.Key}, {width}: the next size would be possible, too");
                }
            }

            Assert.That((counts[0], counts[^1]), Is.EqualTo((3, 1)), shape.Key);
            Assert.That(counts, Is.Ordered.Descending);
        }
    }

    [Test]
    public void TheMandelbrotSetHasAllSizesDownToTheEndOfTheZoom()
    {
        Recipe deepest = Map with { View = new View(-0.743643887, 0.131825904, Map.Home.Width / View.DeepestZoom) };

        Assert.That(LargePicture.SizesFor(deepest, hasCard: true), Has.Count.EqualTo(3));
        Assert.That(LargePicture.SizesFor(Map, hasCard: false), Has.Count.EqualTo(3));

        // C# has 16 digits, and here it needs all of them.
        PictureSize only = LargePicture.SizesFor(deepest, hasCard: false).Single();
        Assert.That(deepest.Seen.Width / only.Width, Is.GreaterThan(4e-16));
        Assert.That(only.Width, Is.InRange(300, 1000));
    }

    [Test]
    public void OnlyWhatLeavesSomethingFreeCanBeTransparent()
    {
        Assert.That(Enum.GetValues<Kind>().Where(kind => LargePicture.CanBeTransparent(ReadyMade.Of(kind).First().Recipe.Motif)), Is.EquivalentTo(new[] { Kind.Copies, Kind.Space }));
    }

    // ---------------------------------------------------------------- names

    [TestCase(Lang.En)]
    [TestCase(Lang.De)]
    public void EveryFileHasANameThatEverySystemCanStore(Lang lang)
    {
        PictureSize size = new(1920, 1152);
        foreach (ReadyMade picture in ReadyMade.All)
        {
            Assert.That(Names.File(picture.Recipe, size, lang), Does.Match("^fra[ck]tal(-[a-z]+)+-1920x1152\\.png$"), picture.Key);
        }

        Assert.That(ReadyMade.All.Select(picture => Names.File(picture.Recipe, size, lang)).Distinct().Count(), Is.GreaterThan(12));
    }

    [Test]
    public void AFileIsCalledAfterItsPicture()
    {
        PictureSize size = new(1080, 1920);
        Assert.That(Names.File(Map, size, Lang.En), Is.EqualTo("fractal-mandelbrot-1080x1920.png"));
        Assert.That(Names.File(Map.Swapped!, size, Lang.De), Is.EqualTo("fraktal-julia-1080x1920.png"));
        Assert.That(Names.File(new Recipe(new BodyMotif(new JuliaBody(0))), size, Lang.De), Is.EqualTo("fraktal-julia-koerper-1080x1920.png"));
        Assert.That(Names.File(new Recipe(new CloudMotif(new Attractor(AttractorRule.DeJong, 1, 1, 1, 1))), size, Lang.En), Is.EqualTo("fractal-de-jong-1080x1920.png"));
        Assert.That(Names.File(new Recipe(new FamilyMotif(Family.BurningShip)), size, Lang.De), Is.EqualTo("fraktal-brennendes-schiff-1080x1920.png"));
    }

    [TestCase("https://example.org/Fractals/en/generator")]
    [TestCase("https://example.org/Fractals/en/generator#1&kind=copies&pattern=tree")]
    [TestCase("https://example.org/Fractals/en/generator#")]
    public void TheLinkLeadsToThisPicture(string address)
    {
        Recipe recipe = new Recipe(new FamilyMotif(Family.Tricorn, C: new Complex(0.25, -0.5))).WithShape(new Shape(9, 16));
        string link = Names.Link(address, recipe);

        Assert.That(link, Does.StartWith("https://example.org/Fractals/en/generator#1&"));
        Assert.That(link.Count(sign => sign == '#'), Is.EqualTo(1));
        Assert.That(RecipeLink.Read(link.Split('#')[1])!.Recipe, Is.EqualTo(recipe));
    }
}

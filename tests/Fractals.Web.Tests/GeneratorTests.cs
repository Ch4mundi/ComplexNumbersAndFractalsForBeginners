using System.Numerics;
using Fractals.Core;
using Fractals.Core.Drawn;
using Fractals.Core.Recipes;
using Fractals.Web.Client.Generator;
using Fractals.Web.Client.Interop;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Tests;

/// <summary>What the workbench makes of a recipe. How it feels, and whether the picture follows, is tested in the browser.</summary>
public class GeneratorTests
{
    private static readonly PictureSize Desktop = new(1000, 600);
    private static readonly Complex Ring = new(-0.8, 0.156);

    private static IEnumerable<ReadyMade> Drawable => ReadyMade.All.Where(picture => Drawing.CanDraw(picture.Recipe.Motif.Kind));

    // ---------------------------------------------------------------- from the recipe to the picture

    [Test]
    public void EveryKindThatCanBeChosenHasPicturesAndTheOthersHaveNone()
    {
        foreach (ReadyMade picture in ReadyMade.All)
        {
            bool isForTheCard;
            try
            {
                isForTheCard = Drawing.RuleFor(picture.Recipe.Motif) is not null;
            }
            catch (NotSupportedException)
            {
                isForTheCard = false;
            }

            bool isForCSharp = DrawnPicture.IsFor(picture.Recipe.Motif);
            Assert.That(isForTheCard && isForCSharp, Is.False, picture.Key);
            Assert.That(isForTheCard || isForCSharp, Is.EqualTo(Drawing.CanDraw(picture.Recipe.Motif.Kind)), picture.Key);
        }
    }

    [Test]
    public void TheRuleHasEverythingThatTheMotifHas()
    {
        Assert.That(Drawing.RuleFor(new FamilyMotif(Family.Tricorn, C: Ring)), Is.EqualTo(new FractalRule(Family.Tricorn)), "the ring changes nothing on the map");
        Assert.That(Drawing.RuleFor(new FamilyMotif(Family.BurningShip, IsJulia: true, Ring)), Is.EqualTo(new FractalRule(Family.BurningShip, Ring)));
        Assert.That(Drawing.RuleFor(new FamilyMotif(Family.Mandelbrot, IsJulia: true)), Is.EqualTo(new FractalRule(Family.Mandelbrot, Complex.Zero)));
        Assert.That(Drawing.RuleFor(new BodyMotif(new JuliaBody(Ring), 40, 0.25)), Is.EqualTo(new BodyRule(new JuliaBody(Ring), 40, 0.25)));
        Assert.That(Drawing.RuleFor(new BodyMotif(new Mandelbulb(5))), Is.InstanceOf<BodyRule>().With.Property(nameof(BodyRule.Knife)).EqualTo(Photo.NoKnife));

        var newton = (NewtonRule)Drawing.RuleFor(new NewtonMotif([1, -1], StepLength: 1.4));
        Assert.That((newton.Solutions, newton.StepLength), Is.EqualTo(((IReadOnlyList<Complex>)[1, -1], 1.4)));

        Assert.That(Drawing.StepsOf(new FamilyMotif(Family.Mandelbrot, Steps: 300)), Is.EqualTo(300));
        Assert.That(Drawing.StepsOf(new FamilyMotif(Family.Mandelbrot)), Is.Null);
    }

    // ---------------------------------------------------------------- the small picture and the ring

    [Test]
    public void TheSmallPictureIsWhatSwapMakesLarge()
    {
        Recipe map = new Recipe(new FamilyMotif(Family.BurningShip)).WithC(Ring), julia = Drawing.SmallOf(map)!;
        Assert.That(julia, Is.EqualTo(map.Swapped));
        Assert.That(julia.Motif, Is.EqualTo(new FamilyMotif(Family.BurningShip, IsJulia: true, Ring)));
        Assert.That(Drawing.SmallOf(julia)!.Motif, Is.EqualTo(map.Motif), "and back again");

        Assert.That(Drawing.SmallOf(new Recipe(new BodyMotif(new JuliaBody(Ring))))!.Motif, Is.EqualTo(new FamilyMotif(Family.Mandelbrot)), "the map for the body");
        Assert.That(Drawing.SmallOf(new Recipe(new BodyMotif(new Mandelbulb(8)))), Is.Null);
        Assert.That(Drawing.SmallOf(new Recipe(new NewtonMotif(NewtonMotif.Evenly(3)))), Is.Null);
    }

    [Test]
    public void OnlyAMapHasARingAndOnlyAsLongAsItsPlaceIsExact()
    {
        Recipe map = new(new FamilyMotif(Family.Mandelbrot));
        Assert.That(Drawing.HasRingForC(map));
        Assert.That(Drawing.HasRingForC(map with { View = new View(-0.75, 0.1, 1e-8) }));
        Assert.That(Drawing.HasRingForC(map with { View = new View(-0.75, 0.1, 1e-10) }), Is.False);
        Assert.That(Drawing.HasRingForC(map.Swapped!), Is.False);
        Assert.That(Drawing.HasRingForC(new Recipe(new NewtonMotif(NewtonMotif.Evenly(3)))), Is.False);
    }

    [Test]
    public void ARingStaysOnItsNumberUntilItIsOutOfSight()
    {
        Recipe map = new Recipe(new FamilyMotif(Family.Mandelbrot)).WithC(Ring);

        Assert.That(After(new View(-0.8, 0.1, 1)).C, Is.EqualTo(Ring), "in sight");
        Assert.That(After(new View(0.4, 0.1, 1)), Has.Property(nameof(Recipe.C)).EqualTo(new Complex(0.4, 0.1)), "out of sight: back to the middle");
        Assert.That(After(new View(-0.8, 0.156, 1e-10)).Motif, Is.EqualTo(new FamilyMotif(Family.Mandelbrot)), "too deep");
        Assert.That(After(null), Is.EqualTo(map), "the beginning");

        // The number of a Julia picture has nothing to do with what can be seen of it.
        View far = new(1, 1, 0.1);
        Assert.That(map.Swapped!.After(far, Desktop, AreaOf(far)).C, Is.EqualTo(Ring));

        Recipe After(View? view) => map.After(view, Desktop, AreaOf(view ?? map.Home));
    }

    private static Area AreaOf(View view)
    {
        (double x, double y, double right, double up) = (view.X.High, view.Y.High, view.Width / 2, view.Width / 2 * Desktop.Height / Desktop.Width);
        return new Area(x - right, y - up, x + right, y + up);
    }

    [Test]
    public void OneNumberCanBeChangedWithoutTheOthers()
    {
        Recipe newton = new(new NewtonMotif([1, -1, Complex.ImaginaryOne], 1.2));
        Assert.That(((NewtonMotif)newton.WithSolution(1, Ring).Motif).Solutions, Is.EqualTo(new[] { 1, Ring, Complex.ImaginaryOne }));
        Assert.That(((NewtonMotif)newton.WithSolution(1, Ring).Motif).StepLength, Is.EqualTo(1.2));

        Recipe body = new(new BodyMotif(new JuliaBody(0), 40, 0.5));
        Assert.That(body.WithC(Ring).Motif, Is.EqualTo(new BodyMotif(new JuliaBody(Ring), 40, 0.5)));
        Assert.That(newton.WithC(Ring), Is.EqualTo(newton), "nothing to change");
        Assert.That(body.WithSolution(0, Ring), Is.EqualTo(body));
    }

    // ---------------------------------------------------------------- copies and clouds

    [Test]
    public void EveryRingOnAPictureOfCopiesHasItsLetterInTheRule([Values] Pattern pattern)
    {
        CopiesMotif motif = new(pattern);
        if (pattern == Pattern.Fern)
        {
            Assert.That(motif.Rings(), Is.Empty, "it has two sliders instead");
            return;
        }

        Assert.That(Names.Letters(pattern), Has.Count.EqualTo(motif.Rings().Count).And.Unique);
    }

    // Otherwise a link to an enlarged picture would lead to a view that nobody can reach.
    [Test]
    public void WithOtherNumbersTheViewStaysCloseToThePicture()
    {
        Recipe large = new(new CloudMotif(new Attractor(AttractorRule.Clifford, -1.4, 1.6, 1, 0.7)));
        Recipe small = new(new CloudMotif(new Attractor(AttractorRule.Clifford, -1.4, 1.6, 0.1, 0.1)));
        (View wide, View narrow) = (large.Home, small.Home);
        Assert.That(narrow.Width, Is.LessThan(0.8 * wide.Width), "one cloud is smaller than the other");

        // At the edge of the large cloud, there is nothing of the small one.
        Recipe edge = large with { View = new View(wide.X.High + wide.Width / 2, wide.Y.High + wide.Width / 2, wide.Width / 2) };
        View moved = edge.With(small.Motif).View!;
        Assert.That(moved.X.High - narrow.X.High, Is.EqualTo(narrow.Width / 2).Within(1e-12));
        Assert.That(moved.Y.High - narrow.Y.High, Is.EqualTo(narrow.Width / 2).Within(1e-12));

        // The deepest view of the small cloud is too deep for the large one.
        Recipe deep = small with { View = narrow with { Width = narrow.Width / small.Motif.DeepestZoom } };
        Recipe back = deep.With(large.Motif);
        Assert.That(back.Motif, Is.EqualTo(large.Motif));
        Assert.That(back.View!.Width, Is.EqualTo(wide.Width / large.Motif.DeepestZoom).Within(1e-12));

        Assert.That(large.With(small.Motif).View, Is.Null, "from beginning to beginning");
    }

    [TestCase(Lang.En)]
    [TestCase(Lang.De)]
    public void TheEndOfTheZoomIsNamedAsItIs(Lang lang)
    {
        Assert.That((new CopiesMotif(Pattern.Dragon).DeepestZoom, new CopiesMotif(Pattern.Tree).DeepestZoom), Is.EqualTo((1e9, 100.0)));
        Assert.That(Names.Deepest(new CopiesMotif(Pattern.Dragon), lang), Does.StartWith(lang.Pick("1 billion times", "Milliardenfach")));
        Assert.That(Names.Deepest(new CopiesMotif(Pattern.Tree), lang), Does.StartWith(lang.Pick("100 times", "Hundertfach")));
        Assert.That(ReadyMade.Of(Kind.Clouds).Select(picture => Names.Deepest(picture.Recipe.Motif, lang)).Distinct().Count(), Is.EqualTo(2), "a point that jumps, and paths");
    }

    // ---------------------------------------------------------------- the sliders

    [Test]
    public void EachNotchGivesMoreStepsAndIsFoundAgain()
    {
        Assert.That(StepScale.StepsAt(0), Is.Null);
        Assert.That(StepScale.NotchOf(null), Is.Zero);

        int[] steps = [.. Enumerable.Range(1, StepScale.Last).Select(notch => StepScale.StepsAt(notch)!.Value)];
        Assert.That((steps[0], steps[^1]), Is.EqualTo((FamilyMotif.FewestSteps, FamilyMotif.MostSteps)));
        Assert.That(steps, Is.Ordered.And.Unique);
        Assert.That(steps.Select(number => StepScale.NotchOf(number)), Is.EqualTo(Enumerable.Range(1, StepScale.Last)));
    }

    // Otherwise the slider would stand at its end and say something else than the picture.
    [Test]
    public void TheSlidersReachTheColoursOfEveryPicture()
    {
        foreach (ReadyMade picture in Drawable)
        {
            ColourScale scale = ColourScale.For(picture.Recipe.Motif.Kind);
            Colouring colours = picture.Recipe.Colours;
            Assert.That(colours.Density, Is.InRange(scale.Density.Min, scale.Density.Max), picture.Key);
            Assert.That(scale.PlaceOf(colours.Shift), Is.InRange(scale.Shift.Min, scale.Shift.Max), picture.Key);
        }
    }

    [TestCase(Kind.Mandelbrot, -0.1, 0.9)]
    [TestCase(Kind.Mandelbrot, 1, 1)]
    [TestCase(Kind.Mandelbrot, 0, 0)]
    [TestCase(Kind.Space, 2.25, 0.25)]
    [TestCase(Kind.Newton, -0.1, -0.1)]
    [TestCase(Kind.Copies, -0.1, 0.9)]
    [TestCase(Kind.Clouds, -0.1, -0.1)]
    public void OnACircleOfColoursEveryShiftHasItsPlace(Kind kind, double shift, double place) =>
        Assert.That(ColourScale.For(kind).PlaceOf(shift), Is.EqualTo(place).Within(1e-12));

    // ---------------------------------------------------------------- names and small pictures

    [Test]
    public void EverythingThatCanBeChosenHasItsOwnName([Values] Lang lang)
    {
        Assert.That(Enum.GetValues<Kind>().Select(kind => kind.Name(lang)), Is.Unique);
        Assert.That(Names.Families.Select(family => family.Name(lang)), Is.Unique.And.Exactly(9).Items);
        Assert.That(Enum.GetValues<Pattern>().Select(pattern => pattern.Name(lang)), Is.Unique);
        Assert.That(Names.Clouds.Select(rule => rule.Name()), Is.Unique.And.Exactly(3).Items);
        foreach (Kind kind in Enum.GetValues<Kind>())
        {
            Assert.That(ReadyMade.Of(kind).Select(picture => picture.Name(lang)), Is.Unique.And.All.Not.Empty, $"{kind}");
        }
    }

    [Test]
    public void EveryRuleInALinkCanAlsoBeChosen()
    {
        Assert.That(ReadyMade.All.Select(picture => picture.Recipe.Motif).OfType<FamilyMotif>().Select(motif => motif.Family).Distinct(), Is.SubsetOf(Names.Families));
        Assert.That(ReadyMade.All.Select(picture => picture.Recipe.Motif).OfType<CloudMotif>().Select(motif => motif.Attractor?.Rule).Distinct(), Is.SubsetOf(Names.Clouds));
    }

    [Test]
    public void EveryButtonHasItsPicture()
    {
        string folder = Path.Combine(FindRoot(), "src", "Fractals.Web", "wwwroot", "images", "generator");
        IEnumerable<string> needed = Drawable.Concat(Enum.GetValues<Kind>().Select(kind => ReadyMade.Of(kind).First())).Select(picture => picture.Key).Distinct();
        string[] there = [.. Directory.GetFiles(folder).Select(file => Path.GetFileName(file))];

        Assert.That(there, Is.EquivalentTo(needed.Select(key => $"{key}.webp")));
        Assert.That(there.Max(file => new FileInfo(Path.Combine(folder, file)).Length), Is.LessThan(60_000));
    }

    private static string FindRoot()
    {
        DirectoryInfo? folder = new(TestContext.CurrentContext.TestDirectory);
        while (folder is not null && !Directory.Exists(Path.Combine(folder.FullName, "src")))
        {
            folder = folder.Parent;
        }

        return folder?.FullName ?? throw new DirectoryNotFoundException("The tests do not run inside the project.");
    }
}

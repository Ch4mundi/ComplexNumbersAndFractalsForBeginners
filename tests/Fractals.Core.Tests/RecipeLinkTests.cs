using System.Globalization;
using System.Numerics;
using Fractals.Core.Recipes;

namespace Fractals.Core.Tests;

public class RecipeLinkTests
{
    private static readonly Exact Truth = new(400);

    /// <summary>
    /// The links as they lie in the messages of other people. If this test fails, version 1 has changed: old links would show something else. Then
    /// the new way of writing needs the version 2, and version 1 has to be read as before.
    /// </summary>
    private static readonly (string Key, string Link)[] Links =
    [
        ("seahorses", "1&kind=mandelbrot&x=-0.743643887&y=0.131825904&w=0.0053&colours=classic,0.24,0.35"),
        ("mandelbrot", "1&kind=mandelbrot"),
        ("ship", "1&kind=mandelbrot&rule=ship&x=-1.7625&y=-0.03&w=0.17&colours=embers,0.3,0.75"),
        ("dust", "1&kind=mandelbrot&side=julia&c=-0.8,0.156&x=0&y=0&w=3.5&colours=blossom,0.2,0.7"),
        ("four", "1&kind=mandelbrot&rule=z4&colours=lagoon,0.3,0.6"),
        ("newton-three", "1&kind=newton"),
        ("newton-five", "1&kind=newton&solutions=0,1,-0.9511,0.309,-0.5878,-0.809,0.5878,-0.809,0.9511,0.309"),
        ("newton-four", "1&kind=newton&solutions=1,0,0,1,-1,0,0,-1"),
        ("newton-long-steps", "1&kind=newton&step=1.7"),
        ("newton-moved", "1&kind=newton&solutions=-1.2,0.9,0.7,0.4,-0.3,-0.6&x=-0.1&y=0.2&w=4.4"),
        ("dragon", "1&kind=copies&pattern=dragon"),
        ("snowflake", "1&kind=copies&pattern=snowflake&colours=lagoon,0.5,0.3"),
        ("fern", "1&kind=copies&pattern=fern&colours=lagoon,0.5,0.28"),
        ("triangle", "1&kind=copies&pattern=triangle&colours=embers,0.35,0.42"),
        ("tree", "1&kind=copies&pattern=tree&colours=blossom,0.4,0.45"),
        ("cloud-rose", "1&kind=clouds&rule=clifford&settings=-1.4,1.6,1,0.7"),
        ("cloud-veil", "1&kind=clouds&rule=dejong&colours=lagoon,1,0"),
        ("cloud-ribbon", "1&kind=clouds&rule=dejong&settings=1.4,-2.3,2.4,-2.1&colours=blossom,1,0"),
        ("cloud-shell", "1&kind=clouds&rule=clifford&colours=embers,1,0"),
        ("buddhabrot", "1&kind=clouds&rule=buddhabrot"),
        ("bulb", "1&kind=space&body=bulb&power=8"),
        ("bulb-three", "1&kind=space&body=bulb&power=3&steps=10&x=-0.7&y=0.4&w=4.2&colours=embers,0.7,0.1"),
        ("bulb-open", "1&kind=space&body=bulb&power=8&knife=0&x=-1.1&y=0.85&w=4.2&colours=blossom,0.75,0"),
        ("julia-body", "1&kind=space&body=julia&c=-0.12,0.75&steps=60&x=-1.1&y=0.45&w=4.4&colours=lagoon,0.75,0.1"),
        ("julia-body-open", "1&kind=space&body=julia&c=-1,0&steps=60&knife=0&x=-1.1&y=0.75&w=3.3&colours=classic,0.5,0.15"),
        ("own-sine", "1&kind=own&formula=c%2Asin%28z%29&side=julia&c=1,0.4"),
        ("own-cosine", "1&kind=own&formula=c%2Acos%28z%29&c=1.3,0.5&x=0&y=0&w=13&colours=embers,0.3,0.55"),
        ("own-cube", "1&kind=own&formula=z%5E3%20%2B%20c%2Asin%28z%29&c=-1.1,0.6&x=-0.35&y=0&w=3.4&colours=lagoon,0.6,0.35"),
        ("own-sine-of-square", "1&kind=own&formula=sin%28z%5E2%29%20%2B%20c&side=julia&c=0.3,0.5&x=0&y=0&w=5.6&colours=blossom,0.3,0.6"),
        ("own-holes", "1&kind=own&formula=z%5E2%20%2B%20c%2Fz%5E2&side=julia&c=0.05,0.02&x=0&y=0&w=3.8"),
    ];

    [Test]
    public void Version_1_is_written_as_ever() =>
        Assert.That(ReadyMade.All.Select(picture => (picture.Key, RecipeLink.Write(picture.Recipe))), Is.EqualTo(Links));

    [Test]
    public void Version_1_is_read_as_ever()
    {
        foreach ((ReadyMade picture, (_, string link)) in ReadyMade.All.Zip(Links))
        {
            Assert.That(RecipeLink.Read(link), Is.EqualTo(new ReadRecipe(picture.Recipe, IsExact: true)), picture.Key);
            Assert.That(RecipeLink.Read($"#{link}"), Is.EqualTo(new ReadRecipe(picture.Recipe, IsExact: true)), picture.Key);
        }
    }

    // What a link does not say is the usual, and that must not change either. Every value here is written out a second time on purpose.
    [Test]
    public void What_a_link_leaves_out_means_the_same_as_ever()
    {
        Complex[] three = [1, Complex.FromPolarCoordinates(1, Math.Tau / 3), Complex.FromPolarCoordinates(1, 2 * Math.Tau / 3)];
        Colouring steps = new(Palette.Classic, 0.3, 0.6), way = new(Palette.Classic, 0.5, 0.2), cloud = new(Palette.Classic, 1, 0);
        AssertUsual("1&kind=mandelbrot", motif => motif is FamilyMotif { Family: { Power: 2, Fold: Fold.None }, IsJulia: false, C: null, Steps: null }, new(-2.1, -1.2, 0.7, 1.2), steps);
        AssertUsual("1&kind=mandelbrot&side=julia", motif => motif is FamilyMotif { IsJulia: true, C: null }, new(-1.75, -1.25, 1.75, 1.25), steps);
        AssertUsual("1&kind=mandelbrot&rule=ship", motif => motif is FamilyMotif { Family.Fold: Fold.MakePositive }, new(-2.3, -2, 1.5, 1.1), steps);
        AssertUsual("1&kind=mandelbrot&rule=tricorn", motif => motif is FamilyMotif { Family.Fold: Fold.Mirror }, new(-2.1, -1.85, 1.15, 1.85), steps);
        AssertUsual("1&kind=mandelbrot&rule=z3", motif => motif is FamilyMotif { Family.Power: 3 }, new(-0.9, -1.4, 0.9, 1.4), steps);
        AssertUsual("1&kind=mandelbrot&rule=z8", motif => motif is FamilyMotif { Family.Power: 8 }, new(-1.3, -1.2, 1.3, 1.2), steps);
        AssertUsual("1&kind=newton", motif => motif is NewtonMotif { StepLength: 1, Solutions: var found } && AreNear(found, three), new(-2, -1.6, 2, 1.6), new(Palette.Classic, 0.1, -0.1));
        AssertUsual("1&kind=copies&pattern=dragon", motif => IsCopies(motif, new Complex(0.5, 0.5)), new(-0.45, -0.45, 1.3, 0.79), way);
        AssertUsual("1&kind=copies&pattern=snowflake", motif => IsCopies(motif, new Complex(0.5, Math.Sqrt(3) / 6)), new(-0.66, -0.66, 0.66, 0.66), way);
        AssertUsual("1&kind=copies&pattern=triangle", motif => IsCopies(motif, -1, new Complex(0, Math.Sqrt(3)), 1), new(-1.2, -0.13, 1.2, 1.87), way);
        AssertUsual("1&kind=copies&pattern=fern", motif => IsCopies(motif, new Complex(0.85, -0.04)), new(-2.7, -0.4, 3.3, 10.4), way);
        AssertUsual("1&kind=copies&pattern=tree", motif => IsCopies(motif, Complex.FromPolarCoordinates(0.68, Math.PI * 35 / 180), Complex.FromPolarCoordinates(0.62, -Math.PI * 43 / 180)), new(-2.2, -0.3, 2.2, 3.2), way);
        AssertUsual("1&kind=clouds&rule=clifford", motif => motif is CloudMotif { Tone: Tone.Veils, Attractor: { Rule: AttractorRule.Clifford, A: 1.7, B: 1.7, C: 0.6, D: 1.2 } }, new(-1.664, -2.288, 1.664, 2.288), cloud);
        AssertUsual("1&kind=clouds&rule=dejong", motif => motif is CloudMotif { Tone: Tone.Veils, Attractor: { Rule: AttractorRule.DeJong, A: -2, B: -2, C: -1.2, D: 2 } }, new(-2.08, -2.08, 2.08, 2.08), cloud);
        AssertUsual("1&kind=clouds&rule=buddhabrot", motif => motif is CloudMotif { Tone: Tone.Glow, Attractor: null }, new(-1.9, -1.2, 1.3, 1.2), cloud);
        AssertUsual("1&kind=space&body=bulb&power=8", motif => motif is BodyMotif { Body: Mandelbulb { Power: 8 }, Steps: 8, Knife: null }, new(-2.6, -1.05, 0.4, 1.95), new(Palette.Classic, -0.45, 0.72));
        AssertUsual("1&kind=space&body=julia&c=-1,0", motif => motif is BodyMotif { Body: JuliaBody, Steps: 40, Knife: null }, new(-2.6, -1.05, 0.4, 1.95), new(Palette.Classic, -0.42, 0.66));
        AssertUsual("1&kind=own&formula=z", motif => motif is OwnMotif { Formula: "z", IsJulia: false, C: null, Start: null, A: null, B: null, Steps: null }, new(-3, -2, 3, 2), steps);

        static void AssertUsual(string link, Predicate<Motif> isRight, Area home, Colouring colours)
        {
            ReadRecipe read = RecipeLink.Read(link)!;
            Assert.That(read.IsExact, link);
            Assert.That(isRight(read.Recipe.Motif), $"{link}: {read.Recipe.Motif}");
            Area actual = read.Recipe.Motif.Home;
            Assert.That(new[] { actual.XMin, actual.YMin, actual.XMax, actual.YMax }, Is.EqualTo(new[] { home.XMin, home.YMin, home.XMax, home.YMax }).Within(1e-9), link);
            Assert.That(read.Recipe.Colours, Is.EqualTo(colours), link);
            Assert.That((read.Recipe.Shape.Key, read.Recipe.View), Is.EqualTo(("5:3", (View?)null)), link);
        }

        static bool IsCopies(Motif motif, params Complex[] numbers) => motif is CopiesMotif { Steps: null, Numbers: var found } && AreNear(found, numbers);

        static bool AreNear(IReadOnlyList<Complex> found, Complex[] wanted) =>
            found.Count == wanted.Length && found.Zip(wanted, (a, b) => (a - b).Magnitude).All(distance => distance < 1e-9);
    }

    [TestCase("")]
    [TestCase("de-DE")]
    [TestCase("ar-SA")]
    public void Every_picture_survives_the_way_through_a_link(string culture)
    {
        CultureInfo before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            SomeRecipes some = new(new Random(1));
            for (int i = 0; i < 6000; i++)
            {
                Recipe recipe = some.Next();
                string link = RecipeLink.Write(recipe);
                ReadRecipe read = RecipeLink.Read(link)!;

                Assert.That(read.IsExact, link);
                Assert.That(RecipeLink.Write(read.Recipe), Is.EqualTo(link), "written again");
                AssertAlike(read.Recipe, recipe, link);
                Assert.That(link, Has.Length.LessThan(700));
                Assert.That(link.All(sign => char.IsAsciiLetterOrDigit(sign) || "-.&=,:%".Contains(sign)), link);
                Assert.That(char.IsAsciiLetterOrDigit(link[^1]), "messengers leave out a sign at the end");
            }
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    // A million times smaller than the picture: nobody sees it, not even with 4096 pixels.
    private static void AssertAlike(Recipe actual, Recipe expected, string link)
    {
        double most = 1e-6 * expected.Seen.Width;
        AssertNear(actual.Seen.X, expected.Seen.X);
        AssertNear(actual.Seen.Y, expected.Seen.Y);
        Assert.That(actual.Seen.Width, Is.EqualTo(expected.Seen.Width).Within(1e-4 * expected.Seen.Width), link);
        Assert.That(actual.View is null, Is.EqualTo(expected.View is null), link);
        Assert.That(actual.Shape, Is.EqualTo(expected.Shape), link);
        Assert.That((actual.Colours.Palette, actual.Colours.HasBands), Is.EqualTo((expected.Colours.Palette, expected.Colours.HasBands)), link);
        Assert.That(actual.Colours.Density, Is.EqualTo(expected.Colours.Density).Within(5.1e-5), link);
        Assert.That(actual.Colours.Shift, Is.EqualTo(expected.Colours.Shift).Within(5.1e-5), link);

        // Everything that is not a number in the plane, and then the numbers.
        Assert.That(Rest(actual.Motif), Is.EqualTo(Rest(expected.Motif)), link);
        Complex[] places = PlacesOf(actual.Motif), wanted = PlacesOf(expected.Motif);
        Assert.That(places, Has.Length.EqualTo(wanted.Length), link);
        for (int i = 0; i < places.Length; i++)
        {
            Assert.That((places[i] - wanted[i]).Magnitude, Is.LessThan(Math.Max(most, 1e-15)), link);
        }

        Assert.That(SettingsOf(actual.Motif), Is.EqualTo(SettingsOf(expected.Motif)).Within(5.1e-5), link);

        void AssertNear(TwoDoubles a, TwoDoubles b) =>
            Assert.That(BigInteger.Abs(Truth.Of(a) - Truth.Of(b)), Is.LessThan(Truth.Of(most)), link);
    }

    private static Complex[] PlacesOf(Motif motif) => motif switch
    {
        FamilyMotif { C: { } c } => [c],
        NewtonMotif newton => [.. newton.Solutions],
        CopiesMotif copies => [.. copies.Numbers],
        BodyMotif { Body: JuliaBody julia } => [julia.C],
        OwnMotif own => [.. new[] { own.C, own.Start, own.A, own.B }.OfType<Complex>()],
        _ => [],
    };

    private static double[] SettingsOf(Motif motif) => motif switch
    {
        NewtonMotif newton => [newton.StepLength],
        CloudMotif { Attractor: { } a } => [a.A, a.B, a.C, a.D],
        BodyMotif { Knife: { } knife } => [knife],
        _ => [],
    };

    private static object Rest(Motif motif) => motif switch
    {
        FamilyMotif family => (family.Family, family.IsJulia, family.C is null, family.Steps),
        NewtonMotif newton => newton.Solutions.Count,
        CopiesMotif copies => (copies.Pattern, copies.Steps),
        CloudMotif cloud => (cloud.Attractor?.Rule, cloud.Tone),
        BodyMotif body => (body.Body.GetType(), body.Body.Power, body.Steps, body.Knife is null),
        OwnMotif own => (own.Formula, own.IsJulia, own.C is null, own.Start is null, own.A is null, own.B is null, own.Steps),
        _ => throw new NotSupportedException(),
    };

    // At the end of the zoom, two pixels differ in the 16th digit. The place needs 19 decimals.
    [Test]
    public void At_ten_trillion_times_the_link_leads_to_the_same_pixel()
    {
        (TwoDoubles x, TwoDoubles y) = (Truth.Pair("-0.7436438870371587047891"), Truth.Pair("0.1318259042053119754321"));
        Recipe recipe = new(new FamilyMotif(Family.Mandelbrot), new(Palette.Classic), Shape.Usual, new View(x, y, 4e-13));

        string link = RecipeLink.Write(recipe);
        Assert.That(link, Is.EqualTo("1&kind=mandelbrot&x=-0.7436438870371587048&y=0.1318259042053119754&w=4e-13&colours=classic,0.12,0.91"));

        View view = RecipeLink.Read(link)!.Recipe.Seen;
        BigInteger pixel = Truth.Of(4e-13 / 4096);
        Assert.That(BigInteger.Abs(Truth.Of(view.X) - Truth.Of(x)) * 100, Is.LessThan(pixel));
        Assert.That(BigInteger.Abs(Truth.Of(view.Y) - Truth.Of(y)) * 100, Is.LessThan(pixel));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("#")]
    [TestCase("main")]
    [TestCase("#main")]
    [TestCase("&kind=newton")]
    [TestCase("kind=newton")]
    [TestCase("1x&kind=newton")]
    [TestCase("-1&kind=newton")]
    public void Other_fragments_are_no_recipes(string? text) => Assert.That(RecipeLink.Read(text), Is.Null);

    // Whatever cannot be used is replaced with the usual, the rest stays.
    [TestCase("1", "1&kind=mandelbrot", true)]
    [TestCase("1&", "1&kind=mandelbrot", true)]
    [TestCase("2&kind=newton&step=1.5", "1&kind=newton&step=1.5", false)]
    [TestCase("01&kind=newton", "1&kind=newton", false)]
    [TestCase("1&kind=dance", "1&kind=mandelbrot", false)]
    [TestCase("1&kind=Newton", "1&kind=mandelbrot", false)]
    [TestCase("1&kind=newton&step=99", "1&kind=newton", false)]
    [TestCase("1&kind=newton&step=", "1&kind=newton", false)]
    [TestCase("1&kind=newton&step", "1&kind=newton", false)]
    [TestCase("1&kind=newton&step=1.5&step=1.6", "1&kind=newton&step=1.5", false)]
    [TestCase("1&kind=newton&solutions=1,0,2", "1&kind=newton", false)]
    [TestCase("1&kind=newton&solutions=1,0", "1&kind=newton", false)]
    [TestCase("1&kind=newton&solutions=1,0,NaN,0", "1&kind=newton", false)]
    [TestCase("1&kind=newton&knife=0", "1&kind=newton", false)]
    [TestCase("1&kind=mandelbrot&x=0.1&y=0.1", "1&kind=mandelbrot", false)]
    [TestCase("1&kind=mandelbrot&x=0.1&y=0.1&w=0", "1&kind=mandelbrot", false)]
    [TestCase("1&kind=mandelbrot&x=0.1&y=0.1&w=-1", "1&kind=mandelbrot", false)]
    [TestCase("1&kind=mandelbrot&x=0.1&y=0.1&w=1e-14", "1&kind=mandelbrot", false)]
    [TestCase("1&kind=mandelbrot&rule=z3&x=0.1&y=0.1&w=1e-9", "1&kind=mandelbrot&rule=z3", false)]
    [TestCase("1&kind=mandelbrot&x=0.1&y=0.1&w=100", "1&kind=mandelbrot", false)]
    [TestCase("1&kind=mandelbrot&x=50&y=0.1&w=1", "1&kind=mandelbrot", false)]
    [TestCase("1&kind=mandelbrot&steps=1000000", "1&kind=mandelbrot", false)]
    [TestCase("1&kind=mandelbrot&steps=99999999999", "1&kind=mandelbrot", false)]
    [TestCase("1&kind=mandelbrot&steps=1.5", "1&kind=mandelbrot", false)]
    [TestCase("1&kind=mandelbrot&colours=pink,0.1,0.1", "1&kind=mandelbrot", false)]
    [TestCase("1&kind=mandelbrot&colours=classic,9,0", "1&kind=mandelbrot", false)]
    [TestCase("1&kind=mandelbrot&colours=classic,0.1,2", "1&kind=mandelbrot", false)]
    [TestCase("1&kind=mandelbrot&colours=ff0000,1,0", "1&kind=mandelbrot", false)]
    [TestCase("1&kind=mandelbrot&colours=ff0000-00ff0g,1,0", "1&kind=mandelbrot", false)]
    [TestCase("1&kind=mandelbrot&colours=ff0000-00ff00,1,0", "1&kind=mandelbrot&colours=ff0000-00ff00,1,0", true)]
    [TestCase("1&kind=mandelbrot&colours=FF0000-00FF00,1,0,bands", "1&kind=mandelbrot&colours=ff0000-00ff00,1,0,bands", true)]
    [TestCase("1&kind=mandelbrot&shape=7:1", "1&kind=mandelbrot", false)]
    [TestCase("1&kind=mandelbrot&shape=9:16", "1&kind=mandelbrot&shape=9:16", true)]
    [TestCase("1&kind=copies&pattern=dragon&numbers=5,5", "1&kind=copies&pattern=dragon", false)]
    [TestCase("1&kind=copies&pattern=tree&numbers=0.5,0", "1&kind=copies&pattern=tree", false)]
    [TestCase("1&kind=clouds&rule=clifford&settings=1,2,3", "1&kind=clouds&rule=clifford", false)]
    [TestCase("1&kind=clouds&rule=dejong&settings=1,2,3,4", "1&kind=clouds&rule=dejong", false)]
    [TestCase("1&kind=space&body=bulb&power=99", "1&kind=space&body=bulb&power=8", false)]
    [TestCase("1&kind=space&body=julia&c=9,9", "1&kind=space&body=julia&c=0,0", false)]
    [TestCase("1&kind=own", "1&kind=own&formula=z%5E2%20%2B%20c", false)]
    [TestCase("1&kind=own&formula=%3Cscript%3E", "1&kind=own&formula=z%5E2%20%2B%20c", false)]
    [TestCase("1&kind=own&formula=z%ZZ", "1&kind=own&formula=z%5E2%20%2B%20c", false)]
    [TestCase("1&kind=own&formula=z*z+c", "1&kind=own&formula=z%2Az%2Bc", true)]
    [TestCase("1&kind=own&formula=Z²%2B%43", "1&kind=own&formula=z%5E2%2Bc", true)]
    [TestCase("1&kind=own&formula=z%5E&c=1,1", "1&kind=own&formula=z%5E2%20%2B%20c", false)]
    [TestCase("1&kind=own&formula=sin(z)%2Bc&side=julia&start=99999,3&a=2,0", "1&kind=own&formula=sin%28z%29%2Bc&side=julia", false)]
    [TestCase("1&kind=own&formula=sin(z)%2Bc&steps=1", "1&kind=own&formula=sin%28z%29%2Bc", false)]
    [TestCase("1&hello=world", "1&kind=mandelbrot", false)]
    public void Damaged_links_still_show_something(string link, string expected, bool isExact)
    {
        ReadRecipe read = RecipeLink.Read(link)!;
        Assert.That((RecipeLink.Write(read.Recipe), read.IsExact), Is.EqualTo((expected, isExact)));
    }

    [Test]
    public void A_very_long_link_is_not_even_looked_at()
    {
        ReadRecipe read = RecipeLink.Read("1&kind=newton&step=1.5&solutions=" + new string('1', 5_000_000))!;
        Assert.That((RecipeLink.Write(read.Recipe), read.IsExact), Is.EqualTo(("1&kind=mandelbrot", false)));
    }

    // Links come from strangers, and messengers break them.
    [Test]
    public void No_damage_leads_to_an_error()
    {
        const string Signs = "0123456789-.,&=:%#eE+~ abcxyzwNaN\u0000\u00fc\ud83d\u2212";
        Random random = new(2);
        SomeRecipes some = new(random);
        string[] numbers = ["NaN", "Infinity", "-Infinity", "1e999", "-1e308", "1e-999", "1e-300", "-0", "", ".", "-", "1,1", "99999999999999999999", new('9', 70)];
        int readable = 0;
        for (int i = 0; i < 40_000; i++)
        {
            string link = RecipeLink.Write(some.Next());
            for (int damage = random.Next(1, 4); damage > 0; damage--)
            {
                int place = random.Next(link.Length), length = random.Next(Math.Min(12, link.Length - place));
                link = random.Next(5) switch
                {
                    0 => link[..place],
                    1 => link.Remove(place, length),
                    2 => link.Insert(place, Signs[random.Next(Signs.Length)].ToString()),
                    3 => link.Insert(place, link.Substring(place, length)),
                    _ => ReplaceOneValue(link),
                };
                if (link.Length == 0)
                {
                    break;
                }
            }

            if (RecipeLink.Read(link) is not { } read)
            {
                continue;
            }

            readable++;
            Recipe recipe = read.Recipe;
            Assert.That(recipe.Motif.IsPossible, link);
            Assert.That(recipe.Motif.Allows(recipe.Seen, recipe.Home), link);
            Assert.That(double.IsFinite(recipe.Seen.Width) && recipe.Seen.Width > 0, link);
            Assert.That(Shape.All, Does.Contain(recipe.Shape), link);
            Assert.That(RecipeLink.Read(RecipeLink.Write(recipe))!.IsExact, link);
        }

        Assert.That(readable, Is.GreaterThan(30_000));

        string ReplaceOneValue(string link)
        {
            string[] parts = link.Split('&');
            int part = random.Next(parts.Length);
            parts[part] = $"{parts[part].Split('=')[0]}={numbers[random.Next(numbers.Length)]}";
            return string.Join('&', parts);
        }
    }
}

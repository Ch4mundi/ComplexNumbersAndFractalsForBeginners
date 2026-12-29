using System.Numerics;
using Fractals.Core.Recipes;

namespace Fractals.Core.Tests;

public class RecipeTests
{
    private static readonly Recipe[] Known = [.. ReadyMade.All.Select(picture => picture.Recipe)];

    [Test]
    public void There_are_five_ready_made_pictures_of_every_kind()
    {
        Assert.That(ReadyMade.All.Select(picture => picture.Key), Is.Unique);
        Assert.That(Known, Is.Unique);
        foreach (Kind kind in Enum.GetValues<Kind>())
        {
            Assert.That(ReadyMade.Of(kind).Count(), Is.EqualTo(5), $"{kind}");
        }
    }

    [Test]
    public void Every_ready_made_picture_is_possible()
    {
        foreach (ReadyMade picture in ReadyMade.All)
        {
            Assert.That(picture.Recipe.Motif.IsPossible, picture.Key);
            Assert.That(picture.Recipe.Motif.Allows(picture.Recipe.Seen, picture.Recipe.Home), picture.Key);
        }
    }

    // A page links to them. So each must come out of its link as it went in, and a riddle must not be one of the pictures that are only a click away.
    [Test]
    public void Riddles_and_suggestions_come_through_a_link()
    {
        Recipe[] recipes = [.. Riddle.All.Select(riddle => riddle.Recipe), .. Suggestion.All];
        Assert.That(Riddle.All, Has.Count.EqualTo(3));
        Assert.That(Riddle.All.Select(riddle => riddle.Key), Is.Unique);
        foreach (Recipe recipe in recipes)
        {
            Assert.That(recipe.Motif.IsPossible, $"{recipe.Motif}");
            Assert.That(RecipeLink.Read(RecipeLink.Write(recipe)), Is.EqualTo(new ReadRecipe(recipe, IsExact: true)));
        }

        Assert.That(recipes.Select(recipe => recipe.Motif).Intersect(ReadyMade.All.Select(picture => picture.Recipe.Motif)), Is.Empty);
    }

    // "Is this one chosen?" and undo ask whether two recipes make the same picture. Lists and palettes are compared by what is in them.
    [Test]
    public void Recipes_with_the_same_content_are_equal()
    {
        Assert.That(new NewtonMotif([1, -1], 1.5), Is.EqualTo(new NewtonMotif(new List<Complex> { 1, -1 }, 1.5)));
        Assert.That(new NewtonMotif([1, -1], 1.5), Is.Not.EqualTo(new NewtonMotif([1, -1], 1.4)));
        Assert.That(new NewtonMotif([1, -1]), Is.Not.EqualTo(new NewtonMotif([-1, 1])), "the colours would be different");
        Assert.That(new NewtonMotif([1, -1]).GetHashCode(), Is.EqualTo(new NewtonMotif(new List<Complex> { 1, -1 }).GetHashCode()));

        CopiesMotif fern = new(Pattern.Fern);
        Assert.That(fern, Is.EqualTo(new CopiesMotif(Pattern.Fern, new List<Complex> { new(0.85, -0.04) })));
        Assert.That(fern.GetHashCode(), Is.EqualTo(new CopiesMotif(Pattern.Fern, new List<Complex> { new(0.85, -0.04) }).GetHashCode()));
        Assert.That(fern, Is.Not.EqualTo(fern with { Steps = 3 }));
        Assert.That(fern, Is.Not.EqualTo(fern with { Numbers = [new(0.85, 0.04)] }));
        Assert.That(new CopiesMotif(Pattern.Dragon, [0.5]), Is.Not.EqualTo(new CopiesMotif(Pattern.Snowflake, [0.5])));

        Recipe own = Known[0] with { Colours = new(Palette.Of([(1, 2, 3), (4, 5, 6)])) };
        Assert.That(own, Is.EqualTo(Known[0] with { Colours = new(Palette.Of([(1, 2, 3), (4, 5, 6)])) }));
        Assert.That(own, Is.Not.EqualTo(Known[0] with { Colours = new(Palette.Of([(1, 2, 3), (4, 5, 7)])) }));
    }

    private static IEnumerable<PictureSize> Sizes => [new(1000, 600), new(343, 206), new(390, 700), new(1920, 1080), new(500, 500)];

    // Whoever opens a link on another screen sees at least everything that the sender has seen.
    [Test]
    public void Another_window_shows_the_whole_picture()
    {
        foreach (Recipe known in Known)
        {
            foreach (Shape shape in Shape.All)
            {
                Recipe recipe = known with { Shape = shape };
                (double width, double height) = (recipe.Seen.Width, recipe.Seen.Width / shape.Ratio);
                foreach (PictureSize size in Sizes)
                {
                    View view = recipe.SeenIn(size);
                    double seenHeight = view.Width * size.Height / size.Width;

                    Assert.That((view.X, view.Y), Is.EqualTo((recipe.Seen.X, recipe.Seen.Y)));
                    Assert.That(view.Width, Is.GreaterThanOrEqualTo(width * (1 - 1e-12)));
                    Assert.That(seenHeight, Is.GreaterThanOrEqualTo(height * (1 - 1e-12)));
                    Assert.That(Math.Min(view.Width / width, seenHeight / height), Is.EqualTo(1).Within(1e-12), "and not more than necessary");
                }
            }
        }
    }

    // Otherwise the picture would creep away with every small movement in a window whose shape is a pixel off.
    [Test]
    public void Moving_nothing_changes_nothing()
    {
        foreach (PictureSize size in Sizes)
        {
            Recipe recipe = Known[0], again = recipe;
            for (int i = 0; i < 1000; i++)
            {
                again = again.MovedTo(again.SeenIn(size), size);
            }

            Assert.That(again.Seen.Width, Is.EqualTo(recipe.Seen.Width).Within(1e-12));
            Assert.That((again.Seen.X, again.Seen.Y), Is.EqualTo((recipe.Seen.X, recipe.Seen.Y)));
        }
    }

    [Test]
    public void The_beginning_shows_the_whole_motif_in_every_shape()
    {
        foreach (Recipe known in Known)
        {
            Area area = known.Motif.Home;
            foreach (Shape shape in Shape.All)
            {
                View home = (known with { Shape = shape, View = null }).Seen;
                (double halfWidth, double halfHeight) = (home.Width / 2 * (1 + 1e-12), home.Width / shape.Ratio / 2 * (1 + 1e-12));
                Assert.That(home.X.High - halfWidth <= area.XMin && home.X.High + halfWidth >= area.XMax);
                Assert.That(home.Y.High - halfHeight <= area.YMin && home.Y.High + halfHeight >= area.YMax);
            }
        }
    }

    [Test]
    public void The_long_side_has_as_many_pixels_as_wanted()
    {
        Assert.That(Shape.All.Select(shape => shape.WithLongSide(3840)), Is.EqualTo(new PictureSize[] { new(3840, 2304), new(3840, 2160), new(3840, 3840), new(2160, 3840) }));
        Assert.That(Shape.All.Select(shape => shape.Key), Is.EqualTo(new[] { "5:3", "16:9", "1:1", "9:16" }));
    }

    // Everything that the picture of copies shows at the beginning: with too small a frame, something would be cut off.
    [Test]
    public void Copies_fit_into_the_first_view()
    {
        foreach (Pattern pattern in Enum.GetValues<Pattern>())
        {
            CopiesMotif motif = new(pattern);
            var places = new Complex[20_000];
            new Jumps(places.Length, [.. motif.Copies().Select(_ => 1.0)], new Random(1)).Follow(motif.Copies(), motif.Copies()[0].Shift, places);
            Complex[] all = [.. motif.Beginning().SelectMany(copy => places.Skip(20).Append(0).Select(copy.Of))];

            Area home = motif.Home;
            Assert.That(all.Min(place => place.Real), Is.GreaterThan(home.XMin), $"{pattern}");
            Assert.That(all.Max(place => place.Real), Is.LessThan(home.XMax), $"{pattern}");
            Assert.That(all.Min(place => place.Imaginary), Is.GreaterThan(home.YMin), $"{pattern}");
            Assert.That(all.Max(place => place.Imaginary), Is.LessThan(home.YMax), $"{pattern}");
            Assert.That(all.Max(place => place.Imaginary) - all.Min(place => place.Imaginary), Is.GreaterThan(0.6 * (home.YMax - home.YMin)), $"{pattern}: not tiny either");
        }
    }

    // Copies are thin lines and small dots. 3 is what the guidelines for accessible pages ask for.
    [Test]
    public void Ready_made_copies_are_visible_on_the_dark_board()
    {
        double board = Light((0x25, 0x28, 0x2d));
        foreach (ReadyMade picture in ReadyMade.Of(Kind.Copies))
        {
            Colouring colours = picture.Recipe.Colours;
            for (double way = 0; way <= 1; way += 0.01)
            {
                double contrast = (Light(colours.Palette.At(colours.Shift + colours.Density * way)) + 0.05) / (board + 0.05);
                Assert.That(contrast, Is.GreaterThan(3), $"{picture.Key} at {way:0.00}");
            }
        }

        static double Light((byte R, byte G, byte B) colour) => 0.2126 * Part(colour.R) + 0.7152 * Part(colour.G) + 0.0722 * Part(colour.B);

        static double Part(byte value) => value <= 10 ? value / 255.0 / 12.92 : Math.Pow((value / 255.0 + 0.055) / 1.055, 2.4);
    }

    // The teeth of all three sides point away from 0, and the sides meet.
    [Test]
    public void Snowflake_is_closed_and_its_teeth_point_outwards()
    {
        IReadOnlyList<Copy> sides = LineRule.SidesOfTheSnowflake;
        for (int side = 0; side < 3; side++)
        {
            Assert.That((sides[side].Of(1) - sides[(side + 1) % 3].Of(0)).Magnitude, Is.LessThan(1e-12));
            Assert.That(sides[side].Turn.Magnitude, Is.EqualTo(1).Within(1e-12));
            Assert.That(sides[side].Of(LineRule.SnowflakeTip).Magnitude, Is.GreaterThan(sides[side].Of(0.5).Magnitude));
        }

        Assert.That(sides[0].Of(0).Phase, Is.EqualTo(Math.PI / 2).Within(1e-12), "one corner at the top");
    }

    private static readonly Motif[] Impossible =
    [
        new FamilyMotif(Family.Mandelbrot, Steps: 9),
        new FamilyMotif(Family.Mandelbrot, Steps: 20_001),
        new FamilyMotif(Family.Mandelbrot, C: new Complex(0, 30.1)),
        new NewtonMotif([1]),
        new NewtonMotif([]),
        new NewtonMotif([1, 2, 3, -1, -2, -3]),
        new NewtonMotif([1, new Complex(-30.1, 0)]),
        new NewtonMotif([1, -1], 0.49),
        new NewtonMotif([1, -1], 2),
        new CopiesMotif(Pattern.Dragon, []),
        new CopiesMotif(Pattern.Triangle, [1, 2]),
        new CopiesMotif(Pattern.Dragon, steps: 21),
        new CopiesMotif(Pattern.Dragon, steps: -1),
        new CopiesMotif(Pattern.Dragon, [new(0.5, 0.51)]),
        new CopiesMotif(Pattern.Dragon, [new(0.01, 0.01)]),
        new CopiesMotif(Pattern.Snowflake, [new(0.5, 0.9)]),
        new CopiesMotif(Pattern.Fern, [new(0.9, 0.1)]),
        new CopiesMotif(Pattern.Tree, [0.8, 0.8]),
        new CloudMotif(new(AttractorRule.Clifford, 1, 1, 1, 3.1)),
        new CloudMotif(new(AttractorRule.Clifford, 1, 1, 1, 1), Tone.HitOrNot),
        new BodyMotif(new Mandelbulb(1)),
        new BodyMotif(new Mandelbulb(11)),
        new BodyMotif(new Mandelbulb(8), Steps: 21),
        new BodyMotif(new Mandelbulb(8), Steps: 1),
        new BodyMotif(new JuliaBody(0), Steps: 101),
        new BodyMotif(new JuliaBody(new(5, 0))),
        new BodyMotif(new Mandelbulb(8), knife: 1.31),
        new OwnMotif(""),
        new OwnMotif(new string('z', 101)),
        new OwnMotif("z<script>"),
        new OwnMotif("z;c"),
        new OwnMotif("z^2 + "),
        new OwnMotif("Z"),
        new OwnMotif(" z"),
        new OwnMotif("z²"),
        new OwnMotif("z", A: new Complex(31, 0)),
        new OwnMotif("z", Start: new Complex(0, -31)),
        new OwnMotif("z", Steps: 20_001),
    ];

    [TestCaseSource(nameof(Impossible))]
    public void Numbers_beyond_the_limits_are_impossible(Motif motif) => Assert.That(motif.IsPossible, Is.False);

    [Test]
    public void The_limits_themselves_are_possible()
    {
        Motif[] motifs =
        [
            new FamilyMotif(Family.Mandelbrot, Steps: 10), new FamilyMotif(Family.Mandelbrot, Steps: 20_000), new FamilyMotif(Family.Tricorn, C: new Complex(30, -30)),
            new NewtonMotif([1, -1], 0.5), new NewtonMotif([new Complex(30, -30), -1]), new NewtonMotif([1, 2, 3, -1, -2], 1.9),
            new CopiesMotif(Pattern.Dragon, [0.5 + Polar.At(70, 0.5)]), new CopiesMotif(Pattern.Dragon, steps: 0), new CopiesMotif(Pattern.Dragon, steps: 20),
            new CopiesMotif(Pattern.Snowflake, [new(0.5, -0.5)]), new CopiesMotif(Pattern.Fern, [0.9]), new CopiesMotif(Pattern.Tree, [Math.Sqrt(0.5), Math.Sqrt(0.5)]),
            new CloudMotif(new(AttractorRule.DeJong, 3, -3, 3, -3)), new CloudMotif(null, Tone.Veils),
            new BodyMotif(new Mandelbulb(2), 2, -1.3), new BodyMotif(new Mandelbulb(10), 20, 1.3), new BodyMotif(new JuliaBody(new(4, 4)), 100),
            new OwnMotif(new string('z', 41)), new OwnMotif("z" + new string(' ', 98) + "z", C: new Complex(30, -30)),
        ];
        foreach (Motif motif in motifs)
        {
            Assert.That(motif.IsPossible, $"{motif}");
        }
    }

    // As many copies as fit into an area, and not more: this is what keeps a drawing from never ending.
    [Test]
    public void Drawings_with_possible_copies_come_to_an_end()
    {
        SomeRecipes some = new(new Random(4));
        int count = 0;
        while (count < 300)
        {
            if (some.Next().Motif is not CopiesMotif { Pattern: not Pattern.Fern } motif)
            {
                continue;
            }

            // A picture of a thousand pixels needs at most about a million pieces, whatever the numbers are.
            count++;
            double[] sizes = [.. motif.Copies().Select(copy => copy.Turn.Magnitude)];
            Assert.That(sizes.Sum(size => size * size), Is.LessThanOrEqualTo(1 + 1e-8), $"{motif.Pattern} {motif.Numbers[0]}");
            Assert.That(sizes.Max(), Is.LessThanOrEqualTo(0.95));
        }
    }

    // ---------------------------------------------------------------- another shape

    [Test]
    public void Another_shape_keeps_the_height_of_the_picture()
    {
        Recipe wide = ReadyMade.All[0].Recipe;
        foreach (Shape shape in Shape.All)
        {
            Recipe other = wide.WithShape(shape);
            Assert.That(other.Shape, Is.EqualTo(shape));
            Assert.That(other.Seen.Width / shape.Ratio, Is.EqualTo(wide.Seen.Width / wide.Shape.Ratio).Within(1e-12), shape.Key);
            Assert.That((other.Seen.X, other.Seen.Y), Is.EqualTo((wide.Seen.X, wide.Seen.Y)));
        }
    }

    [Test]
    public void The_way_back_to_the_first_shape_leads_to_the_same_picture()
    {
        foreach (ReadyMade picture in ReadyMade.All)
        {
            Recipe back = Shape.All.Aggregate(picture.Recipe, (recipe, shape) => recipe.WithShape(shape)).WithShape(picture.Recipe.Shape);
            Assert.That(back.IsLike(picture.Recipe), picture.Key);
            Assert.That(back.View is null, Is.EqualTo(picture.Recipe.View is null), $"{picture.Key}: the beginning stays the beginning");
        }
    }

    // Otherwise the link would be corrected when somebody opens it, and show something else.
    [Test]
    public void A_recipe_in_another_shape_can_still_be_reached()
    {
        SomeRecipes some = new(new Random(11));
        for (int i = 0; i < 4000; i++)
        {
            Recipe recipe = some.Next();
            foreach (Shape shape in Shape.All)
            {
                Recipe other = recipe.WithShape(shape);
                Assert.That(other.Motif.Allows(other.Seen, other.Home), $"{i}: {recipe} in {shape.Key}");
                Assert.That(RecipeLink.Read(RecipeLink.Write(other))!.IsExact, $"{i}: {recipe} in {shape.Key}");
            }
        }
    }

    [Test]
    public void Pictures_are_alike_only_if_everything_is()
    {
        Recipe recipe = ReadyMade.All[0].Recipe;
        View view = recipe.View!;

        Assert.That(recipe.IsLike(recipe with { View = view with { Width = view.Width * (1 + 1e-9) } }));
        Assert.That(recipe.IsLike(recipe with { View = view with { Width = view.Width * 1.01 } }), Is.False);
        Assert.That(recipe.IsLike(recipe with { View = view with { X = view.X + view.Width / 100 } }), Is.False);
        Assert.That(recipe.IsLike(recipe with { View = null }), Is.False);
        Assert.That(recipe.IsLike(recipe with { Shape = new(1, 1) }), Is.False);
        Assert.That(recipe.IsLike(recipe with { Colours = recipe.Colours with { Shift = 0.1 } }), Is.False);
    }

    // ---------------------------------------------------------------- what the workbench does with them

    [Test]
    public void Another_number_of_solutions_keeps_a_circle()
    {
        NewtonMotif five = (NewtonMotif)ReadyMade.All.Single(picture => picture.Key == "newton-five").Recipe.Motif;

        Assert.That(new NewtonMotif(NewtonMotif.Evenly(3)).WithCount(5).Solutions, Is.EqualTo(NewtonMotif.Evenly(5)).Using<Complex>(IsSame));
        Assert.That(five.WithCount(2).Solutions, Is.EqualTo(new Complex[] { new(0, 1), new(0, -1) }).Using<Complex>(IsSame));
        Assert.That(new NewtonMotif([1, -1], 1.7).WithCount(4).StepLength, Is.EqualTo(1.7));

        static bool IsSame(Complex a, Complex b) => (a - b).Magnitude < 1e-6;
    }

    [Test]
    public void Solutions_that_the_visitor_has_moved_stay_where_they_are()
    {
        NewtonMotif moved = new([new(-1.2, 0.9), new(0.7, 0.4), new(-0.3, -0.6)]);

        Assert.That(moved.WithCount(2).Solutions, Is.EqualTo(moved.Solutions.Take(2)));
        IReadOnlyList<Complex> more = moved.WithCount(5).Solutions;
        Assert.That(more.Take(3), Is.EqualTo(moved.Solutions));
        Assert.That(from i in Enumerable.Range(0, 5) from j in Enumerable.Range(0, i) select (more[i] - more[j]).Magnitude, Has.All.GreaterThan(0.6), "none on top of another");
        Assert.That(more, Has.All.Matches<Complex>(place => Math.Abs(place.Real) < 1.5 && Math.Abs(place.Imaginary) < 1.5), "all in the picture");
    }

    [Test]
    public void The_ring_is_in_the_middle_until_somebody_drags_it()
    {
        Recipe map = new Recipe(new FamilyMotif(Family.Mandelbrot)) with { View = new View(-0.7, 0.1, 0.5) };

        Assert.That(map.C, Is.EqualTo(new Complex(-0.7, 0.1)));
        Assert.That((map with { Motif = new FamilyMotif(Family.Mandelbrot, C: 0.25) }).C, Is.EqualTo((Complex)0.25));
        Assert.That(new Recipe(new FamilyMotif(Family.Mandelbrot, IsJulia: true)).C, Is.EqualTo(Complex.Zero));
        Assert.That(new Recipe(new BodyMotif(new JuliaBody(-1))).C, Is.EqualTo((Complex)(-1)));
        Assert.That(new Recipe(new BodyMotif(new Mandelbulb(8))).C, Is.Null);
        Assert.That(new Recipe(new NewtonMotif([1, -1])).C, Is.Null);
    }

    [Test]
    public void Swapping_twice_leads_back_to_the_same_c()
    {
        Recipe map = new Recipe(new FamilyMotif(Family.Tricorn, Steps: 50)) with { View = new View(-0.7, 0.1, 0.5) };
        Recipe julia = map.Swapped!;

        Assert.That(julia.Motif, Is.EqualTo(new FamilyMotif(Family.Tricorn, IsJulia: true, new Complex(-0.7, 0.1), Steps: 50)));
        Assert.That(julia.View, Is.Null);
        Assert.That(julia.Colours, Is.EqualTo(map.Colours));
        Assert.That(julia.Swapped!.Motif, Is.EqualTo(new FamilyMotif(Family.Tricorn, IsJulia: false, new Complex(-0.7, 0.1), Steps: 50)));
        Assert.That(new Recipe(new NewtonMotif([1, -1])).Swapped, Is.Null);
    }
}

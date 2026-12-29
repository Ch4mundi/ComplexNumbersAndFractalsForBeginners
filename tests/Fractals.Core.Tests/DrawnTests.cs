using System.Diagnostics;
using System.Numerics;
using Fractals.Core.Drawn;
using Fractals.Core.Recipes;

namespace Fractals.Core.Tests;

public class DrawnTests
{
    private static readonly PictureSize Size = new(600, 360);

    // The dragon curve and one side of the snowflake have been drawn line by line since chapter 4. Here, C# leaves out and shortens a lot. Both have to
    // show the same: every line is there, and nothing else is.
    [TestCase(Pattern.Dragon, 0)]
    [TestCase(Pattern.Dragon, 1)]
    [TestCase(Pattern.Dragon, 7)]
    [TestCase(Pattern.Dragon, 11)]
    [TestCase(Pattern.Snowflake, 0)]
    [TestCase(Pattern.Snowflake, 4)]
    public void Copies_are_the_same_as_line_by_line(Pattern pattern, int steps)
    {
        foreach (double zoom in new[] { 1.0, 4 })
        {
            CopiesMotif motif = new(pattern, steps);
            View view = View.Around(motif.Home, Size);
            view = view with { X = view.X + 0.05, Y = view.Y + 0.11, Width = view.Width / zoom };
            LineRule rule = pattern == Pattern.Dragon ? LineRule.Dragon(motif.Numbers[0]) : LineRule.Snowflake(motif.Numbers[0]);
            Complex[][] sides = [.. motif.Beginning().Select(side => rule.Draw(steps).Select(side.Of).ToArray())];

            int[] pixels = Draw(motif, view);
            bool[] near = new bool[pixels.Length];
            foreach (Complex[] side in sides)
            {
                for (int i = 1; i < side.Length; i++)
                {
                    int parts = (int)Math.Ceiling((side[i] - side[i - 1]).Magnitude / view.PixelStep(Size) * 2) + 1;
                    for (int part = 0; part <= parts; part++)
                    {
                        Complex place = side[i - 1] + (double)part / parts * (side[i] - side[i - 1]);
                        (double column, double row) = PixelOf(place, view);
                        if (column >= 1 && row >= 1 && column < Size.Width - 1 && row < Size.Height - 1)
                        {
                            Assert.That(IsDrawnNear(pixels, column, row), $"{pattern}, {steps} steps, {zoom} times: nothing at {place}");
                        }

                        Mark(near, column, row, 2);
                    }
                }
            }

            Assert.That(pixels.Zip(near).Count(pixel => pixel.First != 0 && !pixel.Second), Is.Zero, $"{pattern}, {steps} steps, {zoom} times: something where nothing should be");
        }
    }

    // The way through the picture decides about the colour: the first line has the first one, and the last line the last one.
    [Test]
    public void Colours_follow_the_way_through_the_copies()
    {
        const int Steps = 6;
        CopiesMotif motif = new(Pattern.Dragon, Steps);
        Colouring colours = new(Palette.Chalk, Density: 0.45, Shift: 0.05); // brighter and brighter
        View view = View.Around(motif.Home, Size);
        int[] pixels = Draw(motif, view, colours);
        Complex[] places = LineRule.Dragon(motif.Numbers[0]).Draw(Steps);

        // Only lines whose middle does not lie on another line.
        Complex[] middles = [.. places.Skip(1).Zip(places, (to, from) => (from + to) / 2)];
        for (int i = 0; i < middles.Length; i++)
        {
            (double column, double row) = PixelOf(middles[i], view);
            byte expected = colours.At((i + 0.5) / middles.Length).Red;
            Assert.That((byte)pixels[(int)row * Size.Width + (int)column], Is.EqualTo(expected).Within(4), $"line {i}");
        }
    }

    // A point that jumps by lot lands everywhere in the picture and never beside it, however far the view has been enlarged. So nothing that can be seen
    // may be left out, and nothing may be there that does not belong to it.
    [TestCase(Pattern.Dragon)]
    [TestCase(Pattern.Snowflake)]
    [TestCase(Pattern.Triangle)]
    [TestCase(Pattern.Fern)]
    public void Nothing_that_can_be_seen_is_left_out(Pattern pattern)
    {
        Random random = new(5);
        foreach (CopiesMotif motif in new[] { new CopiesMotif(pattern), Changed(pattern) })
        {
            Copy[] copies = [.. motif.Copies()];
            Copy[] beginning = [.. motif.Beginning()];
            foreach (double zoom in new[] { 1, 30, 1e4, 1e9 })
            {
                // A place deep inside, and everything in the copy around it.
                Complex[] places = new Complex[60_000];
                new Jumps(places.Length, [.. copies.Select(copy => copy.Turn.Magnitude + copy.Mirrored.Magnitude)], random).Follow(copies, copies[0].Shift, places);
                double width = View.Around(motif.Home, Size).Width / zoom;
                Copy around = beginning[random.Next(beginning.Length)];
                while ((around.Turn.Magnitude + around.Mirrored.Magnitude) * (motif.Home.YMax - motif.Home.YMin) > 2 * width)
                {
                    Copy inner = copies[random.Next(copies.Length)];
                    around = new Copy(
                        around.Turn * inner.Turn + around.Mirrored * Complex.Conjugate(inner.Mirrored), around.Of(inner.Shift),
                        around.Turn * inner.Mirrored + around.Mirrored * Complex.Conjugate(inner.Turn));
                }

                Complex middle = around.Of(places[^1]);
                View view = new(middle.Real, middle.Imaginary, width);
                int[] pixels = Draw(motif, view);
                int seen = 0;
                foreach (Complex place in places.Skip(100).Select(around.Of))
                {
                    (double column, double row) = PixelOf(place, view);
                    if (column >= 2 && row >= 2 && column < Size.Width - 2 && row < Size.Height - 2)
                    {
                        seen++;
                        Assert.That(IsDrawnNear(pixels, column, row), $"{motif.Pattern}, {motif.Numbers[0]}, {zoom} times: nothing at {place}");
                    }
                }

                Assert.That(seen, Is.GreaterThan(500), $"{motif.Pattern}, {zoom} times");
            }
        }
    }

    [TestCase(Pattern.Dragon)]
    [TestCase(Pattern.Snowflake)]
    [TestCase(Pattern.Triangle)]
    [TestCase(Pattern.Fern)]
    [TestCase(Pattern.Tree)]
    public void Nothing_is_drawn_where_no_copy_is(Pattern pattern)
    {
        foreach (CopiesMotif motif in new[] { new CopiesMotif(pattern), Changed(pattern) })
        {
            View view = View.Around(motif.Home, Size);
            int[] pixels = Draw(motif, view);
            bool[] near = new bool[pixels.Length];
            if (pattern == Pattern.Tree)
            {
                foreach (Arrow branch in Branches.Grow(CopiesMotif.Trunk, [.. motif.Numbers], 0.002))
                {
                    double thickness = 0.03 * branch.Direction.Magnitude / view.PixelStep(Size);
                    for (double share = 0; share <= 1; share += 0.002)
                    {
                        (double column, double row) = PixelOf(branch.Start + share * branch.Direction, view);
                        Mark(near, column, row, 3 + (int)thickness);
                    }
                }
            }
            else
            {
                Copy[] copies = [.. motif.Copies()];
                Complex[] places = new Complex[3_000_000];
                new Jumps(places.Length, [.. copies.Select(copy => Math.Max(0.02, Math.Pow(copy.Turn.Magnitude + copy.Mirrored.Magnitude, 2)))], new Random(2))
                    .Follow(copies, copies[0].Shift, places);
                foreach (Copy side in motif.Beginning())
                {
                    foreach (Complex place in places.Skip(100))
                    {
                        (double column, double row) = PixelOf(side.Of(place), view);
                        Mark(near, column, row, 2);
                    }
                }
            }

            int wrong = pixels.Zip(near).Count(pixel => pixel.First != 0 && !pixel.Second), all = pixels.Count(pixel => pixel != 0);
            Assert.That(all, Is.GreaterThan(1000), $"{pattern}, {motif.Numbers[0]}");
            Assert.That(wrong, Is.LessThanOrEqualTo(all / 200), $"{pattern}, {motif.Numbers[0]}: {wrong} of {all}"); // the jumps have not landed everywhere
        }
    }

    // Whatever the visitor does, the work for one picture has an end. The browser needs about a third of a millisecond for each portion.
    [Test]
    public void Every_picture_of_copies_is_soon_finished()
    {
        SomeRecipes some = new(new Random(8));
        List<Recipe> recipes = [.. ReadyMade.Of(Kind.Copies).Select(picture => picture.Recipe)];
        while (recipes.Count < 400)
        {
            if (some.Next() is { Motif: CopiesMotif } recipe)
            {
                recipes.Add(recipe);
            }
        }

        foreach (Recipe recipe in recipes)
        {
            DrawnPicture picture = DrawnPicture.Of(recipe.Motif, recipe.SeenIn(Size), Size);
            int portions = 1, portionsToSee = 0;
            while (picture.GoOn())
            {
                portions++;
                portionsToSee += picture.CanBeSeen ? 0 : 1;
                Assert.That(portions, Is.LessThan(20_000), RecipeLink.Write(recipe));
            }

            Assert.That(picture.CanBeSeen, RecipeLink.Write(recipe));
            Assert.That(portionsToSee, Is.LessThan(3_000), RecipeLink.Write(recipe));
        }
    }

    // While somebody zooms, the first thing to see is a coarse picture. It shows the same part of the plane.
    [Test]
    public void The_coarse_picture_lies_at_the_same_place()
    {
        CopiesMotif motif = new(Pattern.Fern);
        View view = View.Around(motif.Home, Size);
        DrawnPicture picture = DrawnPicture.Of(motif, view, Size);
        while (!picture.CanBeSeen)
        {
            picture.GoOn();
        }

        int[] coarse = new int[Size.Width * Size.Height], fine = Draw(motif, view);
        PictureSize size = picture.Develop(motif.UsualColours, coarse);
        Assert.That(size, Is.EqualTo(new PictureSize(Size.Width / 4, Size.Height / 4)));
        Assert.That(picture.Progress, Is.EqualTo(1));
        for (int i = 0; i < fine.Length; i++)
        {
            if (fine[i] != 0)
            {
                Assert.That(IsDrawnNear(coarse, (i % Size.Width + 0.5) / 4, (i / Size.Width + 0.5) / 4, size.Width), $"pixel {i % Size.Width}, {i / Size.Width}");
            }
        }
    }

    // Far inside, the whole picture is a tiny part of the way. Without colours of their own, all copies would look like one area.
    [TestCase(Pattern.Dragon)]
    [TestCase(Pattern.Snowflake)]
    [TestCase(Pattern.Triangle)]
    public void Copies_can_be_told_apart_far_inside(Pattern pattern)
    {
        CopiesMotif motif = new(pattern);
        Copy[] copies = [.. motif.Copies()];
        Complex[] places = new Complex[2000];
        new Jumps(places.Length, [.. copies.Select(_ => 1.0)], new Random(3)).Follow(copies, copies[0].Shift, places);
        double home = View.Around(motif.Home, Size).Width;
        foreach (double zoom in new[] { 1, 3, 10, 100, 1e6, 1e9 })
        {
            List<double> spreads = [];
            foreach (Complex place in places.Where((_, i) => i % 200 == 199).Select(motif.Beginning()[0].Of))
            {
                double[] brightness = [.. Draw(motif, new View(place.Real, place.Imaginary, home / zoom), new Colouring(Palette.Chalk, 0.5, 0))
                    .Where(pixel => pixel != 0).Select(pixel => (double)(pixel & 255))];
                double mean = brightness.Average();
                spreads.Add(Math.Sqrt(brightness.Average(value => Math.Pow(value - mean, 2))));
            }

            Assert.That(spreads.Average(), Is.GreaterThan(18), $"{pattern}, {zoom} times");
        }
    }

    // The lowest piece of the stem is the whole fern, squashed to a line. Whoever goes far into it would wait forever if all of its copies were drawn there.
    [Test]
    public void The_stem_of_the_fern_takes_no_longer_than_the_rest()
    {
        foreach (double zoom in new[] { 1e3, 1e6, 1e9 })
        {
            CopiesPicture picture = new(new CopiesMotif(Pattern.Fern), new View(0, 0.8, 18 / zoom), Size);
            int portions = 0;
            while (picture.GoOn())
            {
                Assert.That(++portions, Is.LessThan(100), $"{zoom} times");
            }

            int[] pixels = new int[Size.Width * Size.Height];
            picture.Develop(new Colouring(Palette.Chalk), pixels);
            Assert.That(Enumerable.Range(0, Size.Height).All(row => pixels[row * Size.Width + Size.Width / 2] != 0 || pixels[row * Size.Width + Size.Width / 2 - 1] != 0));
        }
    }

    [Test]
    public void Rings_stay_where_the_picture_has_an_end()
    {
        Random random = new(4);
        foreach (Pattern pattern in Enum.GetValues<Pattern>())
        {
            CopiesMotif motif = new(pattern);
            for (int i = 0; i < 2000 && motif.Rings().Count > 0; i++)
            {
                int ring = random.Next(motif.Rings().Count);
                Complex wanted = new(6 * random.NextDouble() - 3, 6 * random.NextDouble() - 3);
                Complex place = motif.Allowed(ring, wanted);
                CopiesMotif moved = motif.WithRing(ring, place);

                Assert.That(motif.Allows(ring, place), $"{pattern}, {wanted}");
                Assert.That(moved.IsPossible, $"{pattern}, {wanted} -> {place}");
                Assert.That((moved.Rings()[ring] - place).Magnitude, Is.LessThan(1e-12), $"{pattern}, {wanted}");
                Assert.That(motif.Allows(ring, wanted) ? wanted : place, Is.EqualTo(place), "an allowed place stays as it is");
                if (pattern != Pattern.Triangle)
                {
                    // The corners of a triangle can be anywhere, only not out of reach.
                    Assert.That(motif.WithRing(ring, wanted).IsPossible, Is.EqualTo(motif.Allows(ring, wanted)), $"{pattern}, {wanted}");
                }

                for (int near = 0; near < 5; near++)
                {
                    // No allowed place is clearly closer to the wish: a ring moves in steps of 0.01.
                    Complex other = motif.Allowed(ring, place + 0.05 * new Complex(random.NextDouble() - 0.5, random.NextDouble() - 0.5));
                    Assert.That((other - wanted).Magnitude, Is.GreaterThan((place - wanted).Magnitude - 0.01), $"{pattern}, {wanted}");
                }

                motif = random.Next(4) == 0 ? new CopiesMotif(pattern) : moved; // the branches of a tree limit each other
            }
        }
    }

    [Test]
    public void A_cloud_counts_what_the_jumping_point_hits()
    {
        Attractor attractor = CloudMotif.UsualAttractor(AttractorRule.DeJong);
        CloudMotif motif = new(attractor);
        View view = View.Around(motif.Home, Size);
        CloudPicture picture = new(motif, view, Size);
        while (picture.GoOn())
        {
        }

        HitMap expected = new(view, Size);
        attractor.Jump(attractor.Arrive(Attractor.Start), (int)picture.Count, expected);
        int[] pixels = new int[Size.Width * Size.Height], byHand = new int[pixels.Length];
        Colouring colours = new(Palette.Lagoon, 1, 0);
        Assert.That(picture.Develop(colours, pixels), Is.EqualTo(Size));
        Exposure.Develop(expected, Palette.Lagoon.ForACloud, Tone.Veils, byHand);
        Assert.That(picture.Count, Is.GreaterThan(100L * pixels.Length));
        Assert.That(pixels, Is.EqualTo(byHand));
    }

    // Otherwise the visitor would wait for the same picture again after each click on "Veils" or "Glow".
    [Test]
    public void Another_brightness_needs_no_new_counting([Values] bool isBuddhabrot)
    {
        Attractor? attractor = isBuddhabrot ? null : CloudMotif.UsualAttractor(AttractorRule.Clifford);
        View view = View.Around(new CloudMotif(attractor).Home, Size);
        CloudPicture veils = new(new CloudMotif(attractor, Tone.Veils), view, Size);
        for (int i = 0; i < 20; i++)
        {
            veils.GoOn();
        }

        CloudPicture glow = new(new CloudMotif(attractor, Tone.Glow), view, Size, veils);
        Assert.That(glow.Count, Is.EqualTo(veils.Count));
        Assert.That(glow.CanBeSeen);
        Assert.That(Developed(glow), Is.Not.EqualTo(Developed(veils)));

        CloudPicture elsewhere = new(new CloudMotif(attractor, Tone.Glow), view with { Width = view.Width / 2 }, Size, veils);
        Assert.That(elsewhere.Count, Is.Zero);

        static int[] Developed(CloudPicture picture)
        {
            int[] pixels = new int[Size.Width * Size.Height];
            picture.Develop(new Colouring(Palette.Lagoon, 1, 0), pixels);
            return pixels;
        }
    }

    // The rule of the cloud is known, but no picture has been drawn with it yet: a slider would only bring sand.
    [Test]
    public void Few_hits_make_a_small_picture_and_not_sand()
    {
        CloudMotif motif = new(CloudMotif.UsualAttractor(AttractorRule.Clifford));
        CloudPicture picture = new(motif, View.Around(motif.Home, Size), Size);
        picture.GoOn();
        Assert.That(picture.CanBeSeen);
        Assert.That(picture.IsBetterThanAnOldOne, Is.False);

        int[] pixels = new int[Size.Width * Size.Height];
        List<int> widths = [];
        do
        {
            widths.Add(picture.Develop(motif.UsualColours, pixels).Width);
        }
        while (picture.GoOn() && widths[^1] < Size.Width);

        Assert.That(widths.Distinct(), Is.EqualTo(new[] { 150, 300, 600 }));
        Assert.That(picture.IsBetterThanAnOldOne);
    }

    [Test]
    public void Merged_pixels_have_all_hits()
    {
        HitMap map = new(new View(0, 0, 2), new PictureSize(10, 7));
        Random random = new(6);
        for (int i = 0; i < 5000; i++)
        {
            map.Hit(2 * random.NextDouble() - 1, 2 * random.NextDouble() - 1);
        }

        HitMap merged = map.Merged(4);
        Assert.That(merged.Size, Is.EqualTo(new PictureSize(3, 2)));
        Assert.That(merged.Hits, Is.EqualTo(map.Hits));
        Assert.That(merged.Counts.ToArray().Sum(), Is.EqualTo(map.Hits));
        Assert.That(merged.Counts[0], Is.EqualTo((from row in Enumerable.Range(0, 4) from column in Enumerable.Range(0, 4) select map.Counts[10 * row + column]).Sum()));
        Assert.That(map.Merged(1), Is.SameAs(map));
    }

    // In chapter 9 the picture lies within the square of the lots. Here it can be wider, and the edge of the square would be a dark border.
    [Test]
    public void The_glow_around_the_Buddhabrot_has_no_edge()
    {
        PictureSize size = new(200, 60);
        Buddhabrot wide = new(new View(0, 0, 8), size, new Random(3));
        wide.Draw(3_000_000);
        long Sum(double from, double to) => Enumerable.Range(0, size.Width * size.Height)
            .Where(i => (i % size.Width + 0.5) * 8 / size.Width - 4 is var x && x > from && x < to).Sum(i => (long)wide.Maps[0].Counts[i]);

        double inside = Sum(1.9, 2.2), outside = Sum(2.3, 2.6), far = Sum(3.6, 3.9);
        Assert.That(outside, Is.GreaterThan(0.6 * inside));
        Assert.That(far, Is.GreaterThan(0.6 * outside));
    }

    [Test]
    public void Brighter_and_foggier_clouds()
    {
        CloudMotif motif = new(CloudMotif.UsualAttractor(AttractorRule.Clifford));
        CloudPicture picture = new(motif, View.Around(motif.Home, Size), Size);
        for (int i = 0; i < 1000; i++)
        {
            picture.GoOn();
        }

        double usual = Light(1, 0);
        Assert.That(Light(1.5, 0), Is.GreaterThan(1.1 * usual));
        Assert.That(Light(1, -0.2), Is.LessThan(0.9 * usual));
        Assert.That(Light(1, 0.2), Is.GreaterThan(1.1 * usual));

        double Light(double strength, double fog)
        {
            int[] pixels = new int[Size.Width * Size.Height];
            PictureSize size = picture.Develop(new Colouring(Palette.Chalk, strength, fog), pixels);
            return pixels.Take(size.Width * size.Height).Average(pixel => pixel & 255);
        }
    }

    // Everything that the workbench can show, in the time that a visitor waits. The clouds stop by themselves, too.
    [Test]
    public void Every_cloud_comes_to_an_end()
    {
        PictureSize small = new(60, 36);
        SomeRecipes some = new(new Random(12));
        List<Recipe> recipes = [.. ReadyMade.Of(Kind.Clouds).Select(picture => picture.Recipe)];
        while (recipes.Count < 60)
        {
            if (some.Next() is { Motif: CloudMotif } recipe)
            {
                recipes.Add(recipe);
            }
        }

        foreach (Recipe recipe in recipes)
        {
            CloudPicture picture = (CloudPicture)DrawnPicture.Of(recipe.Motif, recipe.SeenIn(small), small);
            Stopwatch time = Stopwatch.StartNew();
            while (picture.GoOn())
            {
                Assert.That(time.Elapsed.TotalSeconds, Is.LessThan(20), RecipeLink.Write(recipe));
            }

            Assert.That(picture.Develop(recipe.Colours, new int[small.Width * small.Height]).Width, Is.LessThanOrEqualTo(small.Width));
        }
    }

    [Test]
    public void Four_pixels_become_one()
    {
        const int White = -1, Nothing = 0;
        int red = 255 | 255 << 24, dark = 40 | 30 << 8 | 20 << 16 | 255 << 24;
        int[] fine =
        [
            White, White, red, Nothing, dark, dark, Nothing, Nothing,
            White, White, Nothing, Nothing, dark, dark + 1, Nothing, Nothing,
            White, 255 << 24, red, red, Nothing, White, dark, Nothing,
            255 << 24, White, White, White, White, White, dark, dark,
        ];
        var pixels = new int[8];
        Averages.Halve(fine, 8, pixels);

        Assert.That(ColourOf(pixels[0]), Is.EqualTo((255, 255, 255, 255)));
        Assert.That(ColourOf(pixels[1]), Is.EqualTo((255, 0, 0, 63)), "the colour is that of the one pixel, and not darker");
        Assert.That(ColourOf(pixels[2]), Is.EqualTo((40, 30, 20, 255)));
        Assert.That(pixels[3], Is.EqualTo(Nothing));
        Assert.That(ColourOf(pixels[4]), Is.EqualTo((186, 186, 186, 255)), "half of the light, which is not half of the number");
        Assert.That(ColourOf(pixels[5]), Is.EqualTo((255, 186, 186, 255)));
        Assert.That(ColourOf(pixels[6]), Is.EqualTo((255, 255, 255, 191)));
        Assert.That(ColourOf(pixels[7]), Is.EqualTo((40, 30, 20, 191)));

        static (int, int, int, int) ColourOf(int pixel) => (pixel & 255, pixel >> 8 & 255, pixel >> 16 & 255, pixel >> 24 & 255);
    }

    // In a large file, one pixel would be too thin for a line. It gets thicker row by row, in portions, so a mistake could spare some rows or a direction.
    [Test]
    public void Lines_are_equally_thick_everywhere()
    {
        PictureSize size = new(3840, 2304);
        CopiesMotif motif = new(Pattern.Snowflake);
        DrawnPicture picture = DrawnPicture.Of(motif, new Recipe(motif).SeenIn(size), size);
        while (picture.GoOn())
        {
        }

        var pixels = new int[size.Width * size.Height];
        picture.Develop(motif.UsualColours, pixels);
        (int upper, int lower, int beginnings, int tops) = (0, 0, 0, 0);
        for (int i = size.Width + 1; i < pixels.Length; i++)
        {
            if (pixels[i] != 0)
            {
                (upper, lower) = i < pixels.Length / 2 ? (upper + 1, lower) : (upper, lower + 1);
                beginnings += pixels[i - 1] == 0 ? 1 : 0;
                tops += pixels[i - size.Width] == 0 ? 1 : 0;
            }
        }

        Assert.That((double)upper / lower, Is.EqualTo(1).Within(0.02), "the snowflake looks the same upside down");
        Assert.That((double)beginnings / tops, Is.EqualTo(1).Within(0.1), "from left to right as from top to bottom");
        Assert.That((double)(upper + lower) / tops, Is.GreaterThan(8), "and much thicker than one pixel");
    }

    [Test]
    public void Rows_are_coloured_like_the_whole_picture()
    {
        CopiesMotif motif = new(Pattern.Tree);
        CopiesPicture picture = new(motif, View.Around(motif.Home, Size), Size);
        while (picture.GoOn())
        {
        }

        int[] all = new int[Size.Width * Size.Height], rows = new int[7 * Size.Width];
        foreach (Palette palette in new[] { Palette.Embers, Palette.Lagoon })
        {
            picture.Develop(new Colouring(palette), all);
            picture.Develop(new Colouring(palette)).Rows(101, rows);
            Assert.That(rows, Is.EqualTo(all.Skip(101 * Size.Width).Take(rows.Length)).And.Some.Not.Zero, palette.Key);
        }
    }

    // The visitor sees it as a bar. It must not go back, stand still or be full too early.
    [Test]
    public void The_share_of_the_work_grows_evenly()
    {
        foreach (ReadyMade picture in ReadyMade.All.Where(picture => DrawnPicture.IsFor(picture.Recipe.Motif)))
        {
            PictureSize size = picture.Recipe.Motif is CloudMotif ? new(300, 180) : new(4096, 2458);
            DrawnPicture drawn = DrawnPicture.Of(picture.Recipe.Motif, picture.Recipe.SeenIn(size), size);
            List<double> shares = [drawn.Share];
            while (drawn.GoOn())
            {
                shares.Add(drawn.Share);
            }

            Assert.That(shares, Is.Ordered, picture.Key);
            Assert.That(shares[0], Is.Zero, picture.Key);
            Assert.That(shares[^1], Is.LessThanOrEqualTo(1), picture.Key);
            Assert.That(drawn.Share, Is.GreaterThan(0.95), picture.Key);
            if (picture.Recipe.Motif is CloudMotif)
            {
                Assert.That(shares[shares.Count / 2], Is.EqualTo(0.5).Within(0.15), $"{picture.Key} in the middle");
            }
        }
    }

    // The picture before has the same copies or the same cloud, so nothing has to be prepared again. It must not matter.
    [Test]
    public void It_does_not_matter_what_was_drawn_before()
    {
        foreach (Pattern pattern in Enum.GetValues<Pattern>())
        {
            CopiesMotif motif = new(pattern);
            View view = View.Around(motif.Home, Size) with { Width = 0.7 };
            DrawnPicture before = DrawnPicture.Of(motif, View.Around(motif.Home, Size), Size), other = DrawnPicture.Of(Changed(pattern), view, Size);
            Assert.That(Draw(DrawnPicture.Of(motif, view, Size, before), motif.UsualColours), Is.EqualTo(Draw(motif, view)), $"{pattern}, the same");
            Assert.That(Draw(DrawnPicture.Of(motif, view, Size, other), motif.UsualColours), Is.EqualTo(Draw(motif, view)), $"{pattern}, another one");
        }
    }

    private static CopiesMotif Changed(Pattern pattern) => new(pattern, pattern switch
    {
        Pattern.Dragon => [new(0.6, 0.3)],
        Pattern.Snowflake => [new(0.4, 0.42)],
        Pattern.Triangle => [new(-1.1, 0.2), new(0.3, 1.5), new(0.9, -0.1)],
        Pattern.Fern => [new(0.8, 0.1)],
        _ => [Polar.At(60, 0.7), Polar.At(-20, 0.5)],
    });

    private static int[] Draw(CopiesMotif motif, View view, Colouring? colours = null) => Draw(DrawnPicture.Of(motif, view, Size), colours ?? motif.UsualColours);

    private static int[] Draw(DrawnPicture picture, Colouring colours)
    {
        int portions = 0;
        while (picture.GoOn())
        {
            Assert.That(++portions, Is.LessThan(20_000), "it never ends");
        }

        int[] pixels = new int[Size.Width * Size.Height];
        Assert.That(picture.Develop(colours, pixels), Is.EqualTo(Size));
        return pixels;
    }

    private static (double Column, double Row) PixelOf(Complex place, View view)
    {
        double step = view.PixelStep(Size);
        return ((place.Real - view.X.High) / step + Size.Width / 2.0, (view.Y.High - place.Imaginary) / step + Size.Height / 2.0);
    }

    // The pixel itself or one beside it.
    private static bool IsDrawnNear(int[] pixels, double column, double row, int width = 0)
    {
        width = width == 0 ? Size.Width : width;
        for (int down = -1; down <= 1; down++)
        {
            for (int right = -1; right <= 1; right++)
            {
                int i = ((int)row + down) * width + (int)column + right;
                if (i >= 0 && i < pixels.Length && pixels[i] != 0)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static void Mark(bool[] near, double column, double row, int around)
    {
        for (int y = (int)Math.Max(0, row - around); y <= Math.Min(Size.Height - 1, row + around); y++)
        {
            for (int x = (int)Math.Max(0, column - around); x <= Math.Min(Size.Width - 1, column + around); x++)
            {
                near[y * Size.Width + x] = true;
            }
        }
    }
}

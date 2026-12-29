using System.Numerics;

namespace Fractals.Core.Recipes;

/// <summary>Draws recipes by lot, and lets only those pass in which there is something to see.</summary>
/// <param name="random">Where the chance comes from.</param>
public sealed class Surprise(Random random)
{
    // Most kinds need fewer than three draws.
    private const int Patience = 40;

    // Enough to know what a picture is like. A ray takes much longer than a point.
    private const int Points = 540;
    private const int Rays = 135;

    /// <summary>A picture of this kind that nobody has seen before.</summary>
    /// <param name="kind">What it is to be.</param>
    /// <param name="shape">The shape of the picture.</param>
    public Recipe Draw(Kind kind, Shape shape)
    {
        for (int i = 0; i < Patience; i++)
        {
            if (Try(kind, shape) is { } recipe)
            {
                return recipe;
            }
        }

        ReadyMade[] known = [.. ReadyMade.Of(kind)];
        return known[random.Next(known.Length)].Recipe with { Shape = shape };
    }

    /// <summary>Draws once. Null if there is too little to see.</summary>
    public Recipe? Try(Kind kind, Shape shape) => kind switch
    {
        Kind.Mandelbrot => TryFamily(shape),
        Kind.Newton => TryNewton(shape),
        Kind.Copies => TryCopies(shape),
        Kind.Clouds => TryCloud(shape),
        Kind.Space => TryBody(shape),
        _ => TryOwn(shape),
    };

    private Recipe? TryFamily(Shape shape)
    {
        Family family = random.Next(20) switch
        {
            < 9 => Family.Mandelbrot,
            < 14 => Family.WithPower(random.Next(3, Family.HighestPower + 1)),
            < 17 => Family.BurningShip,
            _ => Family.Tricorn,
        };

        // Everything happens at the edge, on the map as well as for the c of a Julia picture.
        if (Edge(family.MapArea, c => Escape.Count(family, 0, c, 500) == 500) is not { } edge)
        {
            return null;
        }

        bool isJulia = random.Next(5) < 2;
        FamilyMotif motif = isJulia ? new(family, IsJulia: true, Rounded(edge + Somewhere(0.02), 4)) : new(family);
        Recipe recipe = new(motif, SomeColours(0.15, 0.45), shape);
        View home = recipe.Home;
        recipe = recipe with
        {
            View = isJulia
                ? home with { Width = home.Width / Between(1, 1.6) }
                : Around(edge, home.Width / Math.Pow(10, Between(0.7, family == Family.Mandelbrot ? 5 : 3.5)), home),
        };

        int limit = recipe.Seen.StepLimit + (isJulia ? 700 : 0);
        return IsWorthALook(recipe, point => Escape.Smooth(family, isJulia ? point : 0, isJulia ? motif.C!.Value : point, limit)) ? recipe : null;
    }

    /// <summary>
    /// True if the picture is not mostly black, not only a few areas, no sand in which every pixel has another colour, and on the map no pattern of
    /// parallel stripes, as there is along the smooth edges of the Tricorn.
    /// </summary>
    /// <param name="recipe">The picture.</param>
    /// <param name="steps">The steps with decimals until the path of a point has fled, or null if it stays.</param>
    private static bool IsWorthALook(Recipe recipe, Func<Complex, double?> steps)
    {
        const double PixelsInARow = 1000, Clear = 0.15; // two colours so far apart in a palette are clearly different
        PictureSize size = SizeFor(recipe.Shape, Points);
        double pixel = recipe.Seen.Width / PixelsInARow;
        double?[] seen = Look(recipe, size, steps);
        int fled = seen.Count(value => value is not null);
        if (fled < 0.4 * seen.Length || seen.OfType<double>().Select(value => (int)value).Distinct().Count() < 12)
        {
            return false;
        }

        double?[] beside = Look(recipe, size, point => steps(point + pixel));
        int rough = seen.Zip(beside, (here, there) => here is not null && !(Math.Abs(Place(there) - Place(here)) < Clear)).Count(isRough => isRough);
        return rough <= 0.6 * fled
            && (recipe.Motif is FamilyMotif { IsJulia: true } or OwnMotif { IsJulia: true } || Bends(seen, size.Width) >= 0.1);

        double Place(double? value) => value is { } known ? Math.Sqrt(Math.Max(0, known + 2)) * recipe.Colours.Density : double.NaN;
    }

    /// <summary>How often, along the rows, the numbers stop growing and begin to shrink, or the other way round: 0 for stripes, about 0.6 for sand.</summary>
    private static double Bends(double?[] values, int width)
    {
        (int bends, int all) = (0, 0);
        for (int i = 2; i < values.Length; i++)
        {
            if (i % width >= 2 && values[i - 1] - values[i - 2] is { } before && values[i] - values[i - 1] is { } after)
            {
                (bends, all) = (bends + (before * after < 0 ? 1 : 0), all + 1);
            }
        }

        return (double)bends / Math.Max(1, all);
    }

    private Recipe? TryOwn(Shape shape)
    {
        string formula = SomeFormula();
        Complex? a = formula.Contains('a') ? Rounded(Somewhere(1.5), 2) : null;
        OwnMotif motif = new(formula, A: a);
        View home = new Recipe(motif, motif.UsualColours, shape).Home;
        if (Edge(motif.Home, c => motif.Flee(c, 300) is null) is not { } edge)
        {
            return null;
        }

        bool isJulia = random.Next(2) == 0;
        motif = isJulia ? motif with { IsJulia = true, C = Rounded(edge + Somewhere(0.05), 3) } : motif;
        Recipe recipe = new(motif, SomeColours(0.2, 0.5), shape, isJulia
            ? home with { Width = home.Width * Between(0.45, 1) }
            : Around(edge, home.Width / Math.Pow(10, Between(0.2, 2)), home));

        // A formula takes longer than z² + c, and for a look so many steps are enough.
        return IsWorthALook(recipe, point => motif.Flee(point, 250)?.Smooth) ? recipe : null;
    }

    /// <summary>A formula from one of a few patterns. Each of them has been looked at, and most of its pictures are worth it.</summary>
    private string SomeFormula()
    {
        string function = One("sin", "cos", "sinh", "cosh"), power = One("2", "3", "4");
        return random.Next(9) switch
        {
            0 => $"c*{function}(z)",
            1 => $"z^{power} + c*{function}(z)",
            2 => $"{function}(z^{power}) + c",
            3 => $"z^{power} + c/z^{One("2", "3")}",
            4 => $"z^{power} + a*z + c",
            5 => $"z^2*{function}(z) + c",
            6 => $"conj(z)^{power} + a*z^2 + c",
            7 => $"c*z*(a - z^{One("1", "2")})".Replace("z^1", "z"),
            _ => $"(z^{power} + c)/(z + a)",
        };

        string One(params string[] all) => all[random.Next(all.Length)];
    }

    private Recipe? TryNewton(Shape shape)
    {
        int count = random.Next(3, NewtonMotif.MostSolutions + 1);
        double turn = Between(0, 360);
        Complex[] solutions = random.Next(2) == 0
            ? [.. Enumerable.Range(0, count).Select(i => Rounded(Polar.At(turn + 360.0 * i / count), 4))]
            : [.. Enumerable.Range(0, count).Select(_ => Rounded(Polar.At(Between(0, 360), 1.4 * Math.Sqrt(random.NextDouble())), 2))];
        if (solutions.Any(one => solutions.Count(other => (one - other).Magnitude < 0.4) > 1))
        {
            return null; // two that lie so close look like one
        }

        double step = random.Next(2) == 0 ? 1 : Math.Round(Between(0.6, NewtonMotif.LongestStep), 2);

        // Every step leaves so much of the distance. The more steps it takes, the more slowly the colours may become dark.
        double left = Math.Abs(1 - step), usual = left < 0.05 ? 4 : Math.Log(Newton.Near) / Math.Log(left);
        Colouring colours = new(random.Next(3) == 0 ? Palette.Classic : SomePalette(), Math.Round(Math.Min(0.13, Between(0.3, 0.4) / Math.Sqrt(usual + 2)), 3), Shift: -0.1);
        Recipe recipe = new(new NewtonMotif(solutions, step), colours, shape);
        if (random.Next(2) == 0 && Edge(recipe.Motif.Home, point => Newton.FindWith(step, point, 200, solutions)?.Solution == 0) is { } edge)
        {
            recipe = recipe with { View = Around(edge, recipe.Home.Width / Math.Pow(10, Between(0, 1.5)), recipe.Home) };
        }

        // Not nearly everything in one colour, and more than a bare line between two of them.
        PictureSize size = SizeFor(shape, Points);
        int?[] found = Look(recipe, size, point => Newton.FindWith(step, point, 200, solutions)?.Solution);
        int borders = found.Where((solution, i) => i % size.Width > 0 && solution != found[i - 1]).Count();
        return found.GroupBy(solution => solution).All(group => group.Count() <= 0.65 * found.Length) && borders >= 0.08 * found.Length ? recipe : null;
    }

    private Recipe? TryCopies(Shape shape)
    {
        Pattern pattern = (Pattern)random.Next(5);
        CopiesMotif motif = new(pattern, pattern switch
        {
            Pattern.Dragon => [Rounded(0.5 + Polar.At(Between(25, 155), Between(0.35, 0.5)), 2)],
            Pattern.Snowflake => [Rounded(new Complex(Between(0.25, 0.75), Between(0.15, 0.5) * (random.Next(3) == 0 ? -1 : 1)), 2)],
            Pattern.Triangle => [.. CopiesMotif.UsualNumbers(pattern).Select(corner => Rounded(corner + Somewhere(0.7), 2))],
            Pattern.Fern => [Rounded(Polar.At(Between(-14, 14), Between(0.72, 0.88)), 2)],
            _ => [Rounded(Polar.At(Between(12, 80), Between(0.55, 0.78)), 2), Rounded(Polar.At(Between(-80, -12), Between(0.55, 0.78)), 2)],
        });
        if (!motif.IsPossible)
        {
            return null;
        }

        Complex[] places = PlacesOf(motif);
        Recipe recipe = new(motif, ColoursForTheWay(), shape, Around(places, shape));
        return Filled(places, recipe) >= 0.15 ? recipe : null;
    }

    private Recipe? TryCloud(Shape shape)
    {
        int lot = random.Next(10);
        Colouring colours = new(SomePalette(), Density: 1, Shift: 0);
        if (lot == 0)
        {
            // Only one picture of this kind exists, but there are many places in it.
            Recipe whole = new(new CloudMotif(null, random.Next(2) == 0 ? Tone.Glow : Tone.Veils), colours, shape);
            return whole with { View = Around(new Complex(Between(-1.2, 0.2), Between(-0.6, 0.6)), whole.Home.Width / Between(1, 4), whole.Home) };
        }

        Attractor attractor = new(lot < 5 ? AttractorRule.Clifford : AttractorRule.DeJong, Setting(), Setting(), Setting(), Setting());
        if (attractor.Loop(Attractor.Start) is not null)
        {
            return null;
        }

        Complex[] places = attractor.Places(attractor.Arrive(Attractor.Start), 6000);
        Recipe recipe = new(new CloudMotif(attractor), colours, shape, Around(places, shape));
        return Filled(places, recipe) >= 0.25 ? recipe : null;
    }

    private Recipe? TryBody(Shape shape)
    {
        Body body;
        if (random.Next(5) < 3)
        {
            body = new Mandelbulb(random.Next(BodyMotif.LowestPower + 1, BodyMotif.HighestPower + 1));
        }
        else if (Edge(Family.Mandelbrot.MapArea, c => Escape.Count(Family.Mandelbrot, 0, c, 500) == 500) is { } edge)
        {
            body = new JuliaBody(Rounded(edge * Between(0.85, 1), 3)); // inside, where the body is in one piece
        }
        else
        {
            return null;
        }

        double? knife = random.Next(5) switch { 0 => 0, 1 => Math.Round(Between(-0.4, 0.6), 2), _ => null };
        int steps = body is Mandelbulb ? random.Next(5, 12) : BodyMotif.UsualSteps(body);
        double density = Between(0.35, 0.8) * (random.Next(2) == 0 ? -1 : 1);
        View camera = new(Math.Round(Between(-Math.PI, Math.PI), 2), Math.Round(Between(0.1, 1.2), 2), Math.Round(Between(2.4, 4.4), 2));
        Recipe recipe = new(new BodyMotif(body, steps, knife), new(SomePalette(), Math.Round(density, 2), Math.Round(random.NextDouble(), 2)), shape);
        recipe = recipe with { View = camera with { Width = camera.Width * Math.Min(1, shape.Ratio / Shape.Usual.Ratio) } };

        // A few rays of a large picture: in a small one, light and shadow would be different.
        const int Coarseness = 60;
        PictureSize few = SizeFor(shape, Rays), size = new(few.Width * Coarseness, few.Height * Coarseness);
        Photo photo = new(body, steps, knife ?? Photo.NoKnife, recipe.SeenIn(size), size);
        double[] seen =
        [
            .. Pixels(few).Select(pixel => photo.At(pixel.Right * Coarseness, pixel.Down * Coarseness)).OfType<Seen>()
                .Select(place => Brightness(recipe.Colours.At(place))),
        ];
        return seen.Length >= 0.15 * few.Width * few.Height && seen.Average() >= 80 ? recipe : null;
    }

    // ---------------------------------------------------------------- places

    /// <summary>A place on the edge between what is inside and what is not. Null if the lots have found only one of both.</summary>
    private Complex? Edge(Area area, Func<Complex, bool> isInside)
    {
        const int Lots = 30, Halves = 40;
        (Complex? inside, Complex? outside) = (null, null);
        for (int i = 0; i < Lots && (inside is null || outside is null); i++)
        {
            Complex place = new(Between(area.XMin, area.XMax), Between(area.YMin, area.YMax));
            if (isInside(place))
            {
                inside = place;
            }
            else
            {
                outside = place;
            }
        }

        if (inside is not { } a || outside is not { } b)
        {
            return null;
        }

        for (int i = 0; i < Halves; i++)
        {
            Complex middle = (a + b) / 2;
            (a, b) = isInside(middle) ? (middle, b) : (a, middle);
        }

        return b;
    }

    /// <summary>A view with this place in it, but not exactly in the middle.</summary>
    private View Around(Complex place, double width, View home)
    {
        Complex middle = place + Somewhere(0.2 * width);
        return new View(middle.Real, middle.Imaginary, width).Near(home);
    }

    /// <summary>The view that shows all these places and a little space around them.</summary>
    private static View Around(Complex[] places, Shape shape)
    {
        const double Space = 0.06;
        (double left, double right) = (places.Min(place => place.Real), places.Max(place => place.Real));
        (double bottom, double top) = (places.Min(place => place.Imaginary), places.Max(place => place.Imaginary));
        double space = Space * Math.Max(right - left, top - bottom);
        View view = View.Around(left - space, bottom - space, right + space, top + space, new PictureSize(shape.Right, shape.Up));
        return new View(Math.Round(view.X.High, 3), Math.Round(view.Y.High, 3), view.Width);
    }

    /// <summary>Some thousand places of a picture that consists of copies.</summary>
    private Complex[] PlacesOf(CopiesMotif motif)
    {
        const int Count = 4000;
        IReadOnlyList<Copy> copies = motif.Copies();

        // The larger a copy, the more often its turn comes. A little more for all, because the stem of the fern is only a line.
        Jumps jumps = new(Count, [.. copies.Select(copy => 0.01 + Math.Pow(copy.Turn.Magnitude + copy.Mirrored.Magnitude, 2))], random);
        var places = new Complex[Count];
        jumps.Follow(copies, copies[0].Shift, places);
        places = [.. motif.Beginning().SelectMany(copy => places.Select(copy.Of))];
        return motif.Pattern == Pattern.Tree ? [.. places, 0] : places;
    }

    // ---------------------------------------------------------------- looking

    /// <summary>What a function says about the points of a small picture.</summary>
    private static T[] Look<T>(Recipe recipe, PictureSize size, Func<Complex, T> at)
    {
        View view = recipe.SeenIn(size);
        return
        [
            .. Pixels(size).Select(pixel =>
            {
                (TwoDoubles x, TwoDoubles y) = view.At(pixel.Right, pixel.Down, size);
                return at(new Complex(x.High, y.High));
            }),
        ];
    }

    /// <summary>In which share of the pixels of a small picture something lies.</summary>
    private static double Filled(Complex[] places, Recipe recipe)
    {
        PictureSize size = SizeFor(recipe.Shape, Points);
        HitMap map = new(recipe.SeenIn(size), size);
        foreach (Complex place in places)
        {
            map.Hit(place.Real, place.Imaginary);
        }

        int[] counts = [.. map.Counts];
        return (double)counts.Count(hits => hits > 0) / counts.Length;
    }

    private static IEnumerable<(double Right, double Down)> Pixels(PictureSize size) =>
        from row in Enumerable.Range(0, size.Height) from column in Enumerable.Range(0, size.Width) select (column + 0.5, row + 0.5);

    /// <summary>A small picture of this shape with about so many pixels.</summary>
    private static PictureSize SizeFor(Shape shape, int pixels) =>
        new((int)Math.Round(Math.Sqrt(pixels * shape.Ratio)), (int)Math.Round(Math.Sqrt(pixels / shape.Ratio)));

    /// <summary>How bright a colour looks, from 0 to 255.</summary>
    private static double Brightness((byte Red, byte Green, byte Blue) colour) => 0.3 * colour.Red + 0.59 * colour.Green + 0.11 * colour.Blue;

    // ---------------------------------------------------------------- lots

    private Palette SomePalette() => Palette.All[random.Next(Palette.All.Count)];

    private Colouring SomeColours(double least, double most) =>
        new(SomePalette(), Math.Round(Between(least, most), 2), Math.Round(random.NextDouble(), 2), HasBands: random.Next(10) == 0);

    /// <summary>For the way through a picture of copies: colours that can nearly all be seen on the dark board.</summary>
    private Colouring ColoursForTheWay()
    {
        const int Samples = 20;
        for (int i = 0; ; i++)
        {
            Colouring colours = SomeColours(0.3, 1) with { HasBands = false };
            int bright = Enumerable.Range(0, Samples).Count(place => Brightness(colours.Palette.At((double)place / Samples * colours.Density + colours.Shift)) >= 70);
            if (bright >= 0.9 * Samples || i == Patience)
            {
                return colours;
            }
        }
    }

    private double Between(double least, double most) => least + random.NextDouble() * (most - least);

    private double Setting() => Math.Round(Between(0.5, CloudMotif.Largest) * (random.Next(2) == 0 ? -1 : 1), 2);

    private Complex Somewhere(double far) => new(Between(-far, far), Between(-far, far));

    private static Complex Rounded(Complex number, int decimals) => new(Math.Round(number.Real, decimals) + 0.0, Math.Round(number.Imaginary, decimals) + 0.0);
}

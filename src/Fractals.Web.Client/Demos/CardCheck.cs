using System.Diagnostics;
using System.Numerics;
using Fractals.Core;
using Fractals.Core.Recipes;
using Fractals.Web.Client.Generator;
using Fractals.Web.Client.Interop;
using Microsoft.AspNetCore.Components;

namespace Fractals.Web.Client.Demos;

/// <summary>Compares pictures of the graphics card with the library, whose results are tested.</summary>
public sealed class CardCheck : IDisposable
{
    // Without zoom, card and library may differ only in the few pixels right on the edge.
    private const double LeastWithoutZoom = 0.95;

    // The decimals make the colours smooth. For a long orbit they depend on the last digit of every number, and say nothing.
    private const double SmoothTolerance = 0.01;
    private const int LongOrbit = 40;

    // In place of the decimals, for a point that stays or finds nothing (js/fractal.js).
    private const double StaysInside = -1000;

    // Of a body, all looks at a pixel are compared together: how many of them meet it, how bright it is there, and what gives the colour.
    private const double LightTolerance = 0.06;
    private const double NearestTolerance = 0.03;

    // So much beside the middle of a pixel each of them is, as in js/fractal.js. There, rows count from below.
    private static readonly (double Right, double Down)[] Looks = [(-0.125, 0.375), (0.375, 0.125), (0.125, -0.375), (-0.375, -0.125)];

    // See KnownPictureTests: a good orbit gets 90 % and 81 % right, and the second one with too few digits 44 %.
    private const double LeastDeep = 0.85;
    private const double LeastDeepest = 0.72;

    // Together, these have all functions, all signs, and a start of their own. In all of them, most paths are short: some computers calculate sin with
    // only four digits, and a long path would lead somewhere else.
    private static readonly (OwnMotif Motif, View View)[] Formulas =
    [
        (new("z^3 + c*sin(z)"), new(0.4, 0.5, 3)),
        (new("z^3 + c*cos(z)", IsJulia: true, C: new Complex(0.3, 0.4)), new(0.3, 0.2, 4)),
        (new("z^3 + a*sinh(z) - c*cosh(z)", A: new Complex(0.3, 0.2)), new(0.2, 0.3, 3)),
        (new("tan(z)*z^2 + exp(z)/b*c", B: new Complex(2, 0.7)), new(0.1, 0.4, 3)),
        (new("log(z)*z^2 + sqrt(z)*c"), new(-0.4, 0.5, 4)),
        (new("conj(z)^3 + abs(z)*re(z) - im(z)*i*c"), new(0.3, 0.2, 4)),
        (new("z^2.5 + c/z^2", Start: new Complex(0.9, 0.3)), new(0.2, 0.4, 4)),
        (new("-z^15/(1.5 - z^7) + z^5 + c"), new(0.1, 0.3, 3)),
    ];

    // Every rule the app can draw, and for each a view that looks different when it is mirrored or upside down. None goes deep: five times
    // closer to the black spot of the Newton map, the last digit decides in every tenth pixel, and a good card would seem to be wrong.
    private static readonly (string Name, PictureRule Rule, View View)[] Shallow =
    [
        ("Mandelbrot", new FractalRule(Family.Mandelbrot), new(-0.6, 0.35, 2.2)),
        ("Julia", new FractalRule(Family.Mandelbrot, new Complex(-0.8, 0.156)), new(0.3, 0.2, 2.4)),
        ("z³", new FractalRule(Family.WithPower(3)), new(0.3, 0.45, 2)),
        ("z⁵", new FractalRule(Family.WithPower(5)), new(0.35, 0.4, 2)),
        ("Burning Ship", new FractalRule(Family.BurningShip), new(-0.4, -0.5, 3)),
        ("Tricorn", new FractalRule(Family.Tricorn), new(-0.4, 0.5, 2.4)),
        ("Newton", new NewtonRule([new(-0.9, -0.6), new(1, -0.4), new(0.2, 1.1)], default), new(0.2, 0.1, 3)),
        ("Newton, five", new NewtonRule([new(-0.9, -0.6), new(1, -0.4), new(0.2, 1.1), new(-0.8, 0.9), new(0.3, -1.2)], default, StepLength: 0.6), new(0.2, 0.1, 3)),
        ("Newton, long steps", new NewtonRule([1, new(-0.5, 0.8), new(-0.4, -0.9)], default, StepLength: 1.6), new(0.2, 0.1, 3)),
        ("Newton, map", new NewtonRule([-1, 1, 0], default, IsMap: true), new(0.05, 2.9, 0.5)),
        .. from formula in Formulas select (formula.Motif.Formula, (PictureRule)new OwnRule(formula.Motif), formula.View),
    ];

    // The same for bodies. After more steps, the last digit decides on which hair a ray ends.
    private static readonly (string Name, BodyRule Rule, View View)[] Bodies =
    [
        ("Mandelbulb", new BodyRule(new Mandelbulb(8), 3), new(-1.1, 0.45, 3.6)),
        ("Mandelbulb, z²", new BodyRule(new Mandelbulb(2), 5, Knife: 0.2), new(-1.9, 0.9, 3.6)),
        ("Julia, 3D", new BodyRule(new JuliaBody(new Complex(-0.12, 0.75)), 9, Knife: 0.3), new(-1.1, 0.7, 3.6)),
    ];

    /// <summary>So many pictures are compared: these, a deep one, and one for a file.</summary>
    public static int Pictures => Shallow.Length + Bodies.Length + 2;

    // A picture for a file. It consists of six tiles.
    private static readonly PictureSize FileSize = new(1100, 660);
    private static readonly Recipe FileRecipe = new(
        new FamilyMotif(Family.Mandelbrot), new Colouring(Palette.Classic, Density: 0.3, Shift: 0.6), Shape.Usual, new View(-0.6, 0.35, 2.2));

    // So many looks at each pixel are averaged, and a colour may be so much brighter or darker than that of the library.
    private const int LooksOfAFile = 2;
    private const int ColourTolerance = 6;

    private readonly NavigationManager _navigation;
    private readonly FractalView _view;

    private CardCheck(NavigationManager navigation, FractalView view) => (_navigation, _view) = (navigation, view);

    /// <summary>False if this browser cannot use the graphics card for this.</summary>
    public bool IsSupported => _view.IsSupported;

    /// <summary>The name of the graphics card, if the browser tells it.</summary>
    public string CardName => _view.CardName;

    /// <summary>Prepares the graphics card.</summary>
    /// <param name="navigation">The service that knows the base address of the app.</param>
    /// <param name="id">The id of an element with exactly the size of <see cref="KnownPicture.Size"/>.</param>
    public static async Task<CardCheck> CreateAsync(NavigationManager navigation, string id)
    {
        FractalView view = await FractalView.CreateAsync(navigation, id, "", () => { }, _ => { }, sharpness: 1);
        view.Paint(new Colouring(Palette.Classic));
        return new CardCheck(navigation, view);
    }

    /// <summary>Compares every kind of fractal without zoom, and the Mandelbrot set one billion times enlarged.</summary>
    /// <returns>The names of the pictures that are wrong, with the share of right pixels.</returns>
    public async Task<IReadOnlyList<(string Name, double Share)>> CountsWrongAsync()
    {
        List<(string, double)> wrong = [];
        foreach ((string name, PictureRule rule, View view) in (IEnumerable<(string, PictureRule, View)>)[.. Shallow, .. Bodies])
        {
            // Julia pictures get more steps, but after so many, only the last digit decides how many it takes. A body has its own number.
            _view.SetLimit(rule is BodyRule ? null : view.StepLimit);
            _view.Show(rule);
            _view.LookAt(view);
            await _view.FinishedAsync();
            double share = ShareRight(_view.Read(KnownPicture.Pixels), rule, view);
            if (share < LeastWithoutZoom)
            {
                wrong.Add((name, share));
            }
        }

        _view.Show(new FractalRule(Family.Mandelbrot));
        _view.SetLimit(null);
        double deep = KnownPicture.Deep.ShareRight(await CountAsync(KnownPicture.Deep.View));
        if (deep < LeastDeep)
        {
            wrong.Add(("Mandelbrot, 10⁹", deep));
        }

        double file = await ShareOfAFileAsync();
        if (file < LeastWithoutZoom)
        {
            wrong.Add(("PNG", file));
        }

        return wrong;
    }

    /// <summary>Draws the deepest picture.</summary>
    public async Task<(bool IsRight, double Share, TimeSpan Time)> GoDeepAsync()
    {
        _view.Show(new FractalRule(Family.Mandelbrot));
        long start = Stopwatch.GetTimestamp();
        int[] counted = await CountAsync(KnownPicture.Deepest.View);
        TimeSpan time = Stopwatch.GetElapsedTime(start);
        double share = KnownPicture.Deepest.ShareRight(counted);
        return (share >= LeastDeepest, share, time);
    }

    public void Dispose() => _view.Dispose();

    private async Task<int[]> CountAsync(View view)
    {
        _view.LookAt(view);
        await _view.FinishedAsync();
        return [.. _view.Read(KnownPicture.Pixels).Select(pixel => Counted.From(pixel.First, pixel.Second).Steps)];
    }

    /// <summary>Draws a picture for a file, and compares the colours of some pixels beside the edges of its tiles, and of others everywhere.</summary>
    private async Task<double> ShareOfAFileAsync()
    {
        const int Tile = 512;
        (int, int)[] pixels =
        [
            .. from i in Enumerable.Range(0, 200) select (37 * i % FileSize.Width, 53 * i % FileSize.Height),
            .. from i in Enumerable.Range(0, 100) select (Tile - 1 + i % 2, 6 * i),
            .. from i in Enumerable.Range(0, 100) select (11 * i, Tile - 1 + i % 2),
        ];
        using PictureFile file = await PictureFile.CreateAsync(_navigation, FileSize);
        using FractalView view = await FractalView.CreateForFileAsync(_navigation, file, LooksOfAFile, isTransparent: false, _ => { });
        var rule = (FractalRule)Drawing.RuleFor(FileRecipe.Motif);
        view.Paint(FileRecipe.Colours);
        view.Show(rule, FileRecipe.SeenIn(FileSize), limit: null);
        await view.FinishedAsync();
        return pixels.Zip(file.Read(pixels)).Count(pair => IsRight(pair.First, pair.Second)) / (double)pixels.Length;

        bool IsRight((int Column, int Row) pixel, (byte Red, byte Green, byte Blue, byte Opacity) colour)
        {
            (byte Red, byte Green, byte Blue)[] looks =
            [
                .. from i in Enumerable.Range(0, LooksOfAFile * LooksOfAFile)
                   select LookAt(pixel.Column + (i % LooksOfAFile + 0.5) / LooksOfAFile, pixel.Row + (i / LooksOfAFile + 0.5) / LooksOfAFile),
            ];
            return colour.Opacity == 255 && IsNear(colour.Red, looks.Select(look => look.Red)) && IsNear(colour.Green, looks.Select(look => look.Green))
                && IsNear(colour.Blue, looks.Select(look => look.Blue));
        }

        (byte, byte, byte) LookAt(double right, double down)
        {
            (TwoDoubles x, TwoDoubles y) = FileRecipe.Seen.At(right, down, FileSize);
            return rule.ColourAt(new Complex(x.High, y.High), FileRecipe.Seen.StepLimit, FileRecipe.Colours) ?? default;
        }

        // The numbers of a screen are not proportional to its light, and only light can be averaged.
        static bool IsNear(byte value, IEnumerable<byte> looks) =>
            Math.Abs(value - 255 * Math.Pow(looks.Average(look => Math.Pow(look / 255.0, 2.2)), 1 / 2.2)) <= ColourTolerance;
    }

    private static double ShareRight((uint First, uint Second)[] numbers, PictureRule rule, View view)
    {
        Photo? photo = (rule as BodyRule)?.PhotoOf(view, KnownPicture.Size);
        int right = KnownPicture.Pixels.Zip(numbers).Count(pair => photo is null
            ? IsRight(Counted.From(pair.Second.First, pair.Second.Second), rule, view, pair.First)
            : IsRight(pair.Second, photo, pair.First));
        return right / (double)KnownPicture.Pixels.Count;
    }

    private static bool IsRight(Counted card, PictureRule rule, View view, (int Column, int Row) pixel)
    {
        (TwoDoubles x, TwoDoubles y) = view.At(pixel.Column + 0.5, pixel.Row + 0.5, KnownPicture.Size);
        Counted library = Count(rule, new Complex(x.High, y.High), view.StepLimit);
        return (card.Solution, card.Steps) == (library.Solution, library.Steps)
            && (card.Steps >= LongOrbit || Math.Abs(card.Smooth - library.Smooth) < SmoothTolerance);
    }

    private static bool IsRight((uint First, uint Second) card, Photo photo, (int Column, int Row) pixel)
    {
        Seen[] seen = [.. from look in Looks let found = photo.At(pixel.Column + 0.5 + look.Right, pixel.Row + 0.5 + look.Down) where found is not null select found.Value];
        int meet = (int)Math.Round(Share(card.Second >> 16) * Looks.Length);
        return meet == seen.Length && (meet == 0
            || (Math.Abs(2 * Share(card.First) - seen.Average(look => look.Light)) < LightTolerance
                && Math.Abs(2 * Share(card.Second) - seen.Average(look => look.Nearest)) < NearestTolerance));

        // The card packs two numbers from 0 to 1 into one.
        static double Share(uint packed) => (packed & 0xFFFF) / 65535.0;
    }

    // What the library says about a point, in the form in which the card says it.
    private static Counted Count(PictureRule rule, Complex point, int limit)
    {
        switch (rule)
        {
            case NewtonRule newton:
                return newton.Find(point, limit) is { } found ? new(found.Solution + 1, found.Steps, found.Smooth) : new(0, limit, StaysInside);
            case OwnRule own:
                return own.Motif.Flee(point, limit) is { } fled ? new(0, fled.Steps, fled.Smooth) : new(0, limit, StaysInside);
            case FractalRule { JuliaC: var juliaC, Family: var family }:
                (Complex start, Complex c) = juliaC is { } fixedC ? (point, fixedC) : (0, point);
                return new(0, Escape.Count(family, start, c, limit), Escape.Smooth(family, start, c, limit) ?? StaysInside);
            default:
                throw new NotSupportedException($"There is nothing to compare for {rule.GetType().Name}.");
        }
    }
}

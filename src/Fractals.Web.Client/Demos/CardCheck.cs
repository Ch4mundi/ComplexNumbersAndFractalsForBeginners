using System.Diagnostics;
using System.Numerics;
using Fractals.Core;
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

    // See KnownPictureTests: a good orbit gets 90 % and 81 % right, and the second one with too few digits 44 %.
    private const double LeastDeep = 0.85;
    private const double LeastDeepest = 0.72;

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
        ("Newton, map", new NewtonRule([-1, 1, 0], default, IsMap: true), new(0.05, 2.9, 0.5)),
    ];

    /// <summary>So many pictures are compared: these, and a deep one.</summary>
    public static int Pictures => Shallow.Length + 1;

    private readonly FractalView _view;

    private CardCheck(FractalView view) => _view = view;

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
        return new CardCheck(view);
    }

    /// <summary>Compares every kind of fractal without zoom, and the Mandelbrot set one billion times enlarged.</summary>
    /// <returns>The names of the pictures that are wrong, with the share of right pixels.</returns>
    public async Task<IReadOnlyList<(string Name, double Share)>> CountsWrongAsync()
    {
        List<(string, double)> wrong = [];
        foreach ((string name, PictureRule rule, View view) in Shallow)
        {
            _view.Show(rule);
            _view.SetLimit(view.StepLimit); // Julia pictures get more steps, but after so many, only the last digit decides how many it takes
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
        return [.. _view.Read(KnownPicture.Pixels).Select(pixel => pixel.Steps)];
    }

    private static double ShareRight(Counted[] counted, PictureRule rule, View view)
    {
        int right = KnownPicture.Pixels.Zip(counted).Count(pair =>
        {
            ((int column, int row), Counted card) = pair;
            (TwoDoubles x, TwoDoubles y) = view.At(column + 0.5, row + 0.5, KnownPicture.Size);
            Counted library = Count(rule, new Complex(x.High, y.High), view.StepLimit);
            return (card.Solution, card.Steps) == (library.Solution, library.Steps)
                && (card.Steps >= LongOrbit || Math.Abs(card.Smooth - library.Smooth) < SmoothTolerance);
        });
        return right / (double)KnownPicture.Pixels.Count;
    }

    // What the library says about a point, in the form in which the card says it.
    private static Counted Count(PictureRule rule, Complex point, int limit)
    {
        switch (rule)
        {
            case NewtonRule newton:
                return newton.Find(point, limit) is { } found ? new(found.Solution + 1, found.Steps, found.Smooth) : new(0, limit, StaysInside);
            case FractalRule { JuliaC: var juliaC, Family: var family }:
                (Complex start, Complex c) = juliaC is { } fixedC ? (point, fixedC) : (0, point);
                return new(0, Escape.Count(family, start, c, limit), Escape.Smooth(family, start, c, limit) ?? StaysInside);
            default:
                throw new NotSupportedException($"There is nothing to compare for {rule.GetType().Name}.");
        }
    }
}

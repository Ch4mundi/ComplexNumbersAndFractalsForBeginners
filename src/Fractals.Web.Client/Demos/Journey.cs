using System.Numerics;
using Fractals.Core;
using Fractals.Web.Client.Controls;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Client.Demos;

/// <summary>What becomes of a path.</summary>
public enum Fate
{
    /// <summary>It comes closer and closer to one place, or is there already.</summary>
    Rests,

    /// <summary>It ends in a loop of two or more stops.</summary>
    Loops,

    /// <summary>It gets further away than 2 and never comes back.</summary>
    Flees,

    /// <summary>It stays, but no loop can be seen after 10,000 steps. Some paths never have one, others only need longer.</summary>
    Wanders,
}

/// <summary>The path of a number that is squared again and again, with c added each time.</summary>
public sealed class Journey
{
    /// <summary>What passes this distance from 0 flees, as long as c is not longer than that itself.</summary>
    public const double Limit = Escape.Radius;

    /// <summary>Up to here, the number of steps until a path flees is exact. After about 280 steps, rounding can change it.</summary>
    public const int ExactlyCounted = 200;

    private const double FarAway = 100;
    private const double NoLongerVisible = 0.005;

    // Within so many steps, every start and c with two decimals that returns exactly has done so.
    private const int ExactSteps = 4;

    private readonly Complex[] _way;

    private Journey(Complex c, Fate fate, Complex[] way, Complex[] loop, int fleesAfter = 0) => (C, Fate, _way, Loop, FleesAfter) = (c, fate, way, loop, fleesAfter);

    /// <summary>The number that is added in each step.</summary>
    public Complex C { get; }

    public Fate Fate { get; }

    /// <summary>The stops that are visited again and again: one if the path comes to rest, none if it flees or wanders.</summary>
    public Complex[] Loop { get; }

    /// <summary>After so many steps, there is nothing new to see.</summary>
    public int End => _way.Length - 1;

    /// <summary>The start and the stops after it, together one more than there are steps.</summary>
    public Span<Complex> Way(int steps) => _way.AsSpan(0, Math.Min(steps, End) + 1);

    /// <summary>How many steps it takes until the path is further away than 2. Only for one that flees.</summary>
    public int FleesAfter { get; }

    /// <summary>Follows a path until it is known what becomes of it.</summary>
    /// <param name="start">The first place, with at most two decimals and not further away than 2.</param>
    /// <param name="c">The number that is added in each step. The same holds for it.</param>
    /// <param name="most">So many steps are shown at most.</param>
    public static Journey Of(Complex start, Complex c, int most)
    {
        if (FindExactly(start, c) is var (way, loop))
        {
            return new Journey(c, loop.Length == 1 ? Fate.Rests : Fate.Loops, way, loop);
        }

        if (c == Complex.Zero && IsOnUnitCircle(start))
        {
            return new Journey(c, Fate.Wanders, OnUnitCircle(start, most), []);
        }

        if (Orbit.Circle(Family.Mandelbrot, start, c) is { } circle)
        {
            Complex[] stops = Orbit.Points(Family.Mandelbrot, start, c, most + 1);
            return new Journey(c, circle.Length == 1 ? Fate.Rests : Fate.Loops, stops[..(Arrival(stops, circle) + 1)], circle);
        }

        // One that flees is shown until it has left the picture. Very few take more than 10,000 steps for that, and it would be wrong to
        // say that they stay.
        Complex[] points = Orbit.Points(Family.Mandelbrot, start, c, 10_000);
        int away = Array.FindIndex(points, stop => stop.Magnitude > FarAway);
        if (away >= 0)
        {
            return new Journey(c, Fate.Flees, points[..(away + 1)], [], Array.FindIndex(points, 1, stop => stop.Magnitude > Limit));
        }

        int steps = Escape.Count(Family.Mandelbrot, start, c, JuliaSet.Patience);
        return new Journey(c, steps < JuliaSet.Patience ? Fate.Flees : Fate.Wanders, points[..(most + 1)], [], steps);
    }

    /// <summary>What the last step has done, in the two halves that the drawing shows: "Step 1: z² is −0.49, and z² + c is −0.89 − 0.4i."</summary>
    public string LastStep(Lang lang, int steps)
    {
        string squared = PlaneNumber.Write(lang, Square(steps));
        string stop = PlaneNumber.Write(lang, _way[steps]);
        return lang.Pick($"Step {steps}: z² is {squared}, and z²\u00A0+\u00A0c is {stop}.", $"Schritt {steps}: z² ist {squared}, und z²\u00A0+\u00A0c ist {stop}.");
    }

    /// <summary>The square of the stop before this step.</summary>
    public Complex Square(int step) => _way[step - 1] * _way[step - 1];

    /// <summary>What becomes of the path.</summary>
    public string Sentence(Lang lang) => Fate switch
    {
        Fate.Rests => lang.Pick($"The path comes to rest at {PlaneNumber.Write(lang, Loop[0])}.", $"Der Weg kommt bei {PlaneNumber.Write(lang, Loop[0])} zur Ruhe."),
        Fate.Loops => lang.Pick($"The path ends in a loop of {Loop.Length} stops.", $"Der Weg endet in einer Schleife mit {Loop.Length} Stopps."),
        Fate.Flees => FleesAfter == 1
            ? lang.Pick("The path flees: after one step it is further away than 2.", "Der Weg flieht: Nach einem Schritt ist er weiter weg als 2.")
            : FleesAfter > ExactlyCounted
            ? lang.Pick($"The path flees, but only after more than {ExactlyCounted} steps.", $"Der Weg flieht, aber erst nach mehr als {ExactlyCounted} Schritten.")
            : lang.Pick($"The path flees: after {lang.Count(FleesAfter)} steps it is further away than 2.", $"Der Weg flieht: Nach {lang.Count(FleesAfter)} Schritten ist er weiter weg als 2."),
        _ => lang.Pick("The path does not flee, but even after 10,000 steps no loop can be seen.", "Der Weg flieht nicht, aber auch nach 10.000 Schritten ist keine Schleife zu erkennen."),
    };

    // Some paths return exactly although all their neighbours leave: 1.2 with c = -0.24 is one of them. A double would be off by a
    // tiny bit, and each step would make that larger. Decimal numbers are exact here.
    private static (Complex[] Way, Complex[] Loop)? FindExactly(Complex start, Complex c)
    {
        List<(decimal X, decimal Y)> stops = [((decimal)start.Real, (decimal)start.Imaginary)];
        while (stops.Count <= ExactSteps)
        {
            (decimal x, decimal y) = stops[^1];
            if (x * x + y * y > (decimal)(Limit * Limit))
            {
                return null;
            }

            (decimal X, decimal Y) next = (x * x - y * y + (decimal)c.Real, 2 * x * y + (decimal)c.Imaginary);
            int first = stops.IndexOf(next);
            stops.Add(next);
            if (first >= 0)
            {
                Complex[] way = [.. stops.Select(stop => new Complex((double)stop.X, (double)stop.Y))];
                return (way, way[first..^1]);
            }
        }

        return null;
    }

    private static bool IsOnUnitCircle(Complex start)
    {
        (decimal x, decimal y) = ((decimal)start.Real, (decimal)start.Imaginary);
        return x * x + y * y == 1;
    }

    // Without c, a number on the circle stays there forever, and 0.6 + 0.8i never comes back to where it was.
    private static Complex[] OnUnitCircle(Complex start, int most)
    {
        var way = new Complex[most + 1];
        way[0] = start;
        for (int i = 1; i <= most; i++)
        {
            Complex square = way[i - 1] * way[i - 1];
            way[i] = square / square.Magnitude;
        }

        return way;
    }

    // The step at which the path has gone once around a loop without a visible difference. The last one if that takes too long.
    private static int Arrival(Complex[] stops, Complex[] loop)
    {
        for (int arrival = 0; arrival + loop.Length < stops.Length; arrival++)
        {
            if (Enumerable.Range(arrival, loop.Length + 1).All(i => loop.Any(stop => (stop - stops[i]).Magnitude < NoLongerVisible)))
            {
                return arrival + loop.Length;
            }
        }

        return stops.Length - 1;
    }
}

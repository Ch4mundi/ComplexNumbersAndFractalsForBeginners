using System.Numerics;

namespace Fractals.Core;

/// <summary>What a path has found.</summary>
/// <param name="Solution">The number of the solution, beginning with 0.</param>
/// <param name="Steps">After so many steps the path is closer to it than <see cref="Newton.Near"/>.</param>
/// <param name="Smooth">The same with decimals, for colours without visible bands: about the moment at which it comes so close.</param>
public readonly record struct Found(int Solution, int Steps, double Smooth);

/// <summary>Newton's rule: it makes a guess for the solution of an equation better and better.</summary>
/// <remarks>
/// The usual form is z - f(z) / f'(z). If f is a product of factors (z - a) with one solution a in each, then f'(z) / f(z) is the sum of all
/// 1 / (z - a). So the rule needs nothing but the solutions, and the visitor can drag them. The graphics card does the same (js/fractal.js).
/// </remarks>
public static class Newton
{
    /// <summary>A path that is closer to a solution than this has found it. From here on, each step doubles the number of right digits.</summary>
    public const double Near = 0.001;

    /// <summary>
    /// After so many steps, a path that has found nothing counts as lost. Next to the edge of a black area, a few would still arrive
    /// later.
    /// </summary>
    public const int Patience = 1000;

    // The card has seven digits, so a distance below this is only noise.
    private const double Noise = 1e-6;

    // Where the sum of the rule is this small, the next point would be further away than anything the visitor can see, or nowhere at all.
    private const double SmallestSum = 1e-12;

    // Two places in a loop count as the same.
    private const double SamePlace = 1e-9;

    /// <summary>The mean of all solutions. With three of them, the path from here decides whether some areas find nothing (Fatou).</summary>
    public static Complex Middle(params ReadOnlySpan<Complex> solutions)
    {
        Complex sum = 0;
        foreach (Complex solution in solutions)
        {
            sum += solution;
        }

        return sum / solutions.Length;
    }

    /// <summary>The next, usually better guess, or null if the rule would have to divide by 0.</summary>
    /// <param name="z">The guess.</param>
    /// <param name="solutions">The solutions of the equation.</param>
    public static Complex? Next(Complex z, params ReadOnlySpan<Complex> solutions) => NextWith(1, z, solutions);

    /// <summary>The next guess with steps of another length.</summary>
    /// <param name="stepLength">
    /// 1 is Newton's rule. Between 0 and 1 the steps are shorter, and between 1 and 2 they go too far. From 2 on, no path comes to rest.
    /// </param>
    /// <param name="z">The guess.</param>
    /// <param name="solutions">The solutions of the equation.</param>
    public static Complex? NextWith(double stepLength, Complex z, params ReadOnlySpan<Complex> solutions)
    {
        (double x, double y) = (0, 0);
        foreach (Complex solution in solutions)
        {
            (double right, double up) = (z.Real - solution.Real, z.Imaginary - solution.Imaginary);
            double square = right * right + up * up;
            if (square == 0)
            {
                return z; // the guess is a solution
            }

            (x, y) = (x + right / square, y - up / square);
        }

        double size = x * x + y * y;
        return size < SmallestSum * SmallestSum ? null : new Complex(z.Real - stepLength * x / size, z.Imaginary + stepLength * y / size);
    }

    /// <summary>Which solution the path finds, or null if it finds none within the limit.</summary>
    /// <param name="start">The first guess.</param>
    /// <param name="limit">After so many steps the search ends.</param>
    /// <param name="solutions">The solutions of the equation.</param>
    public static Found? Find(Complex start, int limit, params ReadOnlySpan<Complex> solutions) => FindWith(1, start, limit, solutions);

    /// <summary>Like <see cref="Find"/>, with steps of another length.</summary>
    /// <param name="stepLength">See <see cref="NextWith"/>.</param>
    /// <param name="start">The first guess.</param>
    /// <param name="limit">After so many steps the search ends.</param>
    /// <param name="solutions">The solutions of the equation.</param>
    public static Found? FindWith(double stepLength, Complex start, int limit, params ReadOnlySpan<Complex> solutions)
    {
        (Complex z, Complex before) = (start, start);
        for (int steps = 0; steps < limit; steps++)
        {
            for (int i = 0; i < solutions.Length; i++)
            {
                double distance = Distance(z, solutions[i]);
                if (distance < Near)
                {
                    return new Found(i, steps, steps == 0 ? 0 : Smooth(steps, Distance(before, solutions[i]), distance));
                }
            }

            if (NextWith(stepLength, z, solutions) is not { } next)
            {
                return null;
            }

            (before, z) = (z, next);
        }

        return null;
    }

    /// <summary>The stops of the loop in which the path ends, or null if it finds a solution, or neither within the limit.</summary>
    /// <param name="start">The first guess.</param>
    /// <param name="limit">After so many steps the search ends.</param>
    /// <param name="solutions">The solutions of the equation.</param>
    public static int? LoopLength(Complex start, int limit, params ReadOnlySpan<Complex> solutions)
    {
        // By Richard Brent: remember one place, and look whether the path comes back to it. If not, remember a later one.
        (Complex z, Complex remembered) = (start, start);
        for (int steps = 1, since = 0, wait = 1; steps <= limit; steps++)
        {
            if (Next(z, solutions) is not { } next)
            {
                return null;
            }

            z = next;
            since++;
            if (Distance(z, remembered) < SamePlace)
            {
                return since == 1 ? null : since; // a loop of one stop is a solution
            }

            if (since == wait)
            {
                (remembered, since, wait) = (z, 0, 2 * wait);
            }
        }

        return null;
    }

    // Between the last two distances, the logarithm is taken as a straight line. So the number goes through a whole one exactly where the
    // number of steps changes, however fast the path arrives.
    private static double Smooth(int steps, double before, double now) =>
        steps - 1 + Math.Log(before / Near) / Math.Log(before / Math.Max(now, Noise));

    private static double Distance(Complex a, Complex b) => double.Hypot(a.Real - b.Real, a.Imaginary - b.Imaginary);
}

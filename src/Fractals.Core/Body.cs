using System.Numerics;

namespace Fractals.Core;

/// <summary>
/// A fractal in space: all points whose path is never further away than 2 from 0. The graphics card has a twin of this in js/fractal.js.
/// </summary>
public abstract record Body
{
    /// <summary>A path that is further away than this never comes back.</summary>
    public const double Radius = 2;

    // Steps after the flight make the distance better, until here. After that, they change nothing.
    private const double FarAway = 16;

    // The numbers of the graphics card end at 10³⁸.
    private const double MostStretched = 1e30;

    /// <summary>How many times larger the angles become in every step.</summary>
    public abstract int Power { get; init; }

    /// <summary>The number of the step at which a path is at its point: 1 if it has come there from 0, or 0 if it starts there.</summary>
    public abstract int FirstStep { get; }

    /// <summary>
    /// One step, for a path at <paramref name="z"/> that belongs to <paramref name="point"/>. "Stretch" says how many times further apart two
    /// neighbouring paths are than they were at the beginning.
    /// </summary>
    protected abstract (Point3 Z, double Stretch) Next(Point3 z, double stretch, Point3 point);

    /// <summary>Follows the path of a point.</summary>
    /// <param name="point">The point. It should not be much further away than <see cref="Radius"/>, because there "Away" becomes too much.</param>
    /// <param name="steps">After so many steps, a path that is still there counts as staying.</param>
    /// <returns>
    /// "Away" is 0 for a point that belongs to the body. For any other, the body is at least so far away. This is certain for Julia bodies.
    /// Close to the axis of a Mandelbulb, where the rule tears neighbours apart, it is too much for a few points in ten thousand. A formula that
    /// is always right says "almost touching" in so many empty places there that the bulb grows thick sticks. "Nearest" says how close the path
    /// has come to 0 before it fled. It gives the point its colour.
    /// </returns>
    public (double Away, double Nearest) Look(Point3 point, int steps)
    {
        (Point3 z, double stretch) = (point, 1);
        (double away, double nearest) = (0, Radius);
        for (int step = FirstStep; ; step++)
        {
            double length = z.Length;
            if (length > Radius)
            {
                // If the path is d further away than 2, and neighbours have come s times further apart, none closer than d / s has stayed.
                away = Math.Max(away, (length - Radius) / stretch);
            }
            else if (away == 0)
            {
                nearest = Math.Min(nearest, length);
            }

            if (step >= steps || length > FarAway)
            {
                return length > Radius ? (Math.Max(away, Far(length, stretch, step - steps)), nearest) : (0, nearest);
            }

            (z, stretch) = Next(z, stretch, point);
            stretch = Math.Min(stretch, MostStretched);
        }
    }

    /// <summary>True if the path of a point is still there after so many steps.</summary>
    public bool Has(Point3 point, int steps) => Look(point, steps).Away == 0;

    // The same for paths that are far away. There, every step multiplies the logarithm of the length by the power. So the length after the last
    // step is known without going there, and half of what follows for the distance is still certain.
    private double Far(double length, double stretch, int stepsAfterTheLast) =>
        0.5 * length / stretch * (Math.Log(length) - Math.Log(Radius) * Math.Pow(Power, stepsAfterTheLast));
}

/// <summary>The Mandelbulb: length to the power, both angles times the power, and then the point is added, over and over.</summary>
/// <param name="Power">How many times larger the angles become, 2 or more.</param>
public sealed record Mandelbulb(int Power) : Body
{
    public override int Power { get; init; } = Power;

    public override int FirstStep => 1;

    /// <summary>
    /// A point with its longitude and latitude multiplied, as on a globe, and its length to the power. At height 0 this is exactly the power
    /// of a complex number.
    /// </summary>
    public static Point3 Raise(Point3 z, int power)
    {
        double length = z.Length;
        if (length == 0)
        {
            return default;
        }

        double latitude = power * Math.Asin(Math.Clamp(z.Z / length, -1, 1)), longitude = power * Math.Atan2(z.Y, z.X);
        return Math.Pow(length, power)
            * new Point3(Math.Cos(latitude) * Math.Cos(longitude), Math.Cos(latitude) * Math.Sin(longitude), Math.Sin(latitude));
    }

    // The point itself is added, so neighbours come apart once more.
    protected override (Point3 Z, double Stretch) Next(Point3 z, double stretch, Point3 point) =>
        (Raise(z, Power) + point, Power * Math.Pow(z.Length, Power - 1) * stretch + 1);
}

/// <summary>
/// A Julia set in space: squaring and adding c, with numbers of four parts. Only the points whose fourth part is 0 are shown. Their paths never
/// leave this space, because squaring makes no fourth part and c has none.
/// </summary>
/// <param name="C">The number that is added in every step.</param>
public sealed record JuliaBody(Complex C) : Body
{
    public override int Power { get; init; } = 2;

    public override int FirstStep => 0;

    protected override (Point3 Z, double Stretch) Next(Point3 z, double stretch, Point3 point) =>
        (new Point3(z.X * z.X - z.Y * z.Y - z.Z * z.Z + C.Real, 2 * z.X * z.Y + C.Imaginary, 2 * z.X * z.Z), 2 * z.Length * stretch);
}

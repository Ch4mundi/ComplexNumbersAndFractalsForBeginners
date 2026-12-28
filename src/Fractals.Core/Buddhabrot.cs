using System.Numerics;

namespace Fractals.Core;

/// <summary>The path from 0 for one c.</summary>
/// <param name="C">The number c.</param>
/// <param name="Steps">After so many steps the path is further away from 0 than 2, or null if it stays.</param>
/// <param name="Stops">
/// Its stops after the 0 at the beginning. If it flees, the last one is the first that is further away than 2. If it stays, there are at most
/// 2000, and fewer if it has come back to exactly the same place before.
/// </param>
public sealed record BuddhaPath(Complex C, int? Steps, Complex[] Stops);

/// <summary>
/// The picture of all fleeing paths of z² + c, by Melinda Green: c is drawn by lot again and again. If the path from 0 flees, each of its
/// stops counts as a hit. If it stays, it is forgotten.
/// </summary>
/// <remarks>
/// The first stop is c itself, so the lots alone make everything a little brighter, everywhere by the same amount. That is why c is drawn from
/// a square that is larger than the picture: otherwise its edge could be seen. Three pictures grow together: with the paths that flee after at most 20, 200 and 2000 steps.
/// </remarks>
public sealed class Buddhabrot
{
    /// <summary>
    /// c is drawn from between this and its negative, to the right as well as upwards. Only if a picture shows even more, the lots come from everywhere
    /// in it.
    /// </summary>
    public const double Widest = 2.25;

    private readonly HitMap[] _maps;
    private readonly Random _random;
    private readonly double _widest;
    private readonly double[] _x = new double[Limits[^1] + 1];
    private readonly double[] _y = new double[Limits[^1] + 1];

    /// <summary>Three pictures without hits.</summary>
    /// <param name="view">The part of the plane.</param>
    /// <param name="size">The size of the pictures.</param>
    /// <param name="random">Where the chance comes from.</param>
    public Buddhabrot(View view, PictureSize size, Random random)
    {
        _random = random;
        double right = view.Width / 2, up = right * size.Height / size.Width;
        _widest = Math.Max(Widest, Math.Max(Math.Abs(view.X.High) + right, Math.Abs(view.Y.High) + up));
        _maps = [.. Limits.Select(_ => new HitMap(view, size))];
    }

    /// <summary>After so many steps at most, a path has to flee to belong to the first, second and third picture.</summary>
    public static IReadOnlyList<int> Limits { get; } = [20, 200, 2000];

    /// <summary>One picture for each of <see cref="Limits"/>.</summary>
    public IReadOnlyList<HitMap> Maps => _maps;

    /// <summary>So many numbers c have been drawn.</summary>
    public long Drawn { get; private set; }

    /// <summary>So many of them have a path that flees.</summary>
    public long Fled { get; private set; }

    /// <summary>Follows the path for this c, and counts its stops if it flees.</summary>
    public BuddhaPath Add(Complex c)
    {
        (int steps, bool flees) = Follow(c.Real, c.Imaginary);
        if (steps == 0)
        {
            // In the heart or the circle, where nobody has to look.
            Complex[] stops = new Complex[Limits[^1]];
            Complex place = 0;
            for (int i = 0; i < stops.Length; i++)
            {
                stops[i] = place = Family.Mandelbrot.Next(place, c);
            }

            Count(steps, flees, isTwice: false);
            return new BuddhaPath(c, null, stops);
        }

        Count(steps, flees, isTwice: false);
        return new BuddhaPath(c, flees ? steps : null, [.. Enumerable.Range(0, steps).Select(i => new Complex(_x[i], _y[i]))]);
    }

    /// <summary>Draws c by lot again and again.</summary>
    /// <param name="lots">
    /// How many lots. The mirror image of c below the number line has the mirror image of the path, so each lot counts for both.
    /// </param>
    public void Draw(int lots)
    {
        for (int i = 0; i < lots; i++)
        {
            (int steps, bool flees) = Follow(Lot(), Lot());
            Count(steps, flees, isTwice: true);
        }

        double Lot() => _widest * (2 * _random.NextDouble() - 1);
    }

    // Writes the stops down and says after how many steps the path is further away than 2, as Escape does.
    private (int Steps, bool Flees) Follow(double cx, double cy)
    {
        int limit = Limits[^1];
        if (Escape.IsInHeartOrCircle(cx, cy))
        {
            return (0, false);
        }

        (double x, double y) = (0, 0);
        (double oldX, double oldY, int look) = (0, 0, 8);
        for (int steps = 0; steps < limit; steps++)
        {
            double right = x * x - y * y + cx;
            y = 2 * x * y + cy;
            x = right;
            (_x[steps], _y[steps]) = (x, y);
            if (x * x + y * y > Escape.Radius * Escape.Radius)
            {
                return (steps + 1, true);
            }

            // A path that comes back to one of its places exactly will do so forever.
            if (x == oldX && y == oldY)
            {
                return (steps + 1, false);
            }

            if (steps == look)
            {
                (oldX, oldY, look) = (x, y, 2 * look);
            }
        }

        return (limit, false);
    }

    private void Count(int steps, bool flees, bool isTwice)
    {
        Drawn += isTwice ? 2 : 1;
        if (!flees)
        {
            return;
        }

        Fled += isTwice ? 2 : 1;
        for (int picture = 0; picture < _maps.Length; picture++)
        {
            if (steps > Limits[picture])
            {
                continue;
            }

            HitMap map = _maps[picture];
            for (int i = 0; i < steps; i++)
            {
                map.Hit(_x[i], _y[i]);
                if (isTwice)
                {
                    map.Hit(_x[i], -_y[i]);
                }
            }
        }
    }
}

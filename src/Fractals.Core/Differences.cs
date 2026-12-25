namespace Fractals.Core;

/// <summary>
/// Counts the steps of a point of the Mandelbrot set from its distance to a <see cref="ReferenceOrbit"/>. This is the twin of
/// the program on the graphics card, line by line and with the same short numbers, so that the method can be tested here.
/// </summary>
/// <remarks>
/// The card calculates with 7 digits, which end at a zoom of about 25,000. But the distance between two neighbouring orbits is
/// a tiny number of its own, for which 7 digits are enough. If R is a point of the reference orbit and d the distance to it,
/// then (R + d)² + c + dc is the next point R² + c, plus the next distance 2Rd + d² + dc. The large numbers R² and c are gone.
/// </remarks>
public static class Differences
{
    /// <summary>The same count as <see cref="Escape.Count"/> for the centre of the reference orbit plus dc.</summary>
    /// <param name="orbit">The result of <see cref="ReferenceOrbit.Of"/>.</param>
    /// <param name="dcx">How far the point is to the right of the centre.</param>
    /// <param name="dcy">How far the point is above the centre.</param>
    /// <param name="limit">After so many steps the search ends.</param>
    public static int Count(ReadOnlySpan<float> orbit, float dcx, float dcy, int limit)
    {
        int last = orbit.Length / 2 - 1;
        float dx = 0, dy = 0, rx = 0, ry = 0;
        int m = 0, n = 0;
        for (; n < limit; n++)
        {
            float x = rx + dx, y = ry + dy;
            float distance = x * x + y * y;
            if (distance > 4)
            {
                break;
            }

            // Closer to 0 than to the reference orbit, or that orbit is over: go on from its beginning, which is 0. Otherwise
            // the sum would be much smaller than its parts, and all digits would be lost.
            if (distance < dx * dx + dy * dy || m >= last)
            {
                (dx, dy, rx, ry, m) = (x, y, 0, 0, 0);
            }

            float tx = 2 * rx + dx, ty = 2 * ry + dy;
            (dx, dy) = (tx * dx - ty * dy + dcx, tx * dy + ty * dx + dcy);
            m++;
            (rx, ry) = (orbit[2 * m], orbit[2 * m + 1]);
        }

        return n;
    }
}

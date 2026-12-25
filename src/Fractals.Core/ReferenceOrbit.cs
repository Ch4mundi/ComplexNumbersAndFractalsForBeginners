namespace Fractals.Core;

/// <summary>
/// The orbit of 0 for the centre of a picture of the Mandelbrot set, calculated with many digits. For every pixel the graphics
/// card then only calculates how far its orbit is away from this one, see <see cref="Differences"/>.
/// </summary>
/// <remarks>Plain doubles are not enough: at a zoom of 10¹³ more than half of all pixels would get a wrong count.</remarks>
public static class ReferenceOrbit
{
    /// <summary>The points as floats, ready for the graphics card: x and y of the first point, which is 0, x and y of the second, and so on.</summary>
    /// <param name="cx">The centre of the picture, to the right.</param>
    /// <param name="cy">The centre of the picture, upwards.</param>
    /// <param name="limit">After so many steps the orbit ends, unless it flees before.</param>
    public static float[] Of(TwoDoubles cx, TwoDoubles cy, int limit)
    {
        List<float> points = [];
        foreach ((TwoDoubles x, TwoDoubles y) in Points(cx, cy, limit))
        {
            points.Add((float)x.High);
            points.Add((float)y.High);
        }

        return [.. points];
    }

    /// <summary>The points with all their digits. The last one is the first that is further away from 0 than 2, or the one after the last step.</summary>
    /// <param name="cx">The centre of the picture, to the right.</param>
    /// <param name="cy">The centre of the picture, upwards.</param>
    /// <param name="limit">After so many steps the orbit ends, unless it flees before.</param>
    public static IEnumerable<(TwoDoubles X, TwoDoubles Y)> Points(TwoDoubles cx, TwoDoubles cy, int limit)
    {
        (TwoDoubles x, TwoDoubles y) = (0, 0);
        yield return (x, y);
        for (int i = 0; i < limit && x.High * x.High + y.High * y.High <= Escape.Radius * Escape.Radius; i++)
        {
            TwoDoubles xy = x * y;
            (x, y) = (x * x - y * y + cx, xy + xy + cy);
            yield return (x, y);
        }
    }
}

namespace Fractals.Core;

/// <summary>
/// The orbit of 0 for one point of a picture of the Mandelbrot set, calculated with 32 digits. For every pixel the graphics card then
/// only calculates how far its orbit is away from this one, see <see cref="Differences"/>.
/// </summary>
/// <remarks>Plain doubles are not enough: at a zoom of 10¹³ more than half of all pixels would get a wrong count.</remarks>
/// <param name="cx">The point, to the right.</param>
/// <param name="cy">The point, upwards.</param>
public sealed class ReferenceOrbit(TwoDoubles cx, TwoDoubles cy)
{
    // The point need not be the centre, but the further away it is, the more pixels are wrong. At a zoom of 10¹³, 81 % are right
    // with a point in the centre, 77 % at this distance and 73 % at 2 widths.
    private const double FurthestInWidths = 0.75;

    private float[] _points = new float[2048];
    private int _count = 1; // the first point is 0
    private TwoDoubles _x;
    private TwoDoubles _y;

    /// <summary>The point, to the right.</summary>
    public TwoDoubles X => cx;

    /// <summary>The point, upwards.</summary>
    public TwoDoubles Y => cy;

    /// <summary>
    /// The points as floats, ready for the graphics card: x and y of the first point, which is 0, x and y of the second, and so on.
    /// </summary>
    public Span<float> Points => _points.AsSpan(0, 2 * _count);

    /// <summary>The last point with all its digits.</summary>
    public (TwoDoubles X, TwoDoubles Y) Last => (_x, _y);

    /// <summary>The points of an orbit with so many steps.</summary>
    /// <param name="cx">The point, to the right.</param>
    /// <param name="cy">The point, upwards.</param>
    /// <param name="limit">After so many steps the orbit ends, unless it flees before.</param>
    public static float[] Of(TwoDoubles cx, TwoDoubles cy, int limit)
    {
        var orbit = new ReferenceOrbit(cx, cy);
        orbit.ExtendTo(limit);
        return orbit.Points.ToArray();
    }

    /// <summary>True if all pixels of a view can be compared with this orbit.</summary>
    public bool Fits(View view) =>
        Math.Abs((view.X - cx).High) <= FurthestInWidths * view.Width && Math.Abs((view.Y - cy).High) <= FurthestInWidths * view.Width;

    /// <summary>Goes on until there are so many steps, or until the orbit has fled. The last point is then the first one further away from 0 than 2.</summary>
    /// <returns>True if there are new points.</returns>
    public bool ExtendTo(int limit)
    {
        // This is z² + c with the methods of TwoDoubles, written out. The browser runs a loop of plain doubles many times faster
        // than calls with small structs, and a phone would need a tenth of a second for each new picture.
        const double Splitter = 134217729;
        int before = _count;
        (double x, double xLow, double y, double yLow) = (_x.High, _x.Low, _y.High, _y.Low);
        (double cHigh, double cLow, double dHigh, double dLow) = (cx.High, cx.Low, cy.High, cy.Low);
        if (_points.Length < 2 * (limit + 1))
        {
            Array.Resize(ref _points, Math.Max(2 * _points.Length, 2 * (limit + 1)));
        }

        while (_count <= limit && x * x + y * y <= Escape.Radius * Escape.Radius)
        {
            double t = Splitter * x;
            double xa = t - (t - x), xb = x - xa;
            t = Splitter * y;
            double ya = t - (t - y), yb = y - ya;

            // x², y² and 2xy, each with what rounding has taken away
            double xx = x * x, xxLow = xa * xa - xx + 2 * xa * xb + xb * xb + 2 * x * xLow;
            double yy = y * y, yyLow = ya * ya - yy + 2 * ya * yb + yb * yb + 2 * y * yLow;
            double xy = x * y, xyLow = xa * ya - xy + xa * yb + xb * ya + xb * yb + (x * yLow + xLow * y);
            xy *= 2;
            xyLow *= 2;

            // x² - y² + the first part of c
            double sum = xx - yy, part = sum - xx;
            double low = xx - (sum - part) - (yy + part) + (xxLow - yyLow);
            double total = sum + cHigh;
            part = total - sum;
            low += sum - (total - part) + (cHigh - part) + cLow;
            x = total + low;
            xLow = low - (x - total);

            // 2xy + the second part of c
            total = xy + dHigh;
            part = total - xy;
            low = xy - (total - part) + (dHigh - part) + (xyLow + dLow);
            y = total + low;
            yLow = low - (y - total);

            _points[2 * _count] = (float)x;
            _points[2 * _count + 1] = (float)y;
            _count++;
        }

        (_x, _y) = (new TwoDoubles(x, xLow), new TwoDoubles(y, yLow));
        return _count > before;
    }
}

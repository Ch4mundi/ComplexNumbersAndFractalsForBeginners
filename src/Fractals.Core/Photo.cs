namespace Fractals.Core;

/// <summary>What the camera sees at one place of the picture.</summary>
/// <param name="Light">How bright it is there: 0 in a dark corner, about 1 in full light.</param>
/// <param name="Shine">How much of the lamp is reflected into the camera, from 0 to 1.</param>
/// <param name="Nearest">See <see cref="Body.Look"/>.</param>
public readonly record struct Seen(double Light, double Shine, double Nearest);

/// <summary>
/// A picture of a body. For every place, it follows a ray from the camera. The body says how far away it is at least, so the ray may go so far
/// without looking, again and again, until it is there. The graphics card has a twin of this in js/fractal.js, which has to change with it.
/// </summary>
/// <param name="body">What there is to see.</param>
/// <param name="steps">See <see cref="Body.Look"/>.</param>
/// <param name="knife">Everything above this height has been cut away.</param>
/// <param name="view">
/// Where the camera is: X is the direction from above in radians, 0 on the real axis and more to the left, and Y how high it stands, up to a
/// quarter turn. The width is that of the picture at the middle of the body, where one radian on a ball with the radius 1 is as long as 1. So
/// the body follows a hand that drags it.
/// </param>
/// <param name="size">The size of the picture in pixels.</param>
public sealed class Photo(Body body, int steps, double knife, View view, PictureSize size)
{
    /// <summary>A height above everything that fits into a ball with the radius 2.</summary>
    public const double NoKnife = 3;

    /// <summary>
    /// The view at the beginning: in front, a little to the right, and from above. So much can be seen in both directions at least; a bulb is
    /// about 2.3 wide.
    /// </summary>
    public static Area Front { get; } = new(-2.6, -1.05, 0.4, 1.95);

    /// <summary>The camera from above, where all numbers lie as in the flat pictures.</summary>
    public static (double Direction, double Height) Top { get; } = (-Math.PI / 2, Math.PI / 2);

    /// <summary>The distance of the camera from the middle. From so far away, the front does not look much larger than the back.</summary>
    public const double Distance = 6;

    private const int MostLooks = 500;
    private const int LooksForCorners = 5;
    private const int LooksForShadow = 60;

    // From the camera: over the left shoulder.
    private static readonly Point3 s_lamp = new Point3(-0.5, 0.7, 0.6).Direction;

    private readonly (Point3 Right, Point3 Up, Point3 Back) _camera = CameraAt(view.X.High, view.Y.High);
    private readonly double _pixel = view.PixelStep(size);

    /// <summary>The directions to the right, up, and from the middle of the body to the camera.</summary>
    public static (Point3 Right, Point3 Up, Point3 Back) CameraAt(double direction, double height)
    {
        (double sin, double cos) = Math.SinCos(direction);
        (double sinUp, double cosUp) = Math.SinCos(height);
        return (new(-sin, cos, 0), new(-sinUp * cos, -sinUp * sin, cosUp), new(cosUp * cos, cosUp * sin, sinUp));
    }

    /// <summary>What can be seen at a place, or null beside the body.</summary>
    /// <param name="right">In pixels from the left edge. The middle of the first pixel is at 0.5.</param>
    /// <param name="down">In pixels from the upper edge.</param>
    public Seen? At(double right, double down)
    {
        Point3 from = Distance * _camera.Back;
        Point3 way = InSpace(new Point3((right - size.Width / 2.0) * _pixel, (size.Height / 2.0 - down) * _pixel, -Distance).Direction);

        // Everything is inside a ball with the radius 2. The ray begins where it meets this ball.
        double middle = -from.Dot(way), half = middle * middle - Distance * Distance + Body.Radius * Body.Radius;
        if (half <= 0)
        {
            return null;
        }

        half = Math.Sqrt(half);
        double far = middle - half;
        for (int look = 0; look < MostLooks && far < middle + half; look++)
        {
            Point3 place = from + far * way;
            (double away, double nearest) = Look(place);
            if (away < 0.5 * _pixel)
            {
                return Light(place, way, nearest);
            }

            far += away;
        }

        return null;
    }

    private (double Away, double Nearest) Look(Point3 place)
    {
        (double away, double nearest) = body.Look(place, steps);
        return (Math.Max(away, place.Z - knife), nearest);
    }

    private Seen Light(Point3 place, Point3 way, double nearest)
    {
        Point3 surface = place.Z > knife ? new Point3(0, 0, 1) : Surface(place);

        // In a corner, the body is closer than the way that a ray has gone from the surface. Little light comes there. The distance that the body
        // tells is about half of the real one.
        double reach = 0.0124 * Math.Sqrt(size.Height * _pixel), open = 0, share = 1, all = 0;
        for (int look = 1; look <= LooksForCorners; look++)
        {
            double far = reach * look * look;
            open += share * Math.Clamp(2 * Look(place + far * surface).Away / far, 0, 1);
            all += share;
            share *= 0.7;
        }

        open /= all;

        // The closer a ray to the lamp passes by the body, the darker is the shadow.
        Point3 lamp = InSpace(s_lamp);
        double shadow = 1, gone = 4 * _pixel;
        for (int look = 0; look < LooksForShadow && gone < 1.5 && shadow > 0.01; look++)
        {
            double away = Look(place + gone * lamp).Away;
            shadow = Math.Min(shadow, 12 * away / gone);
            gone += Math.Min(Math.Max(away, _pixel), 0.1); // not Clamp: in a very small picture, a pixel can be larger than 0.1
        }

        double facing = surface.Dot(lamp);
        Point3 mirrored = way - 2 * way.Dot(surface) * surface;
        return new Seen(
            0.25 * open + 0.95 * Math.Max(0, facing) * shadow * (0.4 + 0.6 * open),
            Math.Pow(Math.Max(0, mirrored.Dot(lamp)), 20) * shadow,
            nearest);
    }

    // The direction in which the body becomes further away most quickly, from four places around this one.
    private Point3 Surface(Point3 place)
    {
        double step = 0.7 * _pixel;
        Point3 sum = default;
        foreach (Point3 corner in (ReadOnlySpan<Point3>)[new(1, -1, -1), new(-1, -1, 1), new(-1, 1, -1), new(1, 1, 1)])
        {
            sum += Look(place + step * corner).Away * corner;
        }

        return sum.Length > 0 ? sum.Direction : _camera.Back;
    }

    private Point3 InSpace(Point3 seen) => seen.X * _camera.Right + seen.Y * _camera.Up + seen.Z * _camera.Back;
}

namespace Fractals.Core;

/// <summary>The size of a picture on the screen.</summary>
/// <param name="Width">Pixels from left to right.</param>
/// <param name="Height">Pixels from top to bottom.</param>
public readonly record struct PictureSize(int Width, int Height);

/// <summary>The part of the plane that a picture shows.</summary>
/// <remarks>
/// Places in the picture are given in pixels from the upper left corner, to the right and down, as browsers do. The middle of
/// the first pixel is at 0.5. In the plane y goes up.
/// </remarks>
/// <param name="X">The centre, to the right. It has many digits, otherwise a deep picture would jump while it is moved.</param>
/// <param name="Y">The centre, upwards.</param>
/// <param name="Width">How much of the plane fits between the left and the right edge.</param>
public sealed record View(TwoDoubles X, TwoDoubles Y, double Width)
{
    /// <summary>The width at a zoom of 1.</summary>
    public const double WidthAtZoom1 = 3;

    /// <summary>The Mandelbrot set can be enlarged 10 trillion times. Up to here the pictures have been compared with exact arithmetic.</summary>
    public const double DeepestZoom = 1e13;

    /// <summary>The smallest width that <see cref="Differences"/> can draw: a zoom of 10¹³.</summary>
    public const double DeepestWithDifferences = WidthAtZoom1 / DeepestZoom;

    // Between 1 and 2 the distance of two neighbouring floats is 2⁻²³. With exactly this distance, the middle of every pixel
    // would lie halfway between two floats, and two pixels at a time would be rounded to the same one. Hence 1 % more.
    private const double SmallestStepOfFloats = 1.01 / (1 << 23);

    /// <summary>
    /// The smallest width that the graphics card can draw without <see cref="Differences"/>. Below that, neighbouring pixels
    /// would get the same number, and the picture would fall into blocks.
    /// </summary>
    /// <param name="size">The size of the picture. The larger it is, the earlier the end.</param>
    public static double DeepestWithoutDifferences(PictureSize size) => size.Width * SmallestStepOfFloats;

    /// <summary>The smallest view in which a whole rectangle can be seen. In one direction there is usually more to see.</summary>
    /// <param name="xMin">The left edge of the rectangle.</param>
    /// <param name="yMin">Its lower edge.</param>
    /// <param name="xMax">Its right edge.</param>
    /// <param name="yMax">Its upper edge.</param>
    /// <param name="size">The size of the picture.</param>
    public static View Around(double xMin, double yMin, double xMax, double yMax, PictureSize size) =>
        new((xMin + xMax) / 2, (yMin + yMax) / 2, Math.Max(xMax - xMin, (yMax - yMin) * size.Width / size.Height));

    /// <summary>The smallest view in which a whole area can be seen.</summary>
    public static View Around(Area area, PictureSize size) => Around(area.XMin, area.YMin, area.XMax, area.YMax, size);

    /// <summary>How many times larger everything appears than with a width of 3.</summary>
    public double Zoom => WidthAtZoom1 / Width;

    /// <summary>
    /// After so many steps, a point counts as staying inside. The deeper the view, the longer the orbits next to the edge take
    /// until they flee, and with too few steps the edge becomes a black blot.
    /// </summary>
    public int StepLimit => 300 + (int)(500 * Math.Log10(Math.Max(1, Zoom)));

    /// <summary>The distance between two neighbouring pixels in the plane.</summary>
    /// <param name="size">The size of the picture.</param>
    public double PixelStep(PictureSize size) => Width / size.Width;

    /// <summary>The number that belongs to a place in the picture.</summary>
    /// <param name="right">Pixels from the left edge.</param>
    /// <param name="down">Pixels from the upper edge.</param>
    /// <param name="size">The size of the picture.</param>
    public (TwoDoubles X, TwoDoubles Y) At(double right, double down, PictureSize size)
    {
        TwoDoubles step = PixelStep(size);
        return (X + (right - size.Width / 2.0) * step, Y - (down - size.Height / 2.0) * step);
    }

    /// <summary>The view after zooming. The number below the pointer stays where it is.</summary>
    /// <param name="factor">2 shows everything twice as large, 0.5 half as large.</param>
    /// <param name="right">The pointer, in pixels from the left edge.</param>
    /// <param name="down">The pointer, in pixels from the upper edge.</param>
    /// <param name="size">The size of the picture.</param>
    /// <param name="deepest">The smallest width allowed: <see cref="DeepestWithDifferences"/> or <see cref="DeepestWithoutDifferences"/>.</param>
    public View ZoomAround(double factor, double right, double down, PictureSize size, double deepest)
    {
        (TwoDoubles x, TwoDoubles y) = At(right, down, size);
        View closer = this with { Width = Math.Max(deepest, Width / factor) };
        (TwoDoubles newX, TwoDoubles newY) = closer.At(right, down, size);
        return closer with { X = X + (x - newX), Y = Y + (y - newY) };
    }

    /// <summary>The view after dragging the picture. What was below the pointer stays below it.</summary>
    /// <param name="right">So many pixels to the right.</param>
    /// <param name="down">So many pixels down.</param>
    /// <param name="size">The size of the picture.</param>
    public View MoveBy(double right, double down, PictureSize size)
    {
        TwoDoubles step = PixelStep(size);
        return this with { X = X - right * step, Y = Y + down * step };
    }

    /// <summary>
    /// The same view, or the nearest one from which it is easy to find back: at most four times as wide as the beginning, and with
    /// a centre that can be seen at the beginning.
    /// </summary>
    /// <param name="home">The view at the beginning.</param>
    public View Near(View home)
    {
        double far = home.Width / 2;
        return new View(Hold(X, home.X.High, far), Hold(Y, home.Y.High, far), Math.Min(Width, 4 * home.Width));

        static TwoDoubles Hold(TwoDoubles value, double middle, double far) =>
            value.High > middle + far ? middle + far : value.High < middle - far ? middle - far : value;
    }

    /// <summary>True if nobody could tell the pictures of the two views apart. Zooming in and out again leads back only up to the last digit.</summary>
    /// <param name="other">The other view.</param>
    /// <param name="size">The size of both pictures.</param>
    public bool IsLike(View other, PictureSize size)
    {
        const double Unseen = 0.05; // of a pixel
        (double factor, double right, double up) = Within(other, size);
        return Math.Abs(right) < Unseen && Math.Abs(up) < Unseen && Math.Abs(factor - 1) * Math.Max(size.Width, size.Height) / 2 < Unseen;
    }

    /// <summary>
    /// Where a picture of this view has to be drawn within another view until the new picture is ready: enlarged by a factor, and
    /// moved by so many pixels to the right and up.
    /// </summary>
    /// <param name="other">The new view.</param>
    /// <param name="size">The size of both pictures.</param>
    public (double Factor, double Right, double Up) Within(View other, PictureSize size)
    {
        double step = other.PixelStep(size);
        return (Width / other.Width, (X - other.X).High / step, (Y - other.Y).High / step);
    }
}

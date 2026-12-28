namespace Fractals.Core.Recipes;

/// <summary>The shape of a picture, on the screen and when it is saved.</summary>
/// <param name="Right">So many parts from left to right.</param>
/// <param name="Up">So many parts from bottom to top.</param>
public readonly record struct Shape(int Right, int Up)
{
    /// <summary>The shape of all pictures in the chapters.</summary>
    public static Shape Usual => new(5, 3);

    /// <summary>All that can be chosen. The last one fills a phone.</summary>
    public static IReadOnlyList<Shape> All { get; } = [Usual, new(16, 9), new(1, 1), new(9, 16)];

    /// <summary>How many times wider than high it is.</summary>
    public double Ratio => (double)Right / Up;

    /// <summary>As people write it: 5:3.</summary>
    public string Key => $"{Right}:{Up}";

    /// <summary>The largest picture of this shape whose longer side has so many pixels.</summary>
    public PictureSize WithLongSide(int pixels) => Right >= Up
        ? new PictureSize(pixels, (int)Math.Round(pixels / Ratio))
        : new PictureSize((int)Math.Round(pixels * Ratio), pixels);
}

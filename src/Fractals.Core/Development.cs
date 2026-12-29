namespace Fractals.Core;

/// <summary>
/// A picture that has got its colours, but no pixels yet. It gives them in parts, because all pixels of a very large one would take too long and need
/// too much room at once.
/// </summary>
/// <param name="size">The size of the picture.</param>
/// <param name="paint">Writes the colours of some pixels.</param>
public sealed class Development(PictureSize size, Development.Painter paint)
{
    /// <summary>Writes the colours of some pixels that follow each other.</summary>
    /// <param name="first">The number of the first one, counted row by row from the top.</param>
    /// <param name="pixels">Gets one number for each pixel: red in the lowest eight bits, then green, blue, and 255, or 0 where nothing is.</param>
    public delegate void Painter(int first, Span<int> pixels);

    /// <summary>The size of the picture.</summary>
    public PictureSize Size { get; } = size;

    /// <summary>Colours complete rows.</summary>
    /// <param name="top">The number of the first one.</param>
    /// <param name="pixels">As in <see cref="Painter"/>.</param>
    public void Rows(int top, Span<int> pixels) => paint(top * Size.Width, pixels);

    /// <summary>Colours the whole picture.</summary>
    /// <param name="pixels">As in <see cref="Painter"/>. It may have more room than the picture needs.</param>
    public void All(Span<int> pixels) => paint(0, pixels[..(Size.Width * Size.Height)]);
}

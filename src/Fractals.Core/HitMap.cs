using System.Runtime.CompilerServices;

namespace Fractals.Core;

/// <summary>
/// A picture that counts how often each of its pixels is hit. It is like a photo with an open shutter: no single point can be seen, but
/// where many come by, it gets brighter.
/// </summary>
public sealed class HitMap
{
    private readonly int[] _counts;
    private readonly double _left;
    private readonly double _top;
    private readonly double _pixelsPerUnit;

    /// <summary>A picture without hits.</summary>
    /// <param name="view">The part of the plane.</param>
    /// <param name="size">The size of the picture.</param>
    public HitMap(View view, PictureSize size)
    {
        (View, Size) = (view, size);
        _counts = new int[size.Width * size.Height];
        _pixelsPerUnit = 1 / view.PixelStep(size);
        _left = view.X.High - size.Width / 2.0 / _pixelsPerUnit;
        _top = view.Y.High + size.Height / 2.0 / _pixelsPerUnit;
    }

    /// <summary>The part of the plane.</summary>
    public View View { get; }

    /// <summary>The size of the picture.</summary>
    public PictureSize Size { get; }

    /// <summary>The hits of each pixel, row by row from the top.</summary>
    public ReadOnlySpan<int> Counts => _counts;

    /// <summary>All of them together. What lands outside the picture does not count.</summary>
    public long Hits { get; private set; }

    /// <summary>Counts one more hit for the pixel at this place.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Hit(double x, double y)
    {
        double column = (x - _left) * _pixelsPerUnit;
        double row = (_top - y) * _pixelsPerUnit;
        if (column >= 0 && row >= 0 && column < Size.Width && row < Size.Height)
        {
            _counts[(int)row * Size.Width + (int)column]++;
            Hits++;
        }
    }

    /// <summary>Forgets all hits.</summary>
    public void Clear()
    {
        Array.Clear(_counts);
        Hits = 0;
    }
}

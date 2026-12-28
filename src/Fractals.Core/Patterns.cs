using System.Numerics;

namespace Fractals.Core;

/// <summary>The copies of well-known pictures that are not made of lines. For those, there is <see cref="LineRule"/>.</summary>
public static class Patterns
{
    /// <summary>Halfway to each corner: the whole triangle, half as large, in that corner.</summary>
    public static IReadOnlyList<Copy> Triangle(params IReadOnlyList<Complex> corners) => [.. corners.Select(corner => new Copy(0.5, corner / 2))];

    /// <summary>The first piece of the stem of the fern, from 0 to where the second one begins.</summary>
    public static Complex Shoot { get; } = new(0, 1.6);

    /// <summary>
    /// The fern by Michael Barnsley: the largest copy, the lowest leaf on the left, the lowest leaf on the right, and the lowest piece of the
    /// stem.
    /// </summary>
    /// <param name="w">By which number the largest copy is turned and shrunk. It has to be clearly shorter than 1.</param>
    public static IReadOnlyList<Copy> Fern(Complex w) =>
    [
        new(w, Shoot),
        Copy.FromParts(0.2, -0.26, 0.23, 0.22, 0, 1.6),
        Copy.FromParts(-0.15, 0.28, 0.26, 0.24, 0, 0.44),
        Copy.FromParts(0, 0, 0, Shoot.Imaginary / Height(w), 0, 0),
    ];

    // The highest place of the stem. The whole fern, squashed to a line, has to fill the first piece exactly, or the stem would have gaps.
    private static double Height(Complex w)
    {
        (Complex place, double highest) = (0, 0);
        for (int i = 0; i < 200; i++)
        {
            place = w * place + Shoot;
            highest = Math.Max(highest, place.Imaginary);
        }

        return highest;
    }
}

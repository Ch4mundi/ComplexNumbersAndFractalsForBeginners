using System.Numerics;

namespace Fractals.Core;

/// <summary>
/// Makes a smaller copy of a picture. A multiplication turns and shrinks it, and an addition moves it: z becomes Turn · z + Shift.
/// </summary>
/// <param name="Turn">The number by which every place is multiplied. If it is shorter than 1, the copy is smaller.</param>
/// <param name="Shift">The number that is added afterwards.</param>
/// <param name="Mirrored">
/// By which the mirrored picture is multiplied before it is added, too. Only together with it, a copy can be mirrored or squashed; a
/// multiplication alone does neither.
/// </param>
public readonly record struct Copy(Complex Turn, Complex Shift, Complex Mirrored = default)
{
    /// <summary>The copy whose rule is given in the usual way of books: x becomes xx · x + xy · y + right, y becomes yx · x + yy · y + up.</summary>
    public static Copy FromParts(double xx, double xy, double yx, double yy, double right, double up) => new(
        new Complex((xx + yy) / 2, (yx - xy) / 2),
        new Complex(right, up),
        new Complex((xx - yy) / 2, (yx + xy) / 2));

    /// <summary>The copy that puts the line from 0 to 1 between two other places.</summary>
    public static Copy OfLine(Complex from, Complex to) => new(to - from, from);

    /// <summary>Where a place of the picture lies in the copy.</summary>
    public Complex Of(Complex place) => Turn * place + Mirrored * Complex.Conjugate(place) + Shift;
}

using System.Numerics;

namespace Fractals.Core;

/// <summary>Numbers from a length and a direction.</summary>
public static class Polar
{
    /// <summary>
    /// The number with this direction and length. Sine and cosine of a quarter turn are only almost 1 and 0, but here the number i is
    /// exactly i.
    /// </summary>
    /// <param name="degrees">The direction: 0 is to the right, 90 is up. Any number of turns in both directions is allowed.</param>
    /// <param name="length">The length of the arrow.</param>
    public static Complex At(double degrees, double length = 1)
    {
        // "+ 0.0" turns -0 into 0. The direction of a number with the imaginary part -0 would be -0°.
        (double sin, double cos) = Math.SinCos(double.DegreesToRadians(degrees));
        return length * (degrees % 90 == 0 ? new Complex(Math.Round(cos) + 0.0, Math.Round(sin) + 0.0) : new Complex(cos, sin));
    }
}

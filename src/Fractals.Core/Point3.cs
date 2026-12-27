namespace Fractals.Core;

/// <summary>A point in space, or a direction.</summary>
/// <param name="X">To the right in the plane of the complex numbers, the real part.</param>
/// <param name="Y">Up in this plane, the imaginary part.</param>
/// <param name="Z">The height above the plane.</param>
public readonly record struct Point3(double X, double Y, double Z)
{
    /// <summary>The distance from 0.</summary>
    public double Length => Math.Sqrt(Dot(this));

    /// <summary>The same direction with the length 1.</summary>
    public Point3 Direction => 1 / Length * this;

    /// <summary>How much two directions agree: 1 for the same one, 0 for a right angle, both with the length 1.</summary>
    public double Dot(Point3 other) => X * other.X + Y * other.Y + Z * other.Z;

    public static Point3 operator +(Point3 a, Point3 b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);

    public static Point3 operator -(Point3 a, Point3 b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);

    public static Point3 operator *(double factor, Point3 a) => new(factor * a.X, factor * a.Y, factor * a.Z);
}

using System.Numerics;

namespace Fractals.Core.Tests;

public class PolarTests
{
    [TestCase(0, 3, 0)]
    [TestCase(90, 0, 3)]
    [TestCase(180, -3, 0)]
    [TestCase(270, 0, -3)]
    [TestCase(-90, 0, -3)]
    [TestCase(450, 0, 3)]
    public void QuarterTurnsAreExact(double degrees, double real, double imaginary) =>
        Assert.That(Polar.At(degrees, 3), Is.EqualTo(new Complex(real, imaginary)));

    [Test]
    public void LengthAndDirectionComeBack()
    {
        for (int degrees = -179; degrees < 180; degrees++)
        {
            Complex number = Polar.At(degrees, 2.5);

            Assert.That(number.Magnitude, Is.EqualTo(2.5).Within(1e-12), $"{degrees}°");
            Assert.That(double.RadiansToDegrees(number.Phase), Is.EqualTo(degrees).Within(1e-10), $"{degrees}°");
        }
    }

    [Test]
    public void TheExampleOfChapterTwo() =>
        Assert.That((Polar.At(30, 2) - new Complex(1.7320508075688772, 1)).Magnitude, Is.LessThan(1e-14));
}

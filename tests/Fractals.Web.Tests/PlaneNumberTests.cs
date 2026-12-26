using System.Numerics;
using Fractals.Web.Client.Controls;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Tests;

/// <summary>Complex numbers as people write them. The spaces around plus and minus do not break, here they are normal ones.</summary>
public class PlaneNumberTests
{
    [TestCase(0, 0, "0")]
    [TestCase(1, 0, "1")]
    [TestCase(0, 1, "i")]
    [TestCase(0, -1, "−i")]
    [TestCase(2, 3, "2 + 3i")]
    [TestCase(2, -3, "2 − 3i")]
    [TestCase(-1.5, -1, "−1.5 − i")]
    [TestCase(-1.5, 1, "−1.5 + i")]
    [TestCase(0, -2.25, "−2.25i")]
    [TestCase(0.004, -0.004, "0", TestName = "Too small to be seen")]
    [TestCase(-0.004, 0, "0", TestName = "No -0")]
    [TestCase(-0.004, 1.004, "i", TestName = "1.004 is written as i, not as 1i")]
    [TestCase(-0.004, -0.996, "−i")]
    [TestCase(3, -0.004, "3", TestName = "No \"3 - 0i\"")]
    [TestCase(0.005, 0.125, "0.01 + 0.13i", TestName = "Halves are rounded up, as at school")]
    [TestCase(9999, 0, "9999")]
    [TestCase(1e6, -12_345.5, "1,000,000 − 12,345.5i")]
    public void NumbersInEnglish(double real, double imaginary, string expected) =>
        Assert.That(PlaneNumber.Write(Lang.En, new Complex(real, imaginary)).Replace('\u00A0', ' '), Is.EqualTo(expected));

    [TestCase(-1.5, -1, "−1,5 − i")]
    [TestCase(0.25, 0.5, "0,25 + 0,5i")]
    [TestCase(1e6, 0, "1.000.000")]
    public void NumbersInGerman(double real, double imaginary, string expected) =>
        Assert.That(PlaneNumber.Write(Lang.De, new Complex(real, imaginary)).Replace('\u00A0', ' '), Is.EqualTo(expected));

    [Test]
    public void TheNumberOfDecimalsCanBeChosen()
    {
        Assert.That(PlaneNumber.Write(Lang.En, new Complex(1.23456, 0), decimals: 4), Is.EqualTo("1.2346"));
        Assert.That(PlaneNumber.Write(Lang.En, new Complex(1.23456, 0), decimals: 0), Is.EqualTo("1"));
    }

    [Test]
    public void ANumberStaysOnOneLine() =>
        Assert.That(PlaneNumber.Write(Lang.En, new Complex(2, 3)) + PlaneNumber.WriteTurned(Lang.De, new Complex(2, 3)), Does.Not.Contain(' '));

    [TestCase(2, 3, "3.61 at 56°")]
    [TestCase(5, 0, "5 at 0°")]
    [TestCase(0, -1, "1 at 270°")]
    [TestCase(1, -0.001, "1 at 0°", TestName = "Never 360 degrees")]
    [TestCase(0, 0, "0")]
    [TestCase(-0.001, 0, "0")]
    public void LengthAndDirection(double real, double imaginary, string expected) =>
        Assert.That(PlaneNumber.WriteTurned(Lang.En, new Complex(real, imaginary)).Replace('\u00A0', ' '), Is.EqualTo(expected));

    [TestCase(1, 0, 0)]
    [TestCase(-1, 0, 180)]
    [TestCase(0, -1, 270)]
    [TestCase(2, -1, 333.435)]
    public void DirectionsAreAlwaysCountedToTheLeft(double real, double imaginary, double degrees) =>
        Assert.That(double.RadiansToDegrees(PlaneNumber.Direction(new Complex(real, imaginary))), Is.EqualTo(degrees).Within(0.001));

    [Test]
    public void LengthAndDirectionInGerman() =>
        Assert.That(PlaneNumber.WriteTurned(Lang.De, new Complex(2, 3)).Replace('\u00A0', ' '), Is.EqualTo("3,61 bei 56°"));

    [TestCase(2, 1, true, "(2 + i)")]
    [TestCase(-1, 2, false, "(−1 + 2i)")]
    [TestCase(-3, 0, true, "−3")]
    [TestCase(-3, 0, false, "(−3)")]
    [TestCase(0, -1, false, "(−i)")]
    [TestCase(0, 2, false, "2i")]
    [TestCase(4, 0, false, "4")]
    [TestCase(0, 0, false, "0")]
    [TestCase(1, 0.001, false, "1", TestName = "What is rounded away needs no brackets")]
    public void BracketsOnlyWhereTheyAreNeeded(double real, double imaginary, bool isFirst, string expected) =>
        Assert.That(PlaneNumber.WriteInside(Lang.En, new Complex(real, imaginary), isFirst).Replace('\u00A0', ' '), Is.EqualTo(expected));

    [Test]
    public void NoDirectionIsMinusZero()
    {
        Assert.That(PlaneNumber.WriteDirection(Lang.En, new Complex(3, -0.0)), Is.EqualTo("0°"));
        Assert.That(PlaneNumber.WriteDirection(Lang.En, Core.Polar.At(360, 3)), Is.EqualTo("0°"));
        Assert.That(PlaneNumber.WriteDirection(Lang.En, new Complex(3, -1e-17)), Is.EqualTo("0°"));
    }
}

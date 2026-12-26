using System.Numerics;

namespace Fractals.Core.Tests;

public class JuliaSetTests
{
    // Every c that a ring can reach. Below the number line, everything is a mirror image. How many of them flee has been calculated once with
    // exact numbers.
    [Test]
    public void EveryFlightIsNoticed()
    {
        (int flee, int stay) = (0, 0);
        for (int i = -200; i <= 200; i++)
        {
            for (int j = 0; j <= 200; j++)
            {
                Complex c = new(i / 100.0, j / 100.0);
                if (i * i + j * j > 200 * 200)
                {
                    continue;
                }

                if (JuliaSet.StepsUntilZeroFlees(Family.Mandelbrot, c) is null)
                {
                    stay++;
                }
                else
                {
                    flee++;
                }
            }
        }

        Assert.That((flee, stay), Is.EqualTo((55_350, 7_665)));
    }

    [TestCase(0, 0, null)]
    [TestCase(0.25, 0, null)]
    [TestCase(-2, 0, null)]
    [TestCase(0, 1, null)]
    [TestCase(0.26, 0, 30)]
    [TestCase(1, 0, 3)] // 1, 2, 5
    [TestCase(3, 0, 1)]
    public void ThePathFromZeroIsCounted(double x, double y, int? steps) =>
        Assert.That(JuliaSet.StepsUntilZeroFlees(Family.Mandelbrot, new Complex(x, y)), Is.EqualTo(steps));

    // If the picture is dust, a start must not count as staying only because it takes long. Where 0 does not decide, nobody knows.
    [Test]
    public void OnlyRulesWithoutAFoldCanPromiseDust()
    {
        Assert.That(JuliaSet.IsDust(Family.Mandelbrot, 1), Is.True);
        Assert.That(JuliaSet.IsDust(Family.Mandelbrot, -1), Is.False);
        Assert.That(JuliaSet.IsDust(Family.WithPower(3), 2), Is.True);
        Assert.That(JuliaSet.IsDust(Family.BurningShip, 2), Is.False);
        Assert.That(JuliaSet.IsDust(Family.Tricorn, 2), Is.False);
    }
}

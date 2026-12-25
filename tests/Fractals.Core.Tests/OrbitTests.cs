using System.Numerics;

namespace Fractals.Core.Tests;

public class OrbitTests
{
    private static readonly Complex I = Complex.ImaginaryOne;

    [Test]
    public void Orbit_of_i_ends_in_a_circle_of_two_points()
    {
        Complex[] points = Orbit.Points(Family.Mandelbrot, 0, I, 6);

        Assert.That(points, Is.EqualTo(new[] { 0, I, -1 + I, -I, -1 + I, -I }));
    }

    [Test]
    public void Orbit_of_minus_1_jumps_back_and_forth()
    {
        Complex[] points = Orbit.Points(Family.Mandelbrot, 0, -1, 4);

        Assert.That(points, Is.EqualTo(new Complex[] { 0, -1, 0, -1 }));
    }

    [Test]
    public void Orbit_of_a_Julia_picture_starts_at_the_point()
    {
        Complex[] points = Orbit.Points(Family.Mandelbrot, new Complex(1, 1), 1, 3);

        Assert.That(points, Is.EqualTo(new[] { new Complex(1, 1), new Complex(1, 2), new Complex(-2, 4) }));
    }

    [Test]
    public void Orbit_that_flees_ends_before_its_numbers_overflow()
    {
        Complex[] points = Orbit.Points(Family.Mandelbrot, 0, 1, 100);

        Assert.That(points, Has.Length.InRange(8, 20));
        Assert.That(points, Has.All.Matches<Complex>(Complex.IsFinite));
    }

    // Worked out by hand: (1 + 2i)³ = -11 - 2i, (1 + 2i)⁴ = -7 - 24i.
    [TestCase(2, -3, 4)]
    [TestCase(3, -11, -2)]
    [TestCase(4, -7, -24)]
    public void Power_multiplies_z_by_itself(int power, double x, double y)
    {
        Assert.That(Family.WithPower(power).Next(new Complex(1, 2), 0), Is.EqualTo(new Complex(x, y)));
    }

    [Test]
    public void Every_power_equals_repeated_multiplication([Range(2, 8)] int power)
    {
        Complex z = new(0.9, -0.7), c = new(0.3, 0.4);
        Complex expected = Enumerable.Repeat(z, power).Aggregate((a, b) => a * b) + c;

        Complex next = Family.WithPower(power).Next(z, c);

        Assert.That(Complex.Abs(next - expected), Is.LessThan(1e-15));
        Assert.That(Family.WithPower(power).Power, Is.EqualTo(power));
    }

    // Squared, 1 + 2i and -1 - 2i give -3 + 4i, the other two -3 - 4i. The ship folds all four onto 1 + 2i, the tricorn swaps
    // up and down.
    [TestCase(1, 2, 4, 4, -4)]
    [TestCase(-1, 2, -4, 4, 4)]
    [TestCase(-1, -2, 4, 4, -4)]
    [TestCase(1, -2, -4, 4, 4)]
    public void Burning_ship_and_tricorn_fold_before_they_square(double x, double y, double mandelbrot, double ship, double tricorn)
    {
        Complex z = new(x, y), c = new(10, 20);

        Assert.That(Family.Mandelbrot.Next(z, c), Is.EqualTo(new Complex(7, 20 + mandelbrot)));
        Assert.That(Family.BurningShip.Next(z, c), Is.EqualTo(new Complex(7, 20 + ship)));
        Assert.That(Family.Tricorn.Next(z, c), Is.EqualTo(new Complex(7, 20 + tricorn)));
    }

    [TestCase(1)]
    [TestCase(9)]
    public void Other_powers_are_rejected(int power)
    {
        Assert.That(() => Family.WithPower(power), Throws.TypeOf<ArgumentOutOfRangeException>());
    }

    [TestCase(0, 0, 1)]
    [TestCase(0.25, 0, 1)] // creeps towards 0.5
    [TestCase(-2, 0, 1)] // 0, -2, 2, 2, 2
    [TestCase(-1, 0, 2)]
    [TestCase(0, 1, 2)]
    [TestCase(-0.1226, 0.7449, 3)]
    [TestCase(-1.7549, 0, 3)]
    [TestCase(-1.3107, 0, 4)]
    [TestCase(-0.5044, 0.5628, 5)]
    public void Circle_length(double x, double y, int expected)
    {
        Assert.That(Orbit.CircleLength(Family.Mandelbrot, 0, new Complex(x, y)), Is.EqualTo(expected));
    }

    [TestCase(1, 0)] // flees
    [TestCase(0.26, 0)] // flees after 30 steps
    [TestCase(-1.9, 0)] // stays, and never repeats
    public void No_circle(double x, double y)
    {
        Assert.That(Orbit.CircleLength(Family.Mandelbrot, 0, new Complex(x, y)), Is.Null);
    }

    [Test]
    public void Circles_exist_for_every_member_of_the_family()
    {
        Assert.That(Orbit.CircleLength(Family.Tricorn, 0, -1), Is.EqualTo(2));
        Assert.That(Orbit.CircleLength(Family.BurningShip, 0, -1), Is.EqualTo(2));
        // z³ + c with c = i: 0, i, -i + i = 0
        Assert.That(Orbit.CircleLength(Family.WithPower(3), 0, I), Is.EqualTo(2));
    }

    [Test]
    public void Circle_longer_than_allowed_is_not_found()
    {
        Complex c = new(-0.1226, 0.7449);

        Assert.That(Orbit.CircleLength(Family.Mandelbrot, 0, c, longest: 2), Is.Null);
    }
}

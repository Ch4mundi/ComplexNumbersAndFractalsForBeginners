using System.Numerics;

namespace Fractals.Core.Tests;

public class EscapeTests
{
    private static readonly Dictionary<string, Family> Families = new()
    {
        ["z²"] = Family.Mandelbrot,
        ["z³"] = Family.WithPower(3),
        ["z⁸"] = Family.WithPower(8),
        ["ship"] = Family.BurningShip,
        ["tricorn"] = Family.Tricorn,
    };

    // 0, 1, 2, 5: the third step is the first that leads further away than 2.
    [Test]
    public void One_flees_after_3_steps()
    {
        Assert.That(Escape.Count(Family.Mandelbrot, 0, 1, 1000), Is.EqualTo(3));
    }

    [TestCase(-2, 0)]
    [TestCase(0, 1)]
    [TestCase(0.25, 0)]
    [TestCase(0, 0)]
    [TestCase(-1, 0)]
    public void Some_points_never_flee(double x, double y)
    {
        Assert.That(Escape.Count(Family.Mandelbrot, 0, new Complex(x, y), 100_000), Is.EqualTo(100_000));
    }

    // The digits of pi, at the tip of the heart.
    [TestCase(0.01, 30)]
    [TestCase(0.0001, 312)]
    [TestCase(0.000001, 3140)]
    public void Steps_next_to_the_tip_of_the_heart(double distance, int expected)
    {
        Assert.That(Escape.Count(Family.Mandelbrot, 0, 0.25 + distance, 10_000), Is.EqualTo(expected));
    }

    [Test]
    public void The_limit_ends_the_search()
    {
        Assert.That(Escape.Count(Family.Mandelbrot, 0, 0.2501, 311), Is.EqualTo(311));
        Assert.That(Escape.Count(Family.Mandelbrot, 0, 0.2501, 313), Is.EqualTo(312));
        Assert.That(Escape.Count(Family.Mandelbrot, 0, 1, 0), Is.Zero);
    }

    [Test]
    public void A_start_further_away_than_2_needs_no_step()
    {
        Assert.That(Escape.Count(Family.Mandelbrot, new Complex(2, 0.1), 0, 1000), Is.Zero);
        Assert.That(Escape.Count(Family.Mandelbrot, 2, 0, 1000), Is.EqualTo(1));
    }

    [Test]
    public void The_Mandelbrot_set_has_the_right_area()
    {
        const int Points = 600;
        int inside = Grid(-2, -1.25, 2.5, Points).Count(c => Escape.Count(Family.Mandelbrot, 0, c, 1000) == 1000);

        Assert.That(inside * 2.5 * 2.5 / (Points * Points), Is.EqualTo(1.51).Within(0.01));
    }

    // The orbit of 0 goes to c first. The one that starts there is counted without the shortcut for heart and circle.
    [Test]
    public void The_shortcut_for_heart_and_circle_changes_no_count()
    {
        foreach (Complex c in Grid(-2.1, -1.3, 2.6, 180))
        {
            int complete = 1 + Escape.Count(Family.Mandelbrot, c, c, 1999);

            Assert.That(Escape.Count(Family.Mandelbrot, 0, c, 2000), Is.EqualTo(complete), $"c = {c}");
        }
    }

    // This c lies in the heart. All other rules, and most other starts, flee from there.
    [Test]
    public void The_shortcut_is_only_for_z_squared_starting_at_0()
    {
        Complex c = new(-0.6, 0.4);

        Assert.That(Escape.Count(Family.Mandelbrot, 0, c, 1000), Is.EqualTo(1000));
        Assert.That(Escape.Count(Family.Mandelbrot, new Complex(1.5, 1), c, 1000), Is.LessThan(10));
        Assert.That(Escape.Count(Family.WithPower(3), 0, c, 1000), Is.LessThan(10));
        Assert.That(Escape.Count(Family.BurningShip, 0, c, 1000), Is.LessThan(10));
        Assert.That(Escape.Count(Family.Tricorn, 0, c, 1000), Is.LessThan(10));
    }

    // Straight from far away towards the edge, through several bands. The curve gets steep there, so a large difference alone
    // says nothing. But looked at ever more closely, it disappears if the curve is only steep, and stays if it jumps.
    [Test]
    public void Smooth_has_no_jump([Values("z²", "z³", "z⁸", "ship", "tricorn")] string name, [Values(0.3, 1.1, 2.5)] double angle)
    {
        const int Points = 20_000;
        const double Tolerance = 1e-4;
        Family family = Families[name];
        Complex direction = Complex.FromPolarCoordinates(1, angle);
        double Value(double distance) => Escape.Smooth(family, 0, direction * distance, 1000) ?? 1000;

        double far = 3;
        for (int i = 1; i <= Points && Value(far) < 5; i++)
        {
            double near = 3 - 3.0 * i / Points;
            (double left, double right) = (near, far);
            while (right - left > 1e-13 && Math.Abs(Value(right) - Value(left)) > Tolerance)
            {
                double middle = (left + right) / 2;
                bool jumpIsOnTheRight = Math.Abs(Value(right) - Value(middle)) > Math.Abs(Value(middle) - Value(left));
                (left, right) = jumpIsOnTheRight ? (middle, right) : (left, middle);
            }

            Assert.That(Value(right), Is.EqualTo(Value(left)).Within(Tolerance), $"at distance {left}");
            far = near;
        }

        Assert.That(Value(far), Is.GreaterThanOrEqualTo(5), "the line should cross several bands");
    }

    [Test]
    public void Smooth_is_null_exactly_where_the_count_reaches_the_limit_and_close_to_it_elsewhere()
    {
        List<double> differences = [];
        foreach (Complex c in Grid(-2.2, -1.5, 3, 200))
        {
            int count = Escape.Count(Family.Mandelbrot, 0, c, 500);
            double? smooth = Escape.Smooth(Family.Mandelbrot, 0, c, 500);

            Assert.That(smooth is null, Is.EqualTo(count == 500), $"c = {c}");
            if (smooth is not null)
            {
                differences.Add(smooth.Value - count);
            }
        }

        // Only next to c = -2, where orbits flee very slowly, it is up to a few steps more.
        Assert.That(differences.Min(), Is.GreaterThan(-1.5));
        Assert.That(differences.Count(d => d < 0.5), Is.GreaterThan(0.94 * differences.Count));
        Assert.That(differences.Max(), Is.LessThan(5));
    }

    [Test]
    public void Smooth_of_a_far_start_is_negative()
    {
        // 256 = 2⁸ is what becomes of 2 after three times squaring.
        Assert.That(Escape.Smooth(Family.Mandelbrot, 256, 0, 100), Is.EqualTo(-3).Within(1e-12));
        Assert.That(Escape.Smooth(Family.Mandelbrot, 2.0001, 0, 100), Is.EqualTo(0).Within(1e-3));
    }

    // In a Julia picture every orbit outside of the circle with radius 2 has 0 steps. There must be no edge around it.
    [Test]
    public void Smooth_has_no_edge_around_a_Julia_picture()
    {
        double Slope(double distance) =>
            (Escape.Smooth(Family.Mandelbrot, distance + 0.01, 0.3, 100) - Escape.Smooth(Family.Mandelbrot, distance - 0.01, 0.3, 100)) / 0.02 ?? 0;

        Assert.That(Slope(2.05), Is.EqualTo(Slope(1.95)).Within(15).Percent);
        Assert.That(Slope(2.05), Is.LessThan(-0.5));
    }

    // z² - 6 leads from 3 to 3, although 3 is further away than 2.
    [Test]
    public void Smooth_ends_even_if_c_is_too_far_away()
    {
        Assert.That(Escape.Smooth(Family.Mandelbrot, 3, -6, 100), Is.Null);
    }

    private static IEnumerable<Complex> Grid(double left, double bottom, double size, int points) =>
        from row in Enumerable.Range(0, points)
        from column in Enumerable.Range(0, points)
        select new Complex(left + (column + 0.5) * size / points, bottom + (row + 0.5) * size / points);
}

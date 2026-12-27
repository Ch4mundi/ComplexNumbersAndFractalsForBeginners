using System.Numerics;

namespace Fractals.Core.Tests;

public sealed class BodyTests
{
    // Seeded, so that a failure can be repeated.
    private static IEnumerable<Point3> Places(int count, double radius, int seed = 10)
    {
        Random random = new(seed);
        while (count > 0)
        {
            Point3 place = radius * new Point3(2 * random.NextDouble() - 1, 2 * random.NextDouble() - 1, 2 * random.NextDouble() - 1);
            if (place.Length < radius)
            {
                count--;
                yield return place;
            }
        }
    }

    // Chapter 10 says it: whoever cuts the body with the power 2 at height 0 finds the Mandelbrot set.
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(8)]
    public void At_height_0_the_bulb_is_the_flat_picture(int power)
    {
        const int Steps = 12;
        int inside = 0;
        foreach (Point3 place in Places(4_000, 1.6).Select(place => place with { Z = 0 }))
        {
            // The path of the bulb is at c after one step, as that of the flat picture, which only stops one step earlier.
            bool stays = Escape.Count(Family.WithPower(power), 0, new Complex(place.X, place.Y), Steps + 1) == Steps + 1;
            Assert.That(new Mandelbulb(power).Has(place, Steps), Is.EqualTo(stays), $"{place}");
            inside += stays ? 1 : 0;
        }

        Assert.That(inside, Is.InRange(500, 3_500));
    }

    [TestCase(-0.12, 0.75)]
    [TestCase(-1, 0)]
    [TestCase(0.28, 0.53)]
    public void At_height_0_the_Julia_body_is_the_flat_Julia_picture(double real, double imaginary)
    {
        const int Steps = 25;
        Complex c = new(real, imaginary);
        int inside = 0;
        foreach (Point3 place in Places(4_000, 1.6).Select(place => place with { Z = 0 }))
        {
            bool stays = Escape.Count(Family.Mandelbrot, new Complex(place.X, place.Y), c, Steps + 1) == Steps + 1;
            Assert.That(new JuliaBody(c).Has(place, Steps), Is.EqualTo(stays), $"{place}");
            inside += stays ? 1 : 0;
        }

        Assert.That(inside, Is.InRange(200, 3_500));
    }

    private static readonly Body[] s_bodies =
        [new Mandelbulb(2), new Mandelbulb(3), new Mandelbulb(5), new Mandelbulb(8), new Mandelbulb(10), new JuliaBody(0), new JuliaBody(new(-0.12, 0.75)), new JuliaBody(new(0.4, 0.3))];

    // A ray goes as far as the body allows without looking. If this were too far, it would go through a thin wall.
    [Test]
    public void The_body_is_not_closer_than_it_says([ValueSource(nameof(s_bodies))] Body body, [Values(2, 3, 12)] int steps)
    {
        Point3[] around = [.. Places(20, 1, seed: 3)];
        double sum = 0;
        int count = 0, wrong = 0;
        foreach (Point3 place in Places(3_000, 1.5))
        {
            double away = body.Look(place, steps).Away;
            if (away > 0)
            {
                wrong += around.Count(way => body.Has(place + away * way, steps));
                sum += away;
                count++;
            }
        }

        // Near the axis of a bulb, neighbours are torn apart, and no formula with only the length can know it.
        Assert.That(wrong / (20.0 * count), body is JuliaBody ? Is.Zero : Is.LessThan(0.002));

        // If it said almost nothing, it would always be right, and every ray would take forever.
        Assert.That(sum / count, Is.GreaterThan(0.1));
    }

    // Nor does it say "almost touching" where there is nothing: no stick grows out of the poles.
    [TestCase(2, 0.5)]
    [TestCase(8, 1.1)]
    public void There_is_room_above_the_poles(int power, double height)
    {
        Mandelbulb bulb = new(power);
        for (double z = height + 0.1; z < 1.5; z += 0.01)
        {
            Assert.That(bulb.Look(new(0.003, 0.002, z), 12).Away, Is.GreaterThan(0.02), $"{z}");
        }
    }

    [Test]
    public void After_one_step_the_bulb_is_a_ball()
    {
        Assert.That(new Mandelbulb(8).Has(new(1.1, 1.2, 1.1), 1), Is.True);
        Assert.That(new Mandelbulb(8).Look(new(0, 0, 3), 1), Is.EqualTo((1.0, 2.0)));
        Assert.That(new Mandelbulb(8).Has(default, 100), Is.True);
    }

    [Test]
    public void More_steps_only_take_away()
    {
        foreach (Body body in s_bodies)
        {
            Assert.That(Places(500, 1.5).Where(place => body.Has(place, 6)).All(place => body.Has(place, 5)), Is.True, body.ToString());
        }
    }

    // Longitude 20°, latitude 25° and the length 1.1 become 60°, 75° and 1.331.
    [Test]
    public void A_power_multiplies_both_angles()
    {
        Point3 raised = Mandelbulb.Raise(At(1.1, 20, 25), 3), expected = At(1.331, 60, 75);
        Assert.That((raised - expected).Length, Is.LessThan(1e-12));

        static Point3 At(double length, double longitude, double latitude)
        {
            (double a, double b) = (double.DegreesToRadians(longitude), double.DegreesToRadians(latitude));
            return length * new Point3(Math.Cos(b) * Math.Cos(a), Math.Cos(b) * Math.Sin(a), Math.Sin(b));
        }
    }

    // The colour comes from here: for this start, the path 1.5, then 1.25, 0.5625 and so on is closest to 0 at the second number.
    [Test]
    public void How_close_a_path_comes_to_0()
    {
        Assert.That(new JuliaBody(-1).Look(new(1.5, 0, 0), 2).Nearest, Is.EqualTo(0.5625).Within(1e-12));
        Assert.That(new JuliaBody(-1).Look(new(1.5, 0, 0), 1).Nearest, Is.EqualTo(1.25).Within(1e-12));
    }
}

using System.Numerics;

namespace Fractals.Core.Tests;

public class NewtonTests
{
    private static readonly Complex[] Square = [1, -1];
    private static readonly Complex[] Cube = [1, Polar.At(120), Polar.At(240)];

    // Three solutions for which a path from the middle returns after exactly three steps.
    private static readonly Complex[] WithBlack = [-1, 1, new(0, 2.9380691373730667)];

    // The rule needs only the solutions. For z² = 1 and z³ = 1, everybody can look up how it is usually written.
    [Test]
    public void The_next_guess_is_the_one_from_the_textbook()
    {
        foreach (Complex z in Places(0.31))
        {
            Assert.That((Newton.Next(z, Square)!.Value - (z + 1 / z) / 2).Magnitude, Is.LessThan(1e-9 * (1 + 1 / z.Magnitude)));
            Assert.That((Newton.Next(z, Cube)!.Value - (2 * z + 1 / (z * z)) / 3).Magnitude, Is.LessThan(1e-9 * (1 + 1 / (z * z).Magnitude)));
        }
    }

    // Close to a solution, Newton's step leads there nearly exactly. So half of it halves the distance, and 1.7 of it goes too far by 0.7.
    [TestCase(0.5, 0.5)]
    [TestCase(1, 0)]
    [TestCase(1.7, -0.7)]
    [TestCase(1.9, -0.9)]
    public void Steps_of_another_length_leave_another_share_of_the_distance(double length, double left)
    {
        foreach (Complex solution in Cube)
        {
            Complex far = new(3e-5, -2e-5), z = Newton.NextWith(length, solution + far, Cube)!.Value;
            Assert.That(((z - solution) / far - left).Magnitude, Is.LessThan(1e-3));
        }
    }

    [Test]
    public void Steps_of_another_length_find_the_solutions_more_slowly()
    {
        foreach (Complex start in Places(0.43))
        {
            Assert.That(Newton.FindWith(1, start, 200, Cube), Is.EqualTo(Newton.Find(start, 200, Cube)));
            Assert.That(Newton.FindWith(2, start, 1000, Cube), Is.Null, "from 2 on, no path comes to rest");
        }

        double with(double length) => Places(0.43).Average(start => Newton.FindWith(length, start, 200, Cube)!.Value.Steps);
        Assert.That(with(0.5), Is.GreaterThan(1.5 * with(1)));
        Assert.That(with(1.7), Is.GreaterThan(1.5 * with(1)));

        // After so many steps, 0.9 of the distance have been left often enough: 0.9^n < 0.001.
        Assert.That(Newton.FindWith(1.9, 1.01, 200, Cube)!.Value.Steps, Is.InRange(20, 24));
    }

    [Test]
    public void For_any_three_solutions_it_is_z_minus_f_through_its_slope()
    {
        Complex[] solutions = [new(-0.7, -0.2), new(1.1, 0.4), new(0.3, 1.3)];
        foreach (Complex z in Places(0.37))
        {
            (Complex a, Complex b, Complex c) = (z - solutions[0], z - solutions[1], z - solutions[2]);
            Complex expected = z - a * b * c / (a * b + b * c + c * a);
            Assert.That((Newton.Next(z, solutions)!.Value - expected).Magnitude, Is.LessThan(1e-9 * (1 + expected.Magnitude)));
        }
    }

    [Test]
    public void From_a_solution_it_goes_nowhere_and_from_the_middle_of_the_cube_there_is_no_step()
    {
        Assert.That(Cube.Select(solution => Newton.Next(solution, Cube)), Is.EqualTo(Cube.Select(solution => (Complex?)solution)));
        Assert.That(Newton.Next(0, Cube), Is.Null);
        Assert.That(Newton.Next(0, Square), Is.Null);
        Assert.That(Newton.Find(0, 100, Cube), Is.Null);
        Assert.That(Newton.Find(Complex.ImaginaryOne, 100, Square), Is.Null, "i, 0, and then nothing");
    }

    [Test]
    public void With_two_solutions_every_start_finds_the_nearer_one()
    {
        foreach (Complex z in Places(0.13))
        {
            Assert.That(Newton.Find(z, 100, Square)?.Solution, Is.EqualTo(z.Real > 0 ? 0 : 1), $"{z}");
        }
    }

    [Test]
    public void Steps_are_counted_until_the_solution_is_closer_than_a_thousandth()
    {
        Assert.That(Newton.Find(1, 100, Cube), Is.EqualTo(new Found(0, 0, 0)));
        foreach (Complex start in Places(0.29))
        {
            Found found = Newton.Find(start, 100, Cube)!.Value;
            Complex z = start, before = start;
            for (int i = 0; i < found.Steps; i++)
            {
                (before, z) = (z, Newton.Next(z, Cube)!.Value);
            }

            Assert.That((z - Cube[found.Solution]).Magnitude, Is.LessThan(0.001));
            Assert.That(Cube.Min(solution => (before - solution).Magnitude), Is.GreaterThanOrEqualTo(0.001));
            Assert.That(Newton.Find(start, found.Steps, Cube), Is.Null, "one step fewer is not enough");
            Assert.That(found.Smooth, Is.InRange(found.Steps - 1, found.Steps));
        }
    }

    // Between two starts that need n and n + 1 steps, there must be no edge in the colours.
    [Test]
    public void The_steps_with_decimals_do_not_jump()
    {
        int changes = 0;
        Found before = Newton.Find(1.2, 100, Cube)!.Value;
        for (double x = 1.2; x < 60; x *= 1.00001)
        {
            Found now = Newton.Find(x, 100, Cube)!.Value;
            Assert.That(Math.Abs(now.Smooth - before.Smooth), Is.LessThan(0.001), $"at {x}");
            changes += now.Steps == before.Steps ? 0 : 1;
            before = now;
        }

        Assert.That(changes, Is.GreaterThan(5));
    }

    [Test]
    public void A_path_that_finds_nothing_ends_in_a_loop()
    {
        Complex middle = Newton.Middle(WithBlack);
        Assert.That((middle - new Complex(0, 0.97935637912)).Magnitude, Is.LessThan(1e-10));
        Assert.That(Newton.Find(middle, 5000, WithBlack), Is.Null);
        Assert.That(Newton.LoopLength(middle, 5000, WithBlack), Is.EqualTo(3));
        Assert.That(Newton.LoopLength(middle + 0.02, 5000, WithBlack), Is.EqualTo(3), "and so do its neighbours");
        Assert.That(Newton.LoopLength(new Complex(2, 1), 5000, WithBlack), Is.Null, "this one finds a solution");
        Assert.That(Newton.LoopLength(0, 5000, Cube), Is.Null, "and this one cannot go on");
    }

    // The three steps from the middle, with numbers from a calculation with 16 digits in another language.
    [Test]
    public void The_whole_loop_from_the_middle()
    {
        Complex z = Newton.Middle(WithBlack), first = z;
        for (int i = 0; i < 3; i++)
        {
            z = Newton.Next(z, WithBlack)!.Value;
            Assert.That((z - first).Magnitude, i < 2 ? Is.GreaterThan(1) : Is.LessThan(1e-12));
        }
    }

    // Two solutions at the same place count twice. Then the path comes closer more slowly, but nothing breaks when a visitor puts one on another.
    [Test]
    public void Two_solutions_may_lie_at_the_same_place()
    {
        Complex[] twice = [1, 1, -1];
        Found found = Newton.Find(new Complex(2, 0.5), 100, twice)!.Value;
        Assert.That(found.Solution, Is.Zero);
        Assert.That(found.Steps, Is.InRange(8, 14));
        Assert.That(Newton.Find(new Complex(2, 0.5), 100, 1, 1, 1)!.Value.Solution, Is.Zero);
    }

    private static IEnumerable<Complex> Places(double distance) =>
        from i in Enumerable.Range(-9, 19) from j in Enumerable.Range(-9, 19) select new Complex((i + 0.4) * distance, (j + 0.3) * distance);
}

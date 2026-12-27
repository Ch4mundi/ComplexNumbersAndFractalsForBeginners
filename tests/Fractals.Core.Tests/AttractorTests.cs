using System.Numerics;

namespace Fractals.Core.Tests;

public class AttractorTests
{
    private static readonly Attractor Rings = new(AttractorRule.Clifford, -1.7, 1.8, -1.9, -0.4);
    private static readonly Attractor Veil = new(AttractorRule.DeJong, -2, -2, -1.2, 2);
    private static readonly Attractor Shell = new(AttractorRule.Clifford, 1.7, 1.7, 0.6, 1.2);

    // The first three jumps from 0.1 + 0.1i, calculated in another language.
    private static readonly object[] FirstJumps =
    [
        new object[] { Shell, new Complex[] { new(0.7605332092127325, 1.3518840693584688), new(0.9114976105026527, 0.16371462111251078), new(0.2874850137985207, 2.153597946130536) } },
        new object[] { Rings, new Complex[] { new(-2.0417934061951613, -0.2145079036894244), new(2.154449915503861, 0.13811494952173653), new(1.4152938146318113, -1.0593402552406446) } },
        new object[] { Veil, new Complex[] { new(-1.1787359086363027, -1.099778785130161), new(1.5167661058141289, 1.5759512981203483), new(1.0044769096379544, 0.030867160919020198) } },
    ];

    [TestCaseSource(nameof(FirstJumps))]
    public void The_point_jumps_as_the_formula_says(Attractor attractor, Complex[] expected)
    {
        Complex[] places = attractor.Places(new(0.1, 0.1), 4);
        Assert.That(places[0], Is.EqualTo(new Complex(0.1, 0.1)));
        for (int i = 0; i < 3; i++)
        {
            Assert.That((places[i + 1] - expected[i]).Magnitude, Is.LessThan(1e-13), $"jump {i + 1}");
        }
    }

    // The fast loop has the rule written out once more.
    [Test]
    public void Many_jumps_at_once_are_the_same_as_one_after_the_other([Values] AttractorRule rule)
    {
        Attractor attractor = new(rule, 1.3, -1.9, 1.6, -0.7);
        (double right, double up) = attractor.Reach;
        PictureSize size = new(40, 30);
        var view = View.Around(-right, -up, right, up, size);
        (HitMap fast, HitMap slow) = (new(view, size), new(view, size));
        Complex end = attractor.Jump(0.3, 5000, fast);
        Complex[] places = attractor.Places(0.3, 5001);
        foreach (Complex place in places.Skip(1))
        {
            slow.Hit(place.Real, place.Imaginary);
        }

        Assert.That(end, Is.EqualTo(places[^1]));
        Assert.That(fast.Counts.ToArray(), Is.EqualTo(slow.Counts.ToArray()));
        Assert.That(fast.Hits, Is.EqualTo(5000), "none can land outside");
    }

    [Test]
    public void No_jump_leaves_the_reach()
    {
        Random random = new(4);
        for (int i = 0; i < 200; i++)
        {
            double[] s = [.. Enumerable.Range(0, 4).Select(_ => 6 * random.NextDouble() - 3)];
            foreach (AttractorRule rule in Enum.GetValues<AttractorRule>())
            {
                Attractor attractor = new(rule, s[0], s[1], s[2], s[3]);
                Complex[] places = [.. attractor.Places(new Complex(50 * s[0], 20 * s[1]), 500).Skip(1)];
                Assert.That(places.Max(place => Math.Abs(place.Real)), Is.LessThanOrEqualTo(attractor.Reach.Right));
                Assert.That(places.Max(place => Math.Abs(place.Imaginary)), Is.LessThanOrEqualTo(attractor.Reach.Up));
            }
        }
    }

    // The settings of the shell, only d is another one. Calculated in another language.
    [TestCase(1.2, null)]
    [TestCase(0.78, null)]
    [TestCase(0.77, 2)]
    [TestCase(0, 2)]
    [TestCase(-0.06, 2)]
    [TestCase(-0.07, 4)]
    [TestCase(-0.5, 4)]
    [TestCase(-0.75, 8)]
    [TestCase(-0.83, 1)]
    [TestCase(-0.85, 6)]
    public void Loops_are_found(double d, int? stops)
    {
        Attractor attractor = Shell with { D = d };
        Complex[]? loop = attractor.Loop(new(0.1, 0.1));
        Assert.That(loop?.Length, Is.EqualTo(stops));
        if (loop is not null)
        {
            Assert.That((attractor.Next(loop[^1]) - loop[0]).Magnitude, Is.LessThan(1e-8), "after the last stop, it begins again");
            Assert.That(loop.Zip(loop.Skip(1)).All(pair => (attractor.Next(pair.First) - pair.Second).Magnitude < 1e-8));
        }
    }
}

using System.Numerics;

namespace Fractals.Core.Tests;

public class BuddhabrotTests
{
    private static readonly PictureSize Size = new(24, 20);
    private static readonly View Whole = new(-0.4, 0, 3.6);

    [Test]
    public void A_path_flees_after_as_many_steps_as_everywhere_else()
    {
        Random random = new(3);
        Buddhabrot buddhabrot = New(1);
        for (int i = 0; i < 400; i++)
        {
            Complex c = new(3 * random.NextDouble() - 2.1, 2.5 * random.NextDouble() - 1.25);
            BuddhaPath path = buddhabrot.Add(c);
            int steps = Escape.Count(Family.Mandelbrot, 0, c, 2000);
            Assert.That(path.Steps, Is.EqualTo(steps == 2000 ? null : (int?)steps), $"{c}");
            Assert.That(path.C, Is.EqualTo(c));

            // Every stop comes from the one before, and only the last one can be further away than 2.
            Complex place = 0;
            Complex[] expected = [.. path.Stops.Select(_ => place = place * place + c)];
            Assert.That(path.Stops.Zip(expected).Max(pair => (pair.First - pair.Second).Magnitude), Is.LessThan(1e-4));
            Assert.That(path.Stops.SkipLast(1).All(stop => stop.Magnitude <= 2));
            if (path.Steps is { } count)
            {
                Assert.That(path.Stops, Has.Length.EqualTo(count));
                Assert.That(path.Stops[^1].Magnitude, Is.GreaterThan(2));
            }
        }

        Assert.That(buddhabrot.Drawn, Is.EqualTo(400));
        Assert.That(buddhabrot.Fled, Is.InRange(250, 390));
    }

    // All stops of the paths that flee in time, and nothing of the others. In the heart, where nobody has to look, there is still a path to draw.
    [Test]
    public void Only_the_stops_of_fleeing_paths_count()
    {
        Complex[] all = [new(-0.1, 0.2), new(0.3, 0.5), new(-0.75, 0.05), new(-1.4, 0.2), new(1, 1), new(0.2501, 0), new(-1, 0.1), new(0.27, 0), new(-1.8, 1)];
        Buddhabrot buddhabrot = New(1);
        BuddhaPath[] paths = [.. all.Select(buddhabrot.Add)];
        Assert.That(paths[0], Has.Property("Steps").Null);
        Assert.That(paths[0].Stops, Has.Length.EqualTo(2000), "a path in the heart can be drawn, too");
        Assert.That(paths.Select(path => path.Steps is null), Is.EqualTo(new[] { true, true, false, false, false, false, true, false, false }), "heart, a bulb, and circle");
        Assert.That(paths[^1].Stops, Is.EqualTo(new Complex[] { new(-1.8, 1) }), "further away than 2 at once, and still in the picture: the last stop counts, too");
        for (int picture = 0; picture < 3; picture++)
        {
            HitMap expected = new(Whole, Size);
            foreach (Complex stop in paths.Where(path => path.Steps <= Buddhabrot.Limits[picture]).SelectMany(path => path.Stops))
            {
                expected.Hit(stop.Real, stop.Imaginary);
            }

            Assert.That(buddhabrot.Maps[picture].Counts.ToArray(), Is.EqualTo(expected.Counts.ToArray()));
            Assert.That(buddhabrot.Maps[picture].Hits, Is.GreaterThan(5));
        }
    }

    // The fast way skips the heart, the circle and loops, and counts mirror images. The picture must be the same as without all that.
    [Test]
    public void Many_lots_make_the_same_picture_as_one_after_the_other()
    {
        const int Lots = 3000;
        Buddhabrot fast = New(8), slow = New(1);
        fast.Draw(Lots);
        Random random = new(8);
        for (int i = 0; i < Lots; i++)
        {
            Complex c = new(Lot(), Lot());
            slow.Add(c);
            slow.Add(Complex.Conjugate(c));
        }

        Assert.That((fast.Drawn, fast.Fled), Is.EqualTo((slow.Drawn, slow.Fled)));
        for (int picture = 0; picture < 3; picture++)
        {
            Assert.That(fast.Maps[picture].Counts.ToArray(), Is.EqualTo(slow.Maps[picture].Counts.ToArray()));
        }

        double Lot() => 2.25 * (2 * random.NextDouble() - 1);
    }

    // "Paths that flee after at most 20 steps leave the inside of the Mandelbrot set dark. Only the patient ones roam about in there."
    [Test]
    public void Quick_paths_leave_the_inside_dark()
    {
        Buddhabrot buddhabrot = new(Whole, new PictureSize(72, 60), new Random(5));
        buddhabrot.Draw(600_000);
        double[] share = [.. buddhabrot.Maps.Select(map => Around(map, 0.1, 0) / (double)Around(map, -0.4, 0.95))];
        Assert.That(share[0], Is.LessThan(0.1), "20 steps");
        Assert.That(share[2], Is.GreaterThan(0.5), "2000 steps");

        // The nine pixels around a place.
        static long Around(HitMap map, double x, double y)
        {
            HitMap single = new(map.View, map.Size);
            single.Hit(x, y);
            int middle = single.Counts.IndexOf(1);
            long sum = 0;
            for (int row = -1; row <= 1; row++)
            {
                for (int column = -1; column <= 1; column++)
                {
                    sum += map.Counts[middle + row * map.Size.Width + column];
                }
            }

            return sum;
        }
    }

    // The square of the lots has to be larger than the picture. Otherwise its edge could be seen.
    [Test]
    public void The_lots_reach_beyond_the_picture() => Assert.That(Buddhabrot.Widest, Is.GreaterThan(2.15), "BuddhaDemo shows from -2.15 on");

    private static Buddhabrot New(int seed) => new(Whole, Size, new Random(seed));
}

using System.Numerics;

namespace Fractals.Core.Tests;

public class DeepZoomTests
{
    private static readonly Exact Truth = new(200);
    private static readonly PictureSize Picture = new(1000, 600);

    // The place where the speed and the thresholds were measured, see 01-FINDINGS.
    private static readonly TwoDoubles CentreX = Truth.Pair("-0.743643887037158704752191506114774");
    private static readonly TwoDoubles CentreY = Truth.Pair("0.131825904205311970493132056385139");

    [Test]
    public void Reference_orbit_is_right_for_6000_steps()
    {
        const int Steps = 6000;
        Exact truth = new(256);
        (BigInteger cx, BigInteger cy, BigInteger x, BigInteger y) = (truth.Of(CentreX), truth.Of(CentreY), 0, 0);

        // One step at a time, which also tests that the orbit can be continued.
        ReferenceOrbit orbit = new(CentreX, CentreY);
        double largest = 0;
        for (int steps = 1; steps <= Steps; steps++)
        {
            Assert.That(orbit.ExtendTo(steps), Is.True);
            (x, y) = truth.Next(x, y, cx, cy);
            largest = Math.Max(largest, Math.Max(Distance(orbit.Last.X, x), Distance(orbit.Last.Y, y)));
        }

        // The place is so sensitive that an error at the beginning becomes 10¹⁵ times larger until the end.
        TestContext.Out.WriteLine($"largest error {largest:0.0e0}");
        Assert.That(orbit.Points.Length, Is.EqualTo(2 * (Steps + 1)));
        Assert.That(orbit.ExtendTo(Steps), Is.False);
        Assert.That(largest, Is.LessThan(1e-15));

        double Distance(TwoDoubles pair, BigInteger exact) => Math.Abs(truth.ToDouble(truth.Of(pair) - exact));
    }

    [Test]
    public void An_orbit_continued_in_parts_is_the_same()
    {
        ReferenceOrbit orbit = new(CentreX, CentreY);
        orbit.ExtendTo(700);
        orbit.ExtendTo(701);
        orbit.ExtendTo(5000);

        Assert.That(orbit.Points.ToArray(), Is.EqualTo(ReferenceOrbit.Of(CentreX, CentreY, 5000)));
    }

    [Test]
    public void Reference_orbit_ends_with_the_first_point_that_flees()
    {
        Assert.That(ReferenceOrbit.Of(1, 0, 100), Is.EqualTo(new float[] { 0, 0, 1, 0, 2, 0, 5, 0 }));
        Assert.That(ReferenceOrbit.Of(0, 1, 3), Is.EqualTo(new float[] { 0, 0, 0, 1, -1, 1, 0, -1 }));
    }

    [TestCase(1e3, 1000, 97)]
    [TestCase(1e6, 2000, 93)]
    [TestCase(1e9, 4000, 88)]
    [TestCase(1e13, 6000, 79)]
    public void Differences_count_like_exact_arithmetic(double zoom, int limit, double percent)
    {
        float[] orbit = ReferenceOrbit.Of(CentreX, CentreY, limit);

        Assert.That(PercentRight(orbit, zoom, limit), Is.GreaterThanOrEqualTo(percent));
    }

    // While the visitor moves and zooms, the reference point need not be the centre, and not even in the picture.
    [TestCase(1e9, 4000, 85)]
    [TestCase(1e13, 6000, 75)]
    public void Reference_point_may_lie_beside_the_picture(double zoom, int limit, double percent)
    {
        double width = View.WidthAtZoom1 / zoom;
        foreach ((double right, double up) in new[] { (0.4, 0.2), (-0.7, 0.0), (0.5, -0.7) })
        {
            ReferenceOrbit orbit = new(CentreX + right * width, CentreY + up * width);
            orbit.ExtendTo(limit);

            Assert.That(orbit.Fits(new View(CentreX, CentreY, width)), Is.True);
            Assert.That(PercentRight(orbit.Points.ToArray(), zoom, limit, -right * width, -up * width), Is.GreaterThanOrEqualTo(percent));
        }

        Assert.That(new ReferenceOrbit(CentreX + 0.8 * width, CentreY).Fits(new View(CentreX, CentreY, width)), Is.False);
        Assert.That(new ReferenceOrbit(CentreX, CentreY - 0.8 * width).Fits(new View(CentreX, CentreY, width)), Is.False);
    }

    // Plain doubles look good enough, and they are much simpler. This is why they are not used.
    [Test]
    public void Reference_orbit_of_plain_doubles_is_not_enough()
    {
        const int Limit = 6000;
        IEnumerable<Complex> points = Orbit.Points(Family.Mandelbrot, 0, new Complex(CentreX.High, CentreY.High), Limit + 1);
        float[] orbit = [.. points.SelectMany(z => new[] { (float)z.Real, (float)z.Imaginary })];

        Assert.That(orbit, Has.Length.EqualTo(2 * (Limit + 1)));
        Assert.That(PercentRight(orbit, 1e13, Limit), Is.LessThan(60));
    }

    // At the beginning, differences and the simple way have to show the same picture, whatever the centre does.
    [TestCase(-0.5, 0.0)] // comes to rest
    [TestCase(-0.75, 0.3)] // flees after some steps, so the orbit has to be started again
    [TestCase(0.6, 0.9)] // flees almost at once
    [TestCase(-3.0, 0.1)] // flees with the first step
    public void Differences_count_like_the_simple_way_without_zoom(double x, double y)
    {
        const int Limit = 500;
        View view = new(x, y, 3);
        float[] orbit = ReferenceOrbit.Of(view.X, view.Y, Limit);
        float step = (float)view.PixelStep(Picture);

        int right = Samples().Count(p =>
        {
            (TwoDoubles cx, TwoDoubles cy) = view.At(p.Right, p.Down, Picture);
            int count = Escape.Count(Family.Mandelbrot, 0, new Complex(cx.High, cy.High), Limit);
            return Differences.Count(orbit, (p.Right - 500) * step, (300 - p.Down) * step, Limit) == count;
        });

        Assert.That(right, Is.GreaterThanOrEqualTo(0.98 * 960));
    }

    private static double PercentRight(float[] orbit, double zoom, int limit, double fromReferenceX = 0, double fromReferenceY = 0)
    {
        View view = new(CentreX, CentreY, View.WidthAtZoom1 / zoom);
        float step = (float)view.PixelStep(Picture);

        int right = Samples().AsParallel().Count(p =>
        {
            (TwoDoubles cx, TwoDoubles cy) = view.At(p.Right, p.Down, Picture);
            int exact = Truth.Count(Truth.Of(cx), Truth.Of(cy), limit);
            float dcx = (float)fromReferenceX + (p.Right - 500) * step, dcy = (float)fromReferenceY + (300 - p.Down) * step;
            return Differences.Count(orbit, dcx, dcy, limit) == exact;
        });

        double percent = 100.0 * right / 960;
        TestContext.Out.WriteLine($"zoom {zoom:0e0}: {percent:0.0} % right");
        return percent;
    }

    // The middles of 40 x 24 pixels, spread over the picture.
    private static IEnumerable<(float Right, float Down)> Samples() =>
        from row in Enumerable.Range(0, 24)
        from column in Enumerable.Range(0, 40)
        select (column * 25 + 12.5f, row * 25 + 12.5f);
}

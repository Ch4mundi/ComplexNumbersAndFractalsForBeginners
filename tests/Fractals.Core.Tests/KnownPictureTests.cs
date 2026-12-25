using System.Numerics;

namespace Fractals.Core.Tests;

public class KnownPictureTests
{
    private static readonly Exact Truth = new(200);

    private static readonly TestCaseData[] Pictures =
    [
        new TestCaseData(KnownPicture.Deep, 0.88, 1.0).SetArgDisplayNames("1e9"),
        new TestCaseData(KnownPicture.Deepest, 0.78, 0.6).SetArgDisplayNames("1e13"),
    ];

    [TestCaseSource(nameof(Pictures))]
    public void Steps_are_the_truth(KnownPicture picture, double _, double __)
    {
        int[] steps =
        [
            .. KnownPicture.Pixels.AsParallel().AsOrdered().Select(pixel =>
            {
                (TwoDoubles x, TwoDoubles y) = picture.View.At(pixel.Column + 0.5, pixel.Row + 0.5, KnownPicture.Size);
                return Truth.Count(Truth.Of(x), Truth.Of(y), picture.View.StepLimit);
            }),
        ];

        Assert.That(picture.Steps, Is.EqualTo(steps), string.Join(", ", steps));
    }

    // The limits for the check on the visitor's device. It has to accept every healthy one, and to refuse an orbit without enough digits.
    [TestCaseSource(nameof(Pictures))]
    public void Check_tells_good_from_bad(KnownPicture picture, double good, double bad)
    {
        int limit = picture.View.StepLimit;
        IEnumerable<Complex> points = Orbit.Points(Family.Mandelbrot, 0, new Complex(picture.View.X.High, picture.View.Y.High), limit + 1);

        double withDigits = picture.ShareRight(Count(picture, ReferenceOrbit.Of(picture.View.X, picture.View.Y, limit)));
        double withDoubles = picture.ShareRight(Count(picture, [.. points.SelectMany(z => new[] { (float)z.Real, (float)z.Imaginary })]));
        TestContext.Out.WriteLine($"{withDigits:0.000} right, with doubles {withDoubles:0.000}");

        Assert.That(withDigits, Is.GreaterThan(good));
        Assert.That(withDoubles, Is.LessThan(bad));
    }

    private static IEnumerable<int> Count(KnownPicture picture, float[] orbit)
    {
        float step = (float)picture.View.PixelStep(KnownPicture.Size);
        return KnownPicture.Pixels.Select(pixel =>
            Differences.Count(orbit, (pixel.Column + 0.5f - 500) * step, (300 - pixel.Row - 0.5f) * step, picture.View.StepLimit));
    }
}

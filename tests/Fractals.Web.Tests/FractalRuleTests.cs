using System.Numerics;
using Fractals.Core;
using Fractals.Web.Client.Demos;
using Fractals.Web.Client.Interop;

namespace Fractals.Web.Tests;

/// <summary>
/// What surrounds the drawing of a fractal. Whether the graphics card draws it correctly is tested on the page /en/check, in a browser.
/// </summary>
public class FractalRuleTests
{
    private const int Limit = 300;

    private static readonly FractalRule[] Rules =
    [
        .. Enumerable.Range(2, Family.HighestPower - 1).Select(power => new FractalRule(Family.WithPower(power))),
        new(Family.BurningShip),
        new(Family.Tricorn),
        new(Family.Mandelbrot, new Complex(-0.8, 0.156)),
        new(Family.Mandelbrot, new Complex(0.285, 0.01)),
        new(Family.Mandelbrot, new Complex(-0.4, 0.6)),
        new(Family.Mandelbrot, new Complex(-1, 0)),
        new(Family.Mandelbrot, Complex.ImaginaryOne),
    ];

    [TestCaseSource(nameof(Rules))]
    public void AtTheBeginningTheWholeFractalCanBeSeen(FractalRule rule)
    {
        Area home = rule.Home;
        (double left, double bottom, double right, double top) = (9, 9, -9, -9);
        for (double y = -2.2; y <= 2.2; y += 0.01)
        {
            for (double x = -2.2; x <= 2.2; x += 0.01)
            {
                // Fifteen steps are enough to be close to the set, and also find the thin ones without an inside.
                (Complex start, Complex c) = rule.JuliaC is { } fixedC ? (new Complex(x, y), fixedC) : (0, new Complex(x, y));
                if (Escape.Count(rule.Family, start, c, 15) == 15)
                {
                    (left, bottom, right, top) = (Math.Min(left, x), Math.Min(bottom, y), Math.Max(right, x), Math.Max(top, y));
                }
            }
        }

        Assert.That(left, Is.GreaterThan(home.XMin));
        Assert.That(bottom, Is.GreaterThan(home.YMin));
        Assert.That(right, Is.LessThan(home.XMax));
        Assert.That(top, Is.LessThan(home.YMax));

        // But it must not get lost in an empty picture either.
        double share = Math.Max((right - left) / (home.XMax - home.XMin), (top - bottom) / (home.YMax - home.YMin));
        Assert.That(share, Is.GreaterThan(0.7));
    }

    [Test]
    public void OnlyTheMandelbrotSetGoesDeep() =>
        Assert.That(Rules.Where(rule => rule.CanGoDeep), Is.EqualTo(new[] { Rules[0] }));

    // For browsers without WebGL. The view has no symmetry, so a mirrored picture would be found.
    [Test]
    public void AStillPictureShowsTheSameAsTheLibrary()
    {
        PictureSize size = new(50, 30);
        View view = new(-0.6, 0.35, 2);
        Colouring colouring = new(Palette.Classic);
        var pixels = new byte[4 * 50 * 30];
        for (int row = 0; row < 30; row++)
        {
            StillPicture.DrawRow(pixels.AsSpan(4 * row * size.Width), row, new FractalRule(Family.Mandelbrot), view, size, colouring, isDust: false);
        }

        // Column 40, row 3: 15.5 pixels to the right of the centre and 11.5 above it, each 0.04 wide.
        Complex c = new(-0.6 + 15.5 * 0.04, 0.35 + 11.5 * 0.04);
        double smooth = Escape.Smooth(Family.Mandelbrot, 0, c, view.StepLimit) ?? -1;
        (byte red, byte green, byte blue) = colouring.At(0, smooth);
        Assert.That(Pixel(40, 3), Is.EqualTo(new[] { red, green, blue, (byte)255 }));

        // Column 25, row 20: inside the heart.
        Assert.That(Pixel(25, 20), Is.EqualTo(new byte[] { 0, 0, 0, 255 }));

        byte[] Pixel(int column, int row) => pixels[(4 * (50 * row + column))..(4 * (50 * row + column) + 4)];
    }

    // Newton pictures: every point is a start, or the place of the last solution.
    [Test]
    public void ANewtonPictureAndItsMap()
    {
        Complex[] solutions = [-1, 1, new(0.2, 1.1)];
        NewtonRule picture = new(solutions, new Area(-2, -1, 2, 1)), map = picture with { IsMap = true };
        Complex place = new(0.6, -0.9);

        Assert.That(picture.Find(place, 100), Is.EqualTo(Newton.Find(place, 100, solutions)));
        Assert.That(map.Find(place, 100), Is.EqualTo(Newton.Find(place / 3, 100, -1, 1, place)));
        Assert.That(solutions[2], Is.EqualTo(new Complex(0.2, 1.1)), "the map must not change the list");

        Colouring colouring = new(Palette.Classic, Density: 0.1, Shift: -0.1);
        Assert.That(picture.ColourAt(place, 100, colouring), Is.EqualTo(colouring.At(picture.Find(place, 100)!.Value)));
        Assert.That((picture with { Solutions = Solutions.Examples[2].Places }).ColourAt(0, 300, colouring), Is.Null, "black");
    }

    // While the visitor drags a solution, the view stays. Another kind of picture begins with its own.
    [Test]
    public void WhichPicturesKeepTheView()
    {
        FractalRule julia = new(Family.Mandelbrot, 0), mandelbrot = new(Family.Mandelbrot);
        NewtonRule newton = new([1, -1, 0], new Area(-2, -1, 2, 1));

        Assert.That(julia.IsLike(new FractalRule(Family.Mandelbrot, 1)), Is.True);
        Assert.That(julia.IsLike(mandelbrot), Is.False);
        Assert.That(julia.IsLike(new FractalRule(Family.WithPower(3), 0)), Is.False);
        Assert.That(newton.IsLike(newton with { Solutions = [1, -1, 2] }), Is.True);
        Assert.That(newton.IsLike(newton with { IsMap = true }), Is.False);
        Assert.That(newton.IsLike(julia), Is.False);
        Assert.That(julia.IsLike(newton), Is.False);
    }

    // The starts beside the points of dust take longer than any limit. They must not look as if they stayed.
    [Test]
    public void AStillPictureOfDustHasNoBlack()
    {
        PictureSize size = new(60, 40);
        Assert.That(Black(new Complex(-0.75, 0.01)), Is.Zero);
        Assert.That(Black(-1), Is.GreaterThan(100));

        int Black(Complex c)
        {
            FractalRule rule = new(Family.Mandelbrot, c);
            View view = View.Around(rule.Home, size);
            var pixels = new byte[4 * 60 * 40];
            for (int row = 0; row < 40; row++)
            {
                StillPicture.DrawRow(pixels.AsSpan(4 * row * size.Width), row, rule, view, size, new Colouring(Palette.Classic), rule.IsDust);
            }

            return pixels.Chunk(4).Count(pixel => pixel[0] + pixel[1] + pixel[2] == 0);
        }
    }
}

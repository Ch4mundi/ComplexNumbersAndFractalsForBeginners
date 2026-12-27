using System.Buffers.Binary;
using System.Numerics;
using Fractals.Core;
using Fractals.Web.Client.Controls;
using Fractals.Web.Client.Demos;
using Fractals.Web.Client.Interop;
using Fractals.Web.Client.Localization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Fractals.Web.Tests;

/// <summary>What the experiments of chapter 7 calculate and say. How they look and move is tested in the browser.</summary>
public class ChapterSevenTests
{
    private static readonly IReadOnlyList<MapPicture.Picture> Maps = [MapPicture.Whole, MapPicture.Bulbs];
    private static readonly IReadOnlyList<PictureSize> Sizes = [new(1024, 614), new(2048, 1228), new(343, 343), new(3000, 700)];

    // ---------------------------------------------------------------- the map

    // The plane lies on the picture. If their shapes differ, the ring is not where the text says.
    [TestCaseSource(nameof(Maps))]
    public async Task ThePictureHasTheSizeAndShapeOfItsArea(MapPicture.Picture map)
    {
        await using var app = new WebApplicationFactory<Program>().WithWebHostBuilder(host => host.UseEnvironment("Production"));
        byte[] file = await app.CreateClient().GetByteArrayAsync($"/Fractals/images/{map.File}");

        Assert.That(file[8..16], Is.EqualTo("WEBPVP8 "u8.ToArray()));
        int width = BinaryPrimitives.ReadUInt16LittleEndian(file.AsSpan(26)), height = BinaryPrimitives.ReadUInt16LittleEndian(file.AsSpan(28));
        Assert.That((width, height), Is.EqualTo((map.Width, map.Height)));
        Assert.That((map.Area.XMax - map.Area.XMin) / (map.Area.YMax - map.Area.YMin), Is.EqualTo((double)map.Width / map.Height).Within(1e-9));
        Assert.That(file, Has.Length.LessThan(150_000), "a phone has to load it before the experiment looks right");
    }

    // The tool that draws the pictures cannot refer to the app, so it repeats the two areas.
    [Test]
    public void TheToolDrawsTheseAreas()
    {
        string folder = TestContext.CurrentContext.TestDirectory;
        while (!File.Exists(Path.Combine(folder, "global.json")))
        {
            folder = Path.GetDirectoryName(folder)!;
        }

        string tool = File.ReadAllText(Path.Combine(folder, "tools", "map", "map.cs"));
        foreach (MapPicture.Picture map in Maps)
        {
            Assert.That(tool, Does.Contain(FormattableString.Invariant(
                $"Draw(\"{Path.GetFileNameWithoutExtension(map.File)}.png\", {map.Area.XMin}, {map.Area.YMin}, {map.Area.XMax}, {map.Area.YMax}, {map.Width});")));
        }

        Assert.That(tool, Does.Contain(FormattableString.Invariant($"Density: {Starts.Colouring.Density}, Shift: {Starts.Colouring.Shift}")));
    }

    // "Valley" and "Notch" are dust, "Bulb" and "Needle" in one piece.
    [Test]
    public void TheFourPlacesOnTheMap()
    {
        Assert.That(MapDemo.Places.Select(c => JuliaSet.StepsUntilZeroFlees(Family.Mandelbrot, c)), Is.EqualTo(new int?[] { 33, 40, null, null }));
        Assert.That(Bulbs.All.Single(bulb => (bulb.Centre - MapDemo.Places[2]).Magnitude < bulb.Radius && bulb.Stops > 1).Stops, Is.EqualTo(4));
        Assert.That(MapDemo.Places.Where(c => c.Real < MapPicture.Whole.Area.XMin || c.Imaginary > MapPicture.Whole.Area.YMax), Is.Empty);
    }

    // ---------------------------------------------------------------- the bulbs

    [Test]
    public void TheBulbsFromTheLeftToTheRight()
    {
        Assert.That(Bulbs.All.Select(bulb => bulb.Stops), Is.EqualTo(new[] { 2, 7, 5, 8, 3, 7, 4, 5, 6, 1 }));
        Assert.That(Bulbs.All.SkipLast(1).Select(bulb => bulb.Centre.Real), Is.Ordered);
        Assert.That(Bulbs.All.Select(bulb => bulb.Name), Is.Unique);

        Area area = MapPicture.Bulbs.Area;
        Assert.That(Bulbs.All.SelectMany(bulb => Bulbs.Loop(bulb)).Where(stop =>
            stop.Real < area.XMin || stop.Real > area.XMax || stop.Imaginary < area.YMin || stop.Imaginary > area.YMax), Is.Empty, "the whole loop can be seen");
    }

    // "In a bulb it ends in a loop, and all over this bulb the loop has the same number of stops."
    [Test]
    public void AllOverABulbTheLoopHasTheSameNumberOfStops()
    {
        foreach (Bulb bulb in Bulbs.All.SkipLast(1))
        {
            Assert.That(Orbit.CircleLength(Family.Mandelbrot, 0, bulb.Centre), Is.EqualTo(bulb.Stops));
            for (int i = 0; i < 12; i++)
            {
                Complex c = bulb.Centre + 0.8 * bulb.Radius * Polar.At(30 * i);
                Assert.That(Orbit.CircleLength(Family.Mandelbrot, 0, c), Is.EqualTo(bulb.Stops), $"{bulb.Stops} stops at {c}");
            }
        }

        foreach (Complex c in new Complex[] { 0, 0.24, -0.7, new(-0.1, 0.6), new(0.3, 0.4) })
        {
            Assert.That(Orbit.CircleLength(Family.Mandelbrot, 0, c), Is.EqualTo(1));
        }
    }

    [Test]
    public void TheLoopLeadsBackToZero()
    {
        foreach (Bulb bulb in Bulbs.All)
        {
            Complex[] points = Orbit.Points(Family.Mandelbrot, 0, bulb.Centre, bulb.Stops + 1);
            Assert.That(points[^1].Magnitude, Is.LessThan(1e-12));
            Assert.That(points[1..^1].Select(stop => stop.Magnitude), Is.All.GreaterThan(0.1));
            Assert.That(Bulbs.Loop(bulb).Zip(points, (stop, point) => (stop - point).Magnitude), Is.All.LessThan(1e-12));
        }
    }

    // "Take two bulbs with only smaller ones between them. The largest of the smaller ones has the sum of both numbers."
    [Test]
    public void TheLargestBulbBetweenTwoHasTheSumOfTheirStops()
    {
        (int P, int Q, double Radius)[] bulbs = [.. from q in Enumerable.Range(2, 59)
                                                    from p in Enumerable.Range(1, q / 2)
                                                    where BigInteger.GreatestCommonDivisor(p, q) == 1
                                                    orderby (double)p / q
                                                    select (p, q, Math.Sin(Math.PI * p / q) / (q * q))];
        int pairs = 0;
        for (int i = 0; i < bulbs.Length; i++)
        {
            for (int j = i + 1; j < bulbs.Length && bulbs[i].Q <= 13; j++)
            {
                double smaller = Math.Min(bulbs[i].Radius, bulbs[j].Radius);
                (int P, int Q, double Radius)[] between = bulbs[(i + 1)..j];
                if (bulbs[j].Q <= 13 && between.Length > 0 && between.All(bulb => bulb.Radius < smaller))
                {
                    Assert.That(between.MaxBy(bulb => bulb.Radius).Q, Is.EqualTo(bulbs[i].Q + bulbs[j].Q), $"{bulbs[i]} and {bulbs[j]}");
                    pairs++;
                }
            }
        }

        Assert.That(pairs, Is.GreaterThan(20));
    }

    // The second question: the largest one between 5 and 8.
    [Test]
    public void TheBulbWithThirteenStops() =>
        Assert.That(Orbit.CircleLength(Family.Mandelbrot, 0, new Complex(-0.407104, 0.584853)), Is.EqualTo(13));

    [Test]
    public void TheSentenceOfABulb()
    {
        Assert.That(Bulbs.Sentence(Lang.En, Bulbs.Heart), Is.EqualTo("In the heart, the path from 0 comes to rest: one stop."));
        Assert.That(Bulbs.Sentence(Lang.De, Bulbs.Heart), Is.EqualTo("Im Herzen kommt der Weg ab der 0 zur Ruhe: ein Stopp."));
        Assert.That(Bulbs.Sentence(Lang.En, Bulbs.All[2]), Is.EqualTo("Here the path from 0 is a loop of 5 stops."));
        Assert.That(Bulbs.Sentence(Lang.De, Bulbs.All[2]), Is.EqualTo("Hier ist der Weg ab der 0 eine Schleife mit 5 Stopps."));
    }

    // ---------------------------------------------------------------- the way down

    // The bottom is the middle of a small copy: there, the path from 0 is a loop again.
    [Test]
    public void AtTheBottomThePathIsALoop()
    {
        (TwoDoubles x, TwoDoubles y) = (0, 0);
        int stops = 0;
        do
        {
            TwoDoubles product = x * y;
            (x, y) = (x * x - y * y + Dive.Bottom.X, product + product + Dive.Bottom.Y);
            stops++;
        }
        while (double.Hypot(x.High, y.High) > 1e-13 && stops < 1000);

        Assert.That(stops, Is.EqualTo(288));
    }

    // "At the bottom you meet the whole shape again, with its heart, its circle and its bulbs." And it nearly stands upright.
    [Test]
    public void AtTheBottomIsTheWholeShape()
    {
        Complex size = SizeOfTheCopy(out View view);
        Assert.That(double.RadiansToDegrees(size.Phase), Is.EqualTo(0).Within(5));
        Assert.That(2.5 * size.Magnitude / view.Width, Is.InRange(0.3, 0.7), "large enough to be recognised, small enough to be seen as a whole");

        float[] orbit = ReferenceOrbit.Of(Dive.Bottom.X, Dive.Bottom.Y, view.StepLimit);
        bool Stays(Complex c) => Differences.Count(orbit, (float)(c * size).Real, (float)(c * size).Imaginary, view.StepLimit) == view.StepLimit;
        Assert.That(new Complex[] { 0, new(-0.5, 0), new(0, 0.5), new(0, -0.5), new(0.2, 0.2) }.Where(c => !Stays(c)), Is.Empty, "the heart");
        Assert.That(new Complex[] { -1, new(-1.15, 0), new(-1, 0.18), new(-1, -0.18) }.Where(c => !Stays(c)), Is.Empty, "the circle");
        Assert.That(Bulbs.All.SkipLast(1).Take(5).Append(Bulbs.All[6]).Select(bulb => bulb.Centre).Where(c => !Stays(c)), Is.Empty, "the bulbs");
        Assert.That(new Complex[] { new(0.4, 0), new(-0.75, 0.3), new(-0.75, -0.3), new(0.1, 1), new(-1.2, 0.5) }.Where(Stays), Is.Empty, "around it");
    }

    [TestCaseSource(nameof(Sizes))]
    public void AFlightEndsWithTheBottomInTheMiddle(PictureSize size)
    {
        View home = View.Around(-2.1, -1.2, 0.7, 1.2, size);
        double width = home.Width / View.DeepestZoom;
        Flight flight = Dive.To(home, home, width);
        Assert.That(flight.Start, Is.EqualTo(home));
        Assert.That(flight.On(1), Is.EqualTo(new View(Dive.Bottom.X, Dive.Bottom.Y, width)));

        View before = flight.On(0);
        Assert.That(new[] { before.X.High, before.Y.High, before.Width }, Is.EqualTo(new[] { home.X.High, home.Y.High, home.Width }).Within(1e-12));
        for (int i = 1; i <= 100; i++)
        {
            View view = flight.On(i / 100.0);
            Assert.That(view.Width / before.Width, Is.EqualTo(Math.Pow(View.DeepestZoom, -0.01)).Within(1e-9), "as fast at the end as at the beginning");
            Assert.That(Math.Abs((view.X - Dive.Bottom.X).High), Is.LessThan(0.5 * view.Width), "the destination never leaves the picture");
            Assert.That(Math.Abs((view.Y - Dive.Bottom.Y).High), Is.LessThan(0.5 * view.Width * size.Height / size.Width));
            before = view;
        }
    }

    [Test]
    public void AFlightBeginsHereOnlyIfTheBottomCanBeSeen()
    {
        View home = new(-0.7, 0, 4);
        View close = new(-0.7434, 0.1311, 0.001), elsewhere = new(0.3, 0.02, 0.001);
        Assert.That(Dive.To(close, home, 1e-6).Start, Is.EqualTo(close));
        Assert.That(Dive.To(elsewhere, home, 1e-6).Start, Is.EqualTo(home));
    }

    [Test]
    public void EveryPlaceOnTheWayHasAName()
    {
        Assert.That(Dive.Zooms, Is.Ordered.Ascending);
        Assert.That(Dive.Zooms[^1], Is.EqualTo(1e13), "10 trillion, a 1 with 13 zeros");
        foreach (Lang lang in new[] { Lang.En, Lang.De })
        {
            Assert.That(Dive.Names(lang), Has.Count.EqualTo(Dive.Zooms.Count));
            Assert.That(Dive.Names(lang), Is.Unique);
        }

        View home = new(-0.7, 0, 4);
        Assert.That(Dive.To(home, home, home.Width / 1e13).Seconds, Is.InRange(15, 25));
        Assert.That(Dive.To(home, home, home.Width).Seconds, Is.GreaterThan(0.5), "never a jump");
    }

    [TestCase(1, "0.07 mm", "0,07 mm")]
    [TestCase(40, "2.8 mm", "2,8 mm")]
    [TestCase(1000, "7 cm", "7 cm")]
    [TestCase(200_000, "14 m", "14 m")]
    [TestCase(1.5e9, "100 km", "100 km")]
    [TestCase(1.2e12, "84,000 km", "84.000 km")]
    [TestCase(1e13, "700,000 km", "700.000 km")]
    public void HowThickAHairWouldBe(double zoom, string english, string german)
    {
        Assert.That(Dive.Sentence(Lang.En, zoom), Is.EqualTo($"Enlarged like this, a hair would be about {english.Replace(' ', '\u00A0')} thick."));
        Assert.That(Dive.Sentence(Lang.De, zoom), Is.EqualTo($"So stark vergrößert wäre ein Haar etwa {german.Replace(' ', '\u00A0')} dick."));
    }

    // "It would be wider than the path of the Earth around the Sun." That is 300 million km, and no screen shows the map smaller than 5 cm.
    [Test]
    public void TheWholeMapWouldBeWiderThanThePathOfTheEarth() => Assert.That(0.05 * View.DeepestZoom, Is.GreaterThan(3e11));

    [Test]
    public void EveryPaletteHasANameInBothLanguages()
    {
        Assert.That(Palette.All.Select(palette => palette.Name(Lang.En)), Is.Unique);
        Assert.That(Palette.All.Select(palette => palette.Name(Lang.De)), Is.Unique);
        Assert.That(Palette.Chalk.Ribbon(), Does.StartWith("linear-gradient(90deg, #15171b, "));
    }

    // ---------------------------------------------------------------- pi

    [Test]
    public void TheThreeNumbersOfSteps()
    {
        Assert.That(Gap.All.Select(gap => gap.Steps), Is.EqualTo(new[] { 30, 312, 3140 }));
        Assert.That(Gap.All.Select(gap => gap.C), Is.EqualTo(new[] { 0.26, 0.2501, 0.250001 }));
        Assert.That(Gap.All.Select(gap => Escape.Count(Family.Mandelbrot, 0, gap.C, 10_000)), Is.EqualTo(new[] { 30, 312, 3140 }), "the plain rule says the same");
        Assert.That(Gap.All.Select(gap => gap.Distance * gap.Distance), Is.EqualTo(Gap.All.Select(gap => gap.C - 0.25)).Within(1e-12));
    }

    // The third question, and "each time c is a hundred times closer, one more digit is right".
    [Test]
    public void OneMoreDigitOfPiEachTime()
    {
        int[] steps = [.. new[] { 0.26, 0.2501, 0.250001, 0.25000001, 0.2500000001 }.Select(c => Escape.Count(Family.Mandelbrot, 0, c, 1_000_000))];
        Assert.That(steps[3], Is.EqualTo(31_414));
        string pi = Math.PI.ToString("F10", System.Globalization.CultureInfo.InvariantCulture).Replace(".", "");
        for (int i = 0; i < steps.Length; i++)
        {
            string digits = steps[i].ToString(System.Globalization.CultureInfo.InvariantCulture);
            Assert.That(digits, Has.Length.EqualTo(i + 2));
            Assert.That(digits[..(i + 1)], Is.EqualTo(pi[..(i + 1)]), $"{digits} begins with {i + 1} digits of pi");
            Assert.That(digits[i + 1], Is.Not.EqualTo(pi[i + 1]));
        }
    }

    // "There, the path from 0 creeps towards 0.5 and never gets past it."
    [Test]
    public void InTheNotchThePathStaysBelowOneHalf()
    {
        Complex[] path = Orbit.Points(Family.Mandelbrot, 0, 0.25, 5000);
        Assert.That(path.Select(stop => stop.Real), Is.Ordered);
        Assert.That(path[^1].Real, Is.InRange(0.499, 0.5));
    }

    // "In the whole gap, your head turns by nearly the same angle at every step." On the half circle this is about 0.1, 0.01 or 0.001.
    [Test]
    public void EveryStepInTheGapTurnsTheLookByTheSameAngle()
    {
        foreach (Gap gap in Gap.All)
        {
            double[] turns = [.. Enumerable.Range(1, gap.Steps).Select(step => Angle(gap, step - 1) - Angle(gap, step))];
            int[] inTheGap = [.. Enumerable.Range(1, gap.Steps).Where(step => Math.Abs(gap.Stop(step - 1).Real * gap.Distance) < 0.15)];
            Assert.That(inTheGap.Select(step => turns[step - 1] / gap.Distance), Is.All.InRange(0.8, 1.2), $"c = {gap.C}");
            Assert.That(inTheGap, Has.Length.GreaterThan(gap.Steps / 2));
            Assert.That(turns.Sum(), Is.InRange(0.92 * Math.PI, Math.PI), "almost half a turn");
        }

        static double Angle(Gap gap, int step) => (gap.Look(step) - Gap.Watcher).Phase;
    }

    [Test]
    public void TheDrawingOfTheGap()
    {
        foreach (Gap gap in Gap.All)
        {
            Assert.That(Enumerable.Range(0, gap.Steps + 1).Select(step => (gap.Look(step) - Gap.Watcher).Magnitude), Is.All.EqualTo(Gap.Radius).Within(1e-12));
            Assert.That(gap.Stop(0).Real * gap.Distance, Is.EqualTo(-0.5).Within(1e-12), "the path begins at 0");
            Assert.That(gap.NumberAt(0), Is.EqualTo(0.5));
        }

        Assert.That(Gap.All.Select(gap => gap.NumberAt(2)), Is.EqualTo(new[] { 0.7, 0.52, 0.502 }), "ten times larger each time");
        Assert.That(Gap.All[2].Number(Lang.De), Is.EqualTo("0,250001"));
        Assert.That(Gap.All[2].Sentence(Lang.En), Is.EqualTo("After 3140 steps, the path is further away than 2."));
        Assert.That(Gap.All[1].Sentence(Lang.De), Is.EqualTo("Nach 312 Schritten ist der Weg weiter weg als 2."));
    }

    // How a point of the whole set is found in the small copy: multiply it by this. The method is by Robert Munafo.
    private static Complex SizeOfTheCopy(out View view)
    {
        view = new View(Dive.Bottom.X, Dive.Bottom.Y, 4 / View.DeepestZoom);
        Complex c = new(Dive.Bottom.X.High, Dive.Bottom.Y.High), z = 0, slope = 1, sum = 1;
        for (int step = 1; step < 288; step++)
        {
            z = z * z + c;
            slope *= 2 * z;
            sum += 1 / slope;
        }

        return 1 / (sum * slope * slope);
    }
}

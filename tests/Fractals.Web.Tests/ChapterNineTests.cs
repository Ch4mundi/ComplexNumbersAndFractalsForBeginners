using System.Numerics;
using Fractals.Core;
using Fractals.Web.Client.Controls;
using Fractals.Web.Client.Demos;
using Fractals.Web.Client.Interop;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Tests;

/// <summary>What the experiments of chapter 9 calculate and say. How they look and grow is tested in the browser.</summary>
public class ChapterNineTests
{
    private static readonly PictureSize Desktop = new(1000, 600);
    private static readonly PictureSize Phone = new(640, 640);

    // ---------------------------------------------------------------- two neighbours

    // Calculated in another language. "After seven jumps, the two are already half a unit apart."
    [Test]
    public void TheDistanceOfTheNeighboursGrows()
    {
        Twins twins = new(new Complex(0.5, 0.6));
        double[] expected = [0.001, 0.0027, 0.0036, 0.0111, 0.0342, 0.0979, 0.2245, 0.5463, 1.0231, 1.0731, 1.9569, 3.2993];
        Assert.That(expected.Select((_, jumps) => twins.Distance(jumps)), Is.EqualTo(expected).Within(1e-4));
        Assert.That(twins.Second(0) - twins.First(0), Is.EqualTo(new Complex(0.001, 0)).Using<Complex>((a, b) => (a - b).Magnitude < 1e-12));
    }

    // Wherever the visitor drags the ring, the neighbours lose each other within a few dozen jumps.
    [Test]
    public void EveryStartOfTheRingLeadsToChaosAndToTheSamePicture()
    {
        double[] picture = Coarse(new Twins(new Complex(0.5, 0.6)), first: true);
        List<string> wrong = [];
        for (int x = -28; x <= 28; x += 8)
        {
            for (int y = -14; y <= 14; y += 7)
            {
                Twins twins = new(new Complex(x / 10.0, y / 10.0));
                int apart = Enumerable.Range(0, Twins.Most).First(jumps => twins.Distance(jumps) > 0.5);
                double difference = Math.Max(Difference(picture, Coarse(twins, first: true)), Difference(picture, Coarse(twins, first: false)));
                if (apart is < 5 or > 40 || difference > 0.09)
                {
                    wrong.Add($"{x / 10.0} {y / 10.0}: {apart} jumps, {difference:0.000}");
                }
            }
        }

        Assert.That(wrong, Is.Empty);

        // The share of all dots in each of 12 × 7 fields.
        static double[] Coarse(Twins twins, bool first)
        {
            double[] fields = new double[84];
            for (int i = 100; i <= Twins.Most; i++)
            {
                Complex place = first ? twins.First(i) : twins.Second(i);
                fields[(int)((place.Real + 3) * 2) + 12 * (int)((place.Imaginary + 1.75) * 2)] += 1.0 / (Twins.Most - 99);
            }

            return fields;
        }

        static double Difference(double[] a, double[] b) => a.Zip(b).Sum(pair => Math.Abs(pair.First - pair.Second)) / 2;
    }

    [Test]
    public void ThePlacesOfBothAlternate()
    {
        Twins twins = new(new Complex(-1, 0.3));
        Assert.That(twins.PlacesUntil(2).ToArray(), Is.EqualTo(new[] { twins.First(0), twins.Second(0), twins.First(1), twins.Second(1), twins.First(2), twins.Second(2) }));
        Assert.That(twins.KindsUntil(2).ToArray(), Is.EqualTo(new byte[] { 0, 1, 0, 1, 0, 1 }));
        Assert.That(twins.PlacesUntil(Twins.Most).Length, Is.EqualTo(40_002));
        Assert.That(twins.PlacesUntil(Twins.Most).ToArray().Where(place => !IsIn(place, Twins.Frame)), Is.Empty, "all dots can be seen");
        foreach (Complex corner in new Complex[] { new(-9, -9), new(9, 9) })
        {
            Assert.That(IsIn(Twins.TrackOfTheStart.Nearest(corner, Twins.Frame), Twins.Frame));
        }
    }

    [TestCase(0, "The yellow and the blue point are only a thousandth apart. One hides the other.", "Der gelbe und der blaue Punkt liegen nur ein Tausendstel auseinander. Einer verdeckt den anderen.")]
    [TestCase(1, "After one jump, they are 0.0027 apart.", "Nach einem Sprung liegen sie 0,0027 auseinander.")]
    [TestCase(7, "After 7 jumps, they are 0.55 apart.", "Nach 7 Sprüngen liegen sie 0,55 auseinander.")]
    [TestCase(20_000, "Each has jumped 20,000 times, and both have painted the same picture.", "Jeder ist 20.000-mal gesprungen, und beide haben dasselbe Bild gemalt.")]
    public void TheNeighboursAreDescribed(int jumps, string english, string german)
    {
        Twins twins = new(new Complex(0.5, 0.6));
        Assert.That((twins.Sentence(Lang.En, jumps), twins.Sentence(Lang.De, jumps)), Is.EqualTo((english, german)));
    }

    // ---------------------------------------------------------------- one point, a whole picture

    [Test]
    public void TheExamplesNeverEndInALoop()
    {
        Assert.That(Clouds.Examples.Where(example => example.Attractor.Loop(Attractor.Start) is not null), Is.Empty);
        Assert.That(Clouds.Examples.Select(example => example.Attractor.Rule), Is.EqualTo(new[]
        {
            AttractorRule.Clifford, AttractorRule.Clifford, AttractorRule.Clifford, AttractorRule.DeJong, AttractorRule.DeJong,
        }), "the first three follow a rule by Clifford Pickover");
        double[] settings = [.. Clouds.Examples.SelectMany(example => new[] { example.Attractor.A, example.Attractor.B, example.Attractor.C, example.Attractor.D })];
        Assert.That(settings.All(setting => Math.Abs(setting) <= Clouds.Largest && Math.Abs(setting * 100 - Math.Round(setting * 100)) < 1e-9), "the sliders can show them");
        Assert.That(Clouds.Examples.Select(example => example.Palette).Distinct().Count(), Is.EqualTo(5));
        Assert.That(Clouds.Examples.All(example => example.NameEn != example.NameDe));
    }

    // "With d = 0, only two dots are left of the shell, and with d = -0.5 there are four."
    [TestCase(0, 2)]
    [TestCase(-0.5, 4)]
    public void TheShellFallsApart(double d, int stops) =>
        Assert.That((Clouds.Examples[0].Attractor with { D = d }).Loop(Attractor.Start), Has.Length.EqualTo(stops));

    // Whatever the sliders say, every landing can be seen, on a computer as on a phone.
    [Test]
    public void ThePictureHoldsEveryLanding()
    {
        Random random = new(9);
        List<string> wrong = [];
        for (int i = 0; i < 300; i++)
        {
            Attractor attractor = new(i % 2 == 0 ? AttractorRule.Clifford : AttractorRule.DeJong, Lot(), Lot(), Lot(), Lot());
            HitMap map = new(View.Around(Clouds.Frame(attractor), i % 3 == 0 ? Phone : Desktop), i % 3 == 0 ? Phone : Desktop);
            attractor.Jump(attractor.Arrive(Attractor.Start), 2000, map);
            if (map.Hits != 2000)
            {
                wrong.Add($"{attractor}: {map.Hits}");
            }
        }

        Assert.That(wrong, Is.Empty);

        double Lot() => Math.Round(6 * random.NextDouble() - 3, 2);
    }

    [TestCase(null, true, "The picture is growing.", "Das Bild wächst.")]
    [TestCase(null, false, "The picture is finished. More jumps would hardly change it.", "Das Bild ist fertig. Mehr Sprünge würden es kaum noch ändern.")]
    [TestCase(1, true, "The point comes to rest. Nothing is left but a single dot.", "Der Punkt kommt zur Ruhe. Übrig bleibt nur ein einziger Tupfer.")]
    [TestCase(2, true, "The point ends in a loop. Nothing is left but 2 dots.", "Der Punkt endet in einer Schleife. Übrig bleiben nur 2 Tupfer.")]
    [TestCase(8, false, "The point ends in a loop. Nothing is left but 8 dots.", "Der Punkt endet in einer Schleife. Übrig bleiben nur 8 Tupfer.")]
    public void TheCloudIsDescribed(int? stops, bool isGrowing, string english, string german) =>
        Assert.That((Clouds.Sentence(Lang.En, stops, isGrowing), Clouds.Sentence(Lang.De, stops, isGrowing)), Is.EqualTo((english, german)));

    // ---------------------------------------------------------------- closer and closer

    [Test]
    public void TheWholeRibbonCanBeSeenAndTheRingLiesOnALine()
    {
        foreach (PictureSize size in new[] { Desktop, Phone })
        {
            View whole = Closer.Whole(size);
            HitMap map = Count(whole, size, 1_000_000);
            Assert.That(map.Hits, Is.EqualTo(1_000_000));

            // Within the ring, there are hits. It has a radius of 12 pixels, and here a pixel is about as large as on the page.
            View ring = new(Closer.Place.Real, Closer.Place.Imaginary, 12 * whole.PixelStep(size));
            Assert.That(Count(ring, new PictureSize(12, 12), 1_000_000).Hits, Is.GreaterThan(200));
        }
    }

    // "What looked like one line is a bundle of lines, and each of them is a bundle again." Always in the same small part around the ring,
    // which is six pixels high in the whole picture.
    [Test]
    public void EachEnlargementShowsMoreLinesAtTheSamePlace()
    {
        View view = Closer.Whole(Desktop);
        List<double> lines = [];
        for (int level = 0, reach = 3; level <= Closer.Deepest; level++, reach *= 5)
        {
            if (level > 0)
            {
                view = Closer.Around(Closer.Place, view);
            }

            lines.Add(LinesIn(view, reach, level == 2 ? 200_000_000 : 20_000_000));
        }

        Assert.That(view.Width * 25, Is.EqualTo(Closer.Whole(Desktop).Width).Within(1e-12));
        string all = string.Join(", ", lines);
        Assert.That(lines[0], Is.LessThan(1.6), all);
        Assert.That(lines[1], Is.GreaterThan(1.9), all);
        Assert.That(lines[2], Is.GreaterThan(2 * lines[1]), all);

        // On average over 20 columns beside the middle: how many groups of hits lie on top of each other, with empty pixels between them.
        static double LinesIn(View view, int reach, int jumps)
        {
            HitMap map = Count(view, Desktop, jumps);
            (double x, double y) = ((Closer.Place.Real - view.X.High) / view.PixelStep(Desktop) + 500, 300 - (Closer.Place.Imaginary - view.Y.High) / view.PixelStep(Desktop));
            int groups = 0;
            for (int column = (int)x - 10; column < (int)x + 10; column++)
            {
                bool wasHit = false;
                for (int row = (int)y - reach; row <= (int)y + reach; row++)
                {
                    bool isHit = map.Counts[row * 1000 + column] > 0;
                    groups += isHit && !wasHit ? 1 : 0;
                    wasHit = isHit;
                }
            }

            return groups / 20.0;
        }
    }

    // "Like the coast in chapter 4, it has a dimension between 1 and 2 [...] The veils of the shell [...] fill an area. Its dimension is 2."
    [Test]
    public void TheRibbonIsAFractalAndTheShellAnArea()
    {
        Assert.That(DimensionOf(Closer.Ribbon), Is.InRange(1.2, 1.8));
        Assert.That(DimensionOf(Clouds.Examples[0].Attractor), Is.GreaterThan(1.93));

        // How many times as many boxes are hit if they are a quarter as wide.
        static double DimensionOf(Attractor attractor)
        {
            double[] boxes = [.. new[] { 128, 512 }.Select(count =>
            {
                HitMap map = new(new View(0, 0, 6), new PictureSize(count, count));
                attractor.Jump(attractor.Arrive(Attractor.Start), 40_000_000, map);
                double hit = 0;
                foreach (int hits in map.Counts)
                {
                    hit += hits > 0 ? 1 : 0;
                }

                return hit;
            })];
            return Math.Log2(boxes[1] / boxes[0]) / 2;
        }
    }

    [TestCase(0, 0, 0, "This is the whole picture. The ring marks the place that you can enlarge.", "Das ist das ganze Bild. Der Ring markiert die Stelle, die du vergrößern kannst.")]
    [TestCase(1, 10_000, 1_600, "Everything is now 5 times as large.", "Alles ist jetzt 5-mal so groß.")]
    [TestCase(1, 10_000_000, 1_590_000, "Everything is now 5 times as large. Of 6.3 jumps, only one still lands in this picture.", "Alles ist jetzt 5-mal so groß. Von 6,3 Sprüngen landet nur noch einer in diesem Bild.")]
    [TestCase(2, 75_000_000, 100_000, "Everything is now 25 times as large. Of 750 jumps, only one still lands in this picture.", "Alles ist jetzt 25-mal so groß. Von 750 Sprüngen landet nur noch einer in diesem Bild.")]
    [TestCase(2, 3_000_000, 1_999, "The point hardly ever lands here, or never. Go back and choose a place on a line.", "Hier landet der Punkt so gut wie nie. Geh zurück und wähl eine Stelle auf einer Linie.")]
    public void TheEnlargementIsDescribed(int level, long jumps, long hits, string english, string german) =>
        Assert.That((Plain(Closer.Sentence(Lang.En, level, jumps, hits)), Plain(Closer.Sentence(Lang.De, level, jumps, hits))), Is.EqualTo((english, german)));

    // On its first place, the visitor must not be told that the point never comes by.
    [Test]
    public void AtTheRingThereIsAlwaysEnoughToSee()
    {
        foreach (PictureSize size in new[] { Desktop, Phone })
        {
            View close = Closer.Around(Closer.Place, Closer.Around(Closer.Place, Closer.Whole(size)));
            HitMap map = Count(close, size, 3_000_000);
            Assert.That(3_000_000.0 / map.Hits, Is.InRange(500, 1200), $"{size}");
            Assert.That(Closer.Sentence(Lang.En, 2, 3_000_000, map.Hits), Does.StartWith("Everything is now 25"));
        }
    }

    // ---------------------------------------------------------------- all paths at once

    [Test]
    public void ALotLiesOnTheMapAndHasFewDigits()
    {
        Random random = new(2);
        Complex[] lots = [.. Enumerable.Range(0, 5000).Select(_ => Buddha.Lot(random))];
        Assert.That(lots.Where(c => !IsIn(c, MapPicture.Whole.Area)), Is.Empty);
        Assert.That(lots.Select(c => PlaneNumber.Write(Lang.En, c, 3).Length).Max(), Is.LessThanOrEqualTo("−1.234 − 1.234i".Length));

        // "Press “Random c” several times": some paths stay, and most of the others flee soon.
        double staying = lots.Count(c => JuliaSet.StepsUntilZeroFlees(Family.Mandelbrot, c) is null) / 5000.0;
        Assert.That(staying, Is.InRange(0.18, 0.22));
    }

    [Test]
    public void ThePictureOfAllPathsIsASquare()
    {
        Area frame = Buddha.Frame;
        Assert.That(frame.XMax - frame.XMin, Is.EqualTo(frame.YMax - frame.YMin).Within(1e-12));
        Assert.That(Buddhabrot.Widest, Is.GreaterThan(new[] { frame.XMin, frame.YMin, frame.XMax, frame.YMax }.Max(Math.Abs)), "no edge of the lots can be seen");
        Assert.That(Enumerable.Range(0, 4).Select(Buddha.LimitOf), Is.EqualTo(new[] { 20, 200, 2000, 2000 }));
    }

    [TestCase(null, null, null, 2, "Try a random c. On the map, you will see its path from 0.", "Lass ein c auslosen. Auf der Karte siehst du seinen Weg ab der 0.")]
    [TestCase(null, null, true, 2, "The picture is growing.", "Das Bild wächst.")]
    [TestCase(null, null, false, 0, "The picture is finished. More paths would hardly change it.", "Das Bild ist fertig. Mehr Wege würden es kaum noch ändern.")]
    [TestCase(-0.1, 0.2, null, 2, "This path stays. It does not count.", "Dieser Weg bleibt da. Er zählt nicht.")]
    [TestCase(1.0, 1.0, null, 0, "This path flees after 2 steps. All its stops count.", "Dieser Weg flieht nach 2 Schritten. Alle seine Stopps zählen.")]
    [TestCase(-0.75, 0.1, null, 0, "This path flees only after 33 steps. That is too late for this picture.", "Dieser Weg flieht erst nach 33 Schritten. Das ist zu spät für dieses Bild.")]
    [TestCase(-0.75, 0.1, true, 1, "This path flees after 33 steps. All its stops count.", "Dieser Weg flieht nach 33 Schritten. Alle seine Stopps zählen.")]
    [TestCase(-0.75, 0.1, false, 3, "This path flees after 33 steps. All its stops count.", "Dieser Weg flieht nach 33 Schritten. Alle seine Stopps zählen.")]
    [TestCase(-2.05, 0.1, null, 3, "This path flees after one step. Its only stop counts.", "Dieser Weg flieht nach einem Schritt. Sein einziger Stopp zählt.")]
    public void ThePathsAreDescribed(double? x, double? y, bool? isGrowing, int choice, string english, string german)
    {
        BuddhaPath? path = x is null ? null : new Buddhabrot(new View(0, 0, 4), new PictureSize(4, 4), new Random(1)).Add(new Complex(x.Value, y!.Value));
        Assert.That((Buddha.Sentence(Lang.En, path, choice, isGrowing), Buddha.Sentence(Lang.De, path, choice, isGrowing)), Is.EqualTo((english, german)));
    }

    [TestCase(0, "0", "0")]
    [TestCase(1, "1", "1")]
    [TestCase(999, "999", "999")]
    [TestCase(1_234_567, "1.2 million", "1,2 Millionen")]
    [TestCase(40_000_000, "40 million", "40 Millionen")]
    public void TheNumbersAreCounted(long drawn, string english, string german) =>
        Assert.That((Plain(Buddha.Number(Lang.En, drawn)), Plain(Buddha.Number(Lang.De, drawn))), Is.EqualTo((english, german)));

    [Test]
    public void TheTextNamesTheNumberOfLots() => Assert.That(Buddha.Most, Is.EqualTo(40_000_000));

    // ----------------------------------------------------------------

    private static HitMap Count(View view, PictureSize size, int jumps)
    {
        HitMap map = new(view, size);
        Closer.Ribbon.Jump(Closer.Ribbon.Arrive(Attractor.Start), jumps, map);
        return map;
    }

    private static bool IsIn(Complex place, Area area) =>
        place.Real >= area.XMin && place.Real <= area.XMax && place.Imaginary >= area.YMin && place.Imaginary <= area.YMax;

    // Without the invisible characters that keep a number and its word on one line.
    private static string Plain(string text) => text.Replace("\u2060", "").Replace('\u00A0', ' ');
}

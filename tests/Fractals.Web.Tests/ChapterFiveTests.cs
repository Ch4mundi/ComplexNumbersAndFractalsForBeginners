using System.Numerics;
using Fractals.Core;
using Fractals.Web.Client.Demos;
using Fractals.Web.Client.Interop;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Tests;

/// <summary>What the experiments of chapter 5 calculate and say. How they move is tested in the browser.</summary>
public class ChapterFiveTests
{
    private const int Most = 150;

    private static readonly Area Everything = new(-10, -10, 10, 10);
    private static readonly Complex I = Complex.ImaginaryOne;

    // The calculator of the first paragraph: "almost nothing" and "almost 200,000".
    [Test]
    public void SevenTimesOnTheCalculator()
    {
        double small = 0.9, large = 1.1;
        for (int i = 0; i < 7; i++)
        {
            small *= small;
            large *= large;
        }

        Assert.That(small, Is.LessThan(0.000002));
        Assert.That(large, Is.InRange(195_000, 200_000));
        Assert.That(Squares.Length(0.9, 7), Is.EqualTo(small).Within(1e-12));
        Assert.That(Squares.Length(1.1, 7), Is.EqualTo(large).Within(1e-6));
    }

    [Test]
    public void SquaringSquaresTheLengthAndDoublesTheDirection()
    {
        foreach (double length in new[] { 0.1, 0.55, 0.95, 1, 1.05, 1.5 })
        {
            for (int degrees = 0; degrees < 360; degrees += 7)
            {
                Complex start = Polar.At(degrees, length);
                Complex[] way = Squares.Way(start, 3);

                Assert.That((way[0] - start).Magnitude, Is.LessThan(1e-12));
                for (int i = 1; i < way.Length; i++)
                {
                    Assert.That((way[i] - way[i - 1] * way[i - 1]).Magnitude, Is.LessThan(1e-9 * way[i].Magnitude + 1e-12));
                }
            }
        }
    }

    [TestCase(0.9, 40, 0, "This is the start: length 0.9, direction 40°.", "Das ist der Start: Länge 0,9, Richtung 40°.")]
    [TestCase(0.9, 40, 3, "The length 0.656 becomes 0.43, and the direction 160° becomes 320°. The path leads to 0.",
        "Aus der Länge 0,656 wird 0,43, und aus der Richtung 160° wird 320°. Der Weg führt zur 0.")]
    [TestCase(0.9, 40, 4, "The length 0.43 becomes 0.185, and the direction 320° becomes 640°, the same as 280°. The path leads to 0.",
        "Aus der Länge 0,43 wird 0,185, und aus der Richtung 320° wird 640°, also 280°. Der Weg führt zur 0.")]
    [TestCase(1.05, 40, 1, "The length 1.05 becomes 1.103, and the direction 40° becomes 80°. The path flees.",
        "Aus der Länge 1,05 wird 1,103, und aus der Richtung 40° wird 80°. Der Weg flieht.")]
    [TestCase(1, 120, 1, "The length stays 1, and the direction 120° becomes 240°. ", "Die Länge bleibt 1, und aus der Richtung 120° wird 240°. ")]
    [TestCase(1, 120, 2, "The length stays 1, and the direction 240° becomes 480°, the same as 120°. It has been there before: a loop of 2 stops.",
        "Die Länge bleibt 1, und aus der Richtung 240° wird 480°, also 120°. Dort war er schon: eine Schleife mit 2 Stopps.")]
    [TestCase(1, 0, 1, "The length stays 1, and the direction 0° becomes 0°. From now on it stays there.",
        "Die Länge bleibt 1, und aus der Richtung 0° wird 0°. Ab jetzt bleibt er dort.")]
    public void SquaringIsDescribed(double length, int degrees, int steps, string english, string german)
    {
        Assert.That(Squares.Sentence(Lang.En, Polar.At(degrees, length), steps), Is.EqualTo(english));
        Assert.That(Squares.Sentence(Lang.De, Polar.At(degrees, length), steps), Is.EqualTo(german));
    }

    // "Two starts that are 1° apart are 128° apart after seven steps", and the loops of the text and the first question.
    [Test]
    public void OnTheCircleEverySmallDifferenceDoubles()
    {
        for (int degrees = 0; degrees < 360; degrees++)
        {
            Complex start = Polar.At(degrees), next = Polar.At(degrees + 1);
            Assert.That((Squares.Degrees(next, 7) - Squares.Degrees(start, 7) + 360) % 360, Is.EqualTo(128));
            Assert.That(Squares.CompareWithOne(start), Is.Zero);
            Assert.That(Squares.Way(start, 40).Select(stop => stop.Magnitude), Has.All.EqualTo(1).Within(1e-12), "it never leaves the circle");
            Assert.That(Squares.End(start), Is.LessThanOrEqualTo(15));
        }

        Assert.That(Directions(120), Is.EqualTo(new[] { 120, 240 }));
        Assert.That(Directions(60), Is.EqualTo(new[] { 120, 240 }));
        Assert.That(Directions(72), Is.EqualTo(new[] { 72, 144, 288, 216 }));
        Assert.That(Directions(90), Is.EqualTo(new[] { 0 }));

        static int[] Directions(int degrees) => [.. Squares.Loop(Polar.At(degrees)).Select(Powers.Degrees)];
    }

    [Test]
    public void TheRingCanBePutExactlyOnTheCircle()
    {
        Complex place = Squares.TrackOfTheStart.Nearest(Polar.At(120.3, 1.02), Everything);

        Assert.That(Squares.CompareWithOne(place), Is.Zero);
        Assert.That(Powers.Degrees(place), Is.EqualTo(120));
        Assert.That(Squares.CompareWithOne(Squares.TrackOfTheStart.Step(place, 0, 1, Everything)), Is.EqualTo(1));
        Assert.That(Squares.CompareWithOne(Squares.TrackOfTheStart.Step(place, 0, -1, Everything)), Is.EqualTo(-1));
    }

    // The table of the text, calculated by hand.
    [Test]
    public void ThePathsOfTheTable()
    {
        Assert.That(From0(-1, 4), Is.EqualTo(new Complex[] { 0, -1, 0 }), "its end is known after two steps");
        Assert.That(From0(I, 5), Is.EqualTo(new[] { 0, I, -1 + I, -I, -1 + I }));
        Assert.That(From0(1, 5), Is.EqualTo(new Complex[] { 0, 1, 2, 5, 26, 677 }));
        Assert.That(From0(-0.5, 4).Select(stop => Math.Round(stop.Real, 2)), Is.EqualTo(new[] { 0, -0.5, -0.25, -0.44, -0.31 }));
        Assert.That(Journey.Of(0, -0.5, Most).Sentence(Lang.En), Is.EqualTo("The path comes to rest at −0.37."));
        Assert.That(From0(-2, 5), Is.EqualTo(new Complex[] { 0, -2, 2, 2 }), "the last question");

        static Complex[] From0(Complex c, int steps) => Journey.Of(0, c, Most).Way(steps).ToArray();
    }

    [TestCase(-0.5, 0, "The path comes to rest at −0.37.", "Der Weg kommt bei −0,37 zur Ruhe.")]
    [TestCase(-2, 0, "The path comes to rest at 2.", "Der Weg kommt bei 2 zur Ruhe.")]
    [TestCase(-1, 0, "The path ends in a loop of 2 stops.", "Der Weg endet in einer Schleife mit 2 Stopps.")]
    [TestCase(1, 0, "The path flees: after 3 steps it is further away than 2.", "Der Weg flieht: Nach 3 Schritten ist er weiter weg als 2.")]
    [TestCase(1.2, 1.6, "The path flees: after 2 steps it is further away than 2.", "Der Weg flieht: Nach 2 Schritten ist er weiter weg als 2.")]
    [TestCase(-1.9, 0, "The path does not flee, but even after 10,000 steps no loop can be seen.",
        "Der Weg flieht nicht, aber auch nach 10.000 Schritten ist keine Schleife zu erkennen.")]
    public void TheEndIsDescribed(double real, double imaginary, string english, string german)
    {
        Journey journey = Journey.Of(0, new Complex(real, imaginary), Most);

        Assert.That(Plain(journey.Sentence(Lang.En)), Is.EqualTo(english));
        Assert.That(Plain(journey.Sentence(Lang.De)), Is.EqualTo(german));
    }

    [Test]
    public void OneStepIsDescribedInTwoHalves()
    {
        Journey journey = Journey.Of(new Complex(0, 0.7), new Complex(-0.4, -0.4), Most);

        Assert.That(journey.Fate, Is.EqualTo(Fate.Rests), "at the beginning, \"Keep going\" shows a path that stays");
        Assert.That(journey.End, Is.InRange(15, 40));
        Assert.That(Journey.Of(new Complex(0, 0.7), new Complex(-0.95, 0.1), Most).Loop, Has.Length.EqualTo(2), "near -1 the visitor finds a loop, as the hint says");
        Assert.That(Plain(journey.LastStep(Lang.En, 1)), Is.EqualTo("Step 1: z² is −0.49, and z² + c is −0.89 − 0.4i."));
        Assert.That(Plain(journey.LastStep(Lang.De, 1)), Is.EqualTo("Schritt 1: z² ist −0,49, und z² + c ist −0,89 − 0,4i."));
        Assert.That(Plain(Journey.Of(1, 1, Most).Sentence(Lang.En)), Is.EqualTo("The path flees: after 2 steps it is further away than 2."));
        Assert.That(Plain(Journey.Of(new Complex(1, 0.5), new Complex(0.4, 0.8), Most).Sentence(Lang.De)), Is.EqualTo("Der Weg flieht: Nach einem Schritt ist er weiter weg als 2."));
    }

    // Without c, the second experiment is the first one again, also on the circle, where rounding would push the path off.
    [Test]
    public void WithoutCTheCircleIsTheBorder()
    {
        for (int x = -40; x <= 40; x++)
        {
            for (int y = -40; y <= 40; y++)
            {
                int square = x * x + y * y;
                if (square > 1600)
                {
                    continue;
                }

                Journey journey = Journey.Of(new Complex(x / 20.0, y / 20.0), 0, Most);
                bool returns = square == 400 && (x == 0 || y == 0);
                Fate expected = square > 400 ? Fate.Flees : square < 400 || returns ? Fate.Rests : Fate.Wanders;
                Assert.That(journey.Fate, Is.EqualTo(expected), $"{x / 20.0} + {y / 20.0}i");
                if (square == 400)
                {
                    Assert.That(journey.Way(Most).ToArray().Select(stop => stop.Magnitude), Has.All.EqualTo(1).Within(1e-12));
                }
            }
        }
    }

    // Exact fractions decide which paths return exactly. Rounded numbers would let 1.5 with c = -0.75 or 1.2 with c = -0.24 slip away.
    [Test]
    public void PathsThatReturnExactlyAreRecognised()
    {
        int found = 0;
        // All of them lie at multiples of a quarter. A search through every start and c, too slow for here, has found no other.
        for (int a = -40; a <= 40; a += 5)
        {
            for (int b = -40; b <= 40; b += 5)
            {
                for (int x = -40; x <= 40; x += 5)
                {
                    for (int y = -40; y <= 40; y += 5)
                    {
                        if (a * a + b * b <= 1600 && x * x + y * y <= 1600 && ExactLoop(x, y, a, b) is { } length)
                        {
                            Journey journey = Journey.Of(new Complex(x / 20.0, y / 20.0), new Complex(a / 20.0, b / 20.0), Most);
                            Assert.That(journey.Loop, Has.Length.EqualTo(length), $"start {x / 20.0} + {y / 20.0}i, c = {a / 20.0} + {b / 20.0}i");
                            found++;
                        }
                    }
                }
            }
        }

        Assert.That(found, Is.EqualTo(101), "as many as the complete search has found");
        Assert.That(Journey.Of(1.2, -0.24, Most).Sentence(Lang.En), Is.EqualTo("The path comes to rest at 1.2."));
    }

    // With c = -2 every start from -2 to 2 on the number line stays, and hardly one of them ever has a loop.
    [Test]
    public void WithMinusTwoTheNumberLineStays()
    {
        for (int x = -40; x <= 40; x++)
        {
            Journey journey = Journey.Of(x / 20.0, -2, Most);
            Assert.That(journey.Fate, Is.EqualTo(x % 20 == 0 ? Fate.Rests : Fate.Wanders), $"{x / 20.0}");
        }
    }

    // The two slowest flights take more than 10,000 steps, and beyond 280 steps nobody can be sure of the exact number.
    [TestCase(-1.1, 0.23)]
    [TestCase(-1.1, -0.23)]
    [TestCase(-1.22, 0.12)]
    [TestCase(-1.36, 0.03)]
    public void ALateFlightIsAFlight(double x, double y)
    {
        Journey journey = Journey.Of(0, new Complex(x, y), Most);
        Assert.That(journey.Fate, Is.EqualTo(Fate.Flees));
        Assert.That(journey.FleesAfter, Is.GreaterThan(Journey.ExactlyCounted));
        Assert.That(Plain(journey.Sentence(Lang.En)), Is.EqualTo("The path flees, but only after more than 200 steps."));
        Assert.That(Plain(journey.Sentence(Lang.De)), Is.EqualTo("Der Weg flieht, aber erst nach mehr als 200 Schritten."));
        Assert.That(journey.Way(Most).Length, Is.EqualTo(Most + 1));
    }

    // What the grey circle promises, for every start and c that the rings can reach.
    [Test]
    public void NoPathComesBackFromBeyondTheGreyCircle()
    {
        var random = new Random(5);
        for (int i = 0; i < 3000; i++)
        {
            Complex start = Reachable(), c = Reachable();
            Journey journey = Journey.Of(start, c, Most);
            Complex[] way = journey.Way(int.MaxValue).ToArray();
            int beyond = Array.FindIndex(way, stop => stop.Magnitude > 2 + 1e-9);

            Assert.That(beyond >= 0, Is.EqualTo(journey.Fate == Fate.Flees), $"start {start}, c = {c}");
            if (beyond >= 0)
            {
                Assert.That(beyond, Is.EqualTo(journey.FleesAfter));
                Assert.That(way[beyond..].Select(stop => stop.Magnitude), Is.Ordered.Ascending);
            }
        }

        Complex Reachable()
        {
            while (true)
            {
                Complex place = new(random.Next(-40, 41) / 20.0, random.Next(-40, 41) / 20.0);
                if (place.Magnitude <= 2)
                {
                    return place;
                }
            }
        }
    }

    // The second question: 2.1, then at least 2.41, 3.8 and 12.5. And the formula: the part beyond 2 becomes more than four times as large.
    [Test]
    public void TheNumbersOfTheSecondQuestion()
    {
        double[] least = [2.1, 0, 0, 0];
        for (int i = 1; i < least.Length; i++)
        {
            least[i] = least[i - 1] * least[i - 1] - 2;
        }

        Assert.That(least[1], Is.EqualTo(2.41).Within(1e-9));
        Assert.That(least[2], Is.InRange(3.8, 3.81));
        Assert.That(least[3], Is.InRange(12.5, 12.51));
        Assert.That(Family.Mandelbrot.Next(new Complex(1, 1), -1), Is.EqualTo(new Complex(-1, 2)), "the example of the formula");
    }

    // "On the way to -1 this happens at -0.75", "above 0, but not as high up as i", and "Show me one".
    [Test]
    public void LoopsAreWhereTheTextSaysTheyAre()
    {
        for (int i = 0; i <= 100; i++)
        {
            Assert.That(Journey.Of(0, -i / 100.0, Most).Loop, Has.Length.EqualTo(i <= 75 ? 1 : 2), $"-{i / 100.0}");
        }

        Assert.That(Finds.Examples, Has.Count.EqualTo(Finds.Most));
        for (int stops = 1; stops <= Finds.Most; stops++)
        {
            Assert.That(Journey.Of(0, Finds.Examples[stops - 1], Most).Loop, Has.Length.EqualTo(stops));
        }

        Assert.That(Finds.Examples[2].Real, Is.Zero.Within(0.15));
        Assert.That(Finds.Examples[2].Imaginary, Is.InRange(0.6, 0.9));
    }

    // Each number that can be collected belongs to at least 45 places, so a visitor can find it by dragging.
    [Test]
    public void EveryNumberCanBeFound()
    {
        var places = new int[Finds.Most + 1];
        for (int i = -200; i <= 50; i++)
        {
            for (int j = 0; j <= 115; j++)
            {
                int stops = Journey.Of(0, new Complex(i / 100.0, j / 100.0), 1).Loop.Length;
                if (stops is > 0 and <= Finds.Most)
                {
                    places[stops] += j == 0 ? 1 : 2;
                }
            }
        }

        Assert.That(places[1..], Has.All.GreaterThanOrEqualTo(45));
        Assert.That(places[3], Is.GreaterThan(500));
    }

    [Test]
    public void FindsAreRemembered()
    {
        var finds = new Finds();
        Assert.That(finds.Missing, Is.EqualTo(1));
        foreach (Complex c in new Complex[] { -1, 0, -1, new(-0.12, 0.75), new(-0.12, 0.74), 1, -1.9, new(-0.7, 0.28) })
        {
            finds.Add(Journey.Of(0, c, Most));
        }

        Assert.That(finds.Places, Is.EqualTo(new Complex[] { -1, 0, new(-0.12, 0.75), new(-0.12, 0.74), new(-0.7, 0.28) }), "each only once, and none that flees");
        Assert.That(finds.Kinds, Is.EqualTo(new byte[] { 1, 0, 2, 2, 3 }), "11 stops are white like 4");
        Assert.That(finds.FirstWith(3), Is.EqualTo(new Complex(-0.12, 0.75)));
        Assert.That(finds.FirstWith(4), Is.Null);
        Assert.That(finds.Missing, Is.EqualTo(4));
        Assert.That(Finds.Colours, Is.EqualTo(new[] { Colour.Arrow1, Colour.Arrow2, Colour.Arrow3, Colour.Chalk }), "yellow, blue, pink and white, as the text says");
    }

    // After how many steps the path is at a place where it has been, calculated with whole numbers. Null if that takes longer than eight.
    private static int? ExactLoop(int x, int y, int a, int b)
    {
        List<(BigInteger X, BigInteger Y, BigInteger Below)> stops = [(x, y, 20)];
        while (stops.Count < 8)
        {
            (BigInteger u, BigInteger v, BigInteger below) = stops[^1];
            if (u * u + v * v > 4 * below * below)
            {
                return null;
            }

            BigInteger square = below * below;
            (BigInteger X, BigInteger Y, BigInteger Below) next = (u * u - v * v + a * square / 20, 2 * u * v + b * square / 20, square);
            int first = stops.FindIndex(stop => stop.X * next.Below == next.X * stop.Below && stop.Y * next.Below == next.Y * stop.Below);
            if (first >= 0)
            {
                return stops.Count - first;
            }

            stops.Add(next);
        }

        return null;
    }

    private static string Plain(string text) => text.Replace('\u00A0', ' ');
}

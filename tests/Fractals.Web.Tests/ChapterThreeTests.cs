using System.Numerics;
using Fractals.Core;
using Fractals.Web.Client.Controls;
using Fractals.Web.Client.Demos;
using Fractals.Web.Client.Interop;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Tests;

/// <summary>What the experiments of chapter 3 calculate and say. How they move is tested in the browser.</summary>
public class ChapterThreeTests
{
    private static readonly double[] Lengths = [0.5, 1, 1.5, 2];
    private static readonly int[] Directions = [.. Enumerable.Range(0, 24).Select(i => 15 * i)];

    [Test]
    public void BothCalculationsAgreeWithTheMultiplication()
    {
        foreach (int first in Directions)
        {
            foreach (int second in Directions)
            {
                Complex product = Polar.At(first, 1.5) * Polar.At(second, 2);
                string text = Plain(Powers.Directions(Lang.En, first, second));

                Assert.That(text, Does.StartWith($"{first}° + {second}° = {first + second}°"));
                Assert.That(text, Does.EndWith($" {Powers.Degrees(product)}°"), "the direction that the arrow has");
                Assert.That(product.Magnitude, Is.EqualTo(3).Within(1e-12));
            }
        }
    }

    [TestCase(180, 180, "180° + 180° = 360°, the same as 0°", "180° + 180° = 360°, dasselbe wie 0°")]
    [TestCase(30, 45, "30° + 45° = 75°", "30° + 45° = 75°")]
    [TestCase(345, 345, "345° + 345° = 690°, the same as 330°", "345° + 345° = 690°, dasselbe wie 330°")]
    [TestCase(0, 345, "0° + 345° = 345°", "0° + 345° = 345°")]
    public void DirectionsAreAdded(int first, int second, string english, string german)
    {
        Assert.That(Plain(Powers.Directions(Lang.En, first, second)), Is.EqualTo(english));
        Assert.That(Plain(Powers.Directions(Lang.De, first, second)), Is.EqualTo(german));
    }

    // With two decimals, every product of two of these lengths is written without rounding.
    [Test]
    public void LengthsAreMultipliedAndNothingIsRounded()
    {
        foreach (double first in Lengths)
        {
            foreach (double second in Lengths)
            {
                Assert.That(Math.Round(first * second, 2), Is.EqualTo(first * second));
            }
        }

        Assert.That(Plain(Powers.Lengths(Lang.De, 1.5, 0.5)), Is.EqualTo("1,5 · 0,5 = 0,75"));
        Assert.That(Plain(Powers.Lengths(Lang.En, 1.5, 1.5)), Is.EqualTo("1.5 · 1.5 = 2.25"));
    }

    [Test]
    public void TheExampleOfTheText()
    {
        Complex[] way = Powers.Way(new Complex(1, 1), 4);

        Assert.That(way, Is.EqualTo(new Complex[] { 1, new(1, 1), new(0, 2), new(-2, 2), -4 }));
        Assert.That(Plain(Powers.After(Lang.En, new Complex(1, 1), 3)), Is.EqualTo("After 3 steps: −2 + 2i, length 2.828"));
        Assert.That(Plain(Powers.After(Lang.De, new Complex(1, 1), 1)), Is.EqualTo("Nach einem Schritt: 1 + i, Länge 1,414"));
    }

    [TestCase(0.9, 0, 44, "After 44 steps: 0.01, length 0.01")]
    [TestCase(0.1, 0.1, 3, "After 3 steps: −0.002 + 0.002i, length 0.003")]
    [TestCase(0, 0, 1, "After one step: 0, length 0")]
    public void SmallNumbersDoNotLookLikeZero(double real, double imaginary, int end, string expected)
    {
        Complex w = new(real, imaginary);

        Assert.That(Powers.End(w), Is.EqualTo(end));
        Assert.That(Plain(Powers.After(Lang.En, w, end)), Is.EqualTo(expected));
    }

    // All places that the ring can reach. The sentence, the length above it and the way have to say the same.
    [Test]
    public void LongerShorterOrExactlyOne()
    {
        List<Complex> exactlyOne = [];
        for (int x = -15; x <= 15; x++)
        {
            for (int y = -15; y <= 15; y++)
            {
                Complex w = new(Math.Round(x * Powers.Snap, 12), Math.Round(y * Powers.Snap, 12));
                int compared = Powers.CompareWithOne(w);
                string written = PlaneNumber.Write(Lang.En, w.Magnitude, 3);
                Complex end = Powers.Way(w, Powers.End(w))[^1];

                Assert.That(written == "1", Is.EqualTo(compared == 0), $"{w}: {written}");
                Assert.That(end.Magnitude, compared switch
                {
                    > 0 => Is.GreaterThan(1.1),
                    < 0 => Is.LessThan(0.9),
                    _ => Is.EqualTo(1).Within(1e-12),
                }, $"{w}");
                if (compared == 0)
                {
                    exactlyOne.Add(w);
                }
            }
        }

        // 1, i, -1, -i and the eight with 0.6 and 0.8.
        Assert.That(exactlyOne, Has.Count.EqualTo(12));
        Assert.That(exactlyOne, Does.Contain(new Complex(0.6, 0.8)));
    }

    [Test]
    public void EveryNumberOfTheLastExperimentComesBackAndNotEarlier()
    {
        for (int degrees = 0; degrees < 360; degrees += Powers.SnapInDegrees)
        {
            (int steps, int rounds) = Powers.Return(degrees);
            Complex[] way = Powers.Way(Polar.At(degrees), steps);

            Assert.That((way[steps] - 1).Magnitude, Is.LessThan(1e-12), $"{degrees}°");
            Assert.That(way[1..steps].All(place => (place - 1).Magnitude > 0.01), $"{degrees}°, not earlier");
            Assert.That(steps * degrees, Is.EqualTo(360 * rounds), $"{degrees}°");
        }
    }

    // What the text asks for.
    [TestCase(3, new[] { 120, 240 })]
    [TestCase(5, new[] { 72, 144, 216, 288 })]
    [TestCase(8, new[] { 45, 135, 225, 315 })]
    public void TheShapesOfTheTextCanBeFound(int steps, int[] expected) =>
        Assert.That(Enumerable.Range(0, 120).Select(i => i * Powers.SnapInDegrees).Where(degrees => Powers.Return(degrees).Steps == steps), Is.EqualTo(expected));

    [TestCase(120, "3 · 120° = 360°", "that is once around", "also einmal herum")]
    [TestCase(144, "5 · 144° = 720°", "that is twice around", "also zweimal herum")]
    [TestCase(165, "24 · 165° = 3960°", "that is 11 times around", "also 11-mal herum")]
    public void TurnsAndRounds(int degrees, string turns, string english, string german)
    {
        Assert.That(Plain(Powers.Turns(Lang.En, degrees)), Is.EqualTo(turns));
        Assert.That(Powers.Rounds(Lang.En, degrees), Is.EqualTo(english));
        Assert.That(Powers.Rounds(Lang.De, degrees), Is.EqualTo(german));
    }

    // 0.6 + 0.8i is 3 + 4i divided by 5. In whole numbers: no power of 3 + 4i is a power of 5, because the remainder never is 0.
    [Test]
    public void ThisOneNeverComesBack()
    {
        (int real, int imaginary) = (3, 4);
        for (int step = 1; step <= 1000; step++)
        {
            Assert.That((real, imaginary), Is.EqualTo((3, 4)), $"after {step} steps, divided by 5");
            (real, imaginary) = (((3 * real - 4 * imaginary) % 5 + 5) % 5, (3 * imaginary + 4 * real) % 5);
        }
    }

    [TestCase(1, "w")]
    [TestCase(2, "w²")]
    [TestCase(7, "w⁷")]
    [TestCase(10, "w¹⁰")]
    public void NamesOfPowers(int steps, string expected) => Assert.That(Powers.Name(steps), Is.EqualTo(expected));

    [Test]
    public void ArrowsWithTheSameEndShareOneName()
    {
        var arrows = NamedArrow.Arrange(new("z", 1, Colour.Arrow1), new("w", new Complex(0, 2), Colour.Arrow2), new("z · w", new Complex(1e-17, 2), Colour.Arrow3));

        Assert.That(arrows.Select(arrow => arrow.Label), Is.EqualTo(new[] { "", "w = z · w", "z" }), "the longest first, and the name at the upper one");
        Assert.That(arrows.Any(arrow => arrow.IsBeside), Is.False);
    }

    [TestCase(2, 0, true)]
    [TestCase(2, 0.3, true)]
    [TestCase(2, 1, false)]
    [TestCase(-2, 0, false)]
    [TestCase(0.5, 0, false)]
    public void ANameDoesNotStandOnALongerArrow(double real, double imaginary, bool expected)
    {
        var arrows = NamedArrow.Arrange(new("z", 1, Colour.Arrow1), new("w", new Complex(real, imaginary), Colour.Arrow2));

        Assert.That(arrows.Single(arrow => arrow.Label == "z").IsBeside, Is.EqualTo(expected));
    }

    private static string Plain(string text) => text.Replace('\u00A0', ' ');
}

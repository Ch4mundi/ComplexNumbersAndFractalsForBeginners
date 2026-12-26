using System.Numerics;
using Fractals.Core;
using Fractals.Web.Client.Demos;
using Fractals.Web.Client.Interop;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Tests;

/// <summary>What the experiments of chapter 6 calculate and say. How they look and move is tested in the browser.</summary>
public class ChapterSixTests
{
    private static readonly IReadOnlyList<Complex> Numbers = Starts.Numbers;

    // The border of c = 0 is the unit circle. Rounding must not move a start like 0.6 + 0.8i, which lies exactly on it.
    [Test]
    public void WithoutCTheBlackStartsAreTheUnitCircleAndItsInside()
    {
        foreach (double distance in Starts.Distances)
        {
            Assert.That(Starts.Grid(distance).Where(start => Starts.Steps(start, 0) is null != IsInside(start)), Is.Empty);
        }

        Assert.That(Starts.Steps(new Complex(0.6, 0.8), 0), Is.Null);
        Assert.That(Starts.Steps(new Complex(-0.8, 0.6), 0), Is.Null);

        static bool IsInside(Complex start) => (decimal)start.Real * (decimal)start.Real + (decimal)start.Imaginary * (decimal)start.Imaginary <= 1;
    }

    // The search ends after 100 steps. It would be wrong to say "stays" of a start that only takes longer.
    [TestCaseSource(nameof(Numbers))]
    public void NoStartNeedsMorePatience(Complex c)
    {
        IEnumerable<Complex> black = Starts.Distances.SelectMany(Starts.Grid).Distinct().Where(start => c != 0 && Starts.Steps(start, c) is null);
        Assert.That(black.Where(start => Escape.Count(Family.Mandelbrot, start, c, 5_000) < 5_000), Is.Empty);
    }

    [Test]
    public void TheGridHasEveryStartThatCanBeDragged()
    {
        foreach (double distance in Starts.Distances)
        {
            Complex[] grid = Starts.Grid(distance);
            HashSet<Complex> places = [.. grid];
            Assert.That(places, Has.Count.EqualTo(grid.Length));
            Assert.That(grid.Length % Starts.RowLength(distance), Is.Zero);
            Assert.That(grid.Take(Starts.RowLength(distance)).Select(start => start.Imaginary).Distinct(), Has.Exactly(1).Items);
            IEnumerable<Complex> reachable = from i in Enumerable.Range(-21, 43)
                                             from j in Enumerable.Range(-21, 43)
                                             select new Complex(Math.Round(i * Starts.Snap, 3), Math.Round(j * Starts.Snap, 3));
            Assert.That(reachable.Where(start => !places.Contains(start)), Is.Empty);
        }
    }

    // The first question: half a turn changes nothing.
    [TestCaseSource(nameof(Numbers))]
    public void HalfATurnChangesNothing(Complex c) =>
        Assert.That(Starts.Grid(Starts.Distances[^1]).Where(start => Starts.Kind(-start, c) != Starts.Kind(start, c)), Is.Empty);

    // The third question: a path from a black start never comes to a coloured place.
    [TestCaseSource(nameof(Numbers))]
    public void BlackStaysBlack(Complex c)
    {
        foreach (Complex start in Starts.Grid(Starts.Distances[0]).Where(start => (c != 0 || start.Magnitude < 0.999) && Starts.Steps(start, c) is null))
        {
            foreach (Complex stop in Orbit.Points(Family.Mandelbrot, start, c, 20))
            {
                Assert.That(Starts.Steps(stop, c), Is.Null, $"{start} comes to {stop}");
            }
        }
    }

    [TestCase(1, 0.5, 3)]
    [TestCase(2.1, 0, 0)]
    [TestCase(2, 0, 1)]
    [TestCase(1.5, 0, 1)]
    [TestCase(1, 0, null)]
    [TestCase(0, 0, null)]
    public void StepsAreCountedUntilThePathIsFurtherAwayThanTwo(double x, double y, int? steps) =>
        Assert.That(Starts.Steps(new Complex(x, y), 0), Is.EqualTo(steps));

    [TestCase(null, "The path stays, so the start is black.", "Der Weg bleibt, also ist der Start schwarz.")]
    [TestCase(0, "This start is already further away than 2.", "Schon der Start ist weiter weg als 2.")]
    [TestCase(1, "After one step, the path is further away than 2.", "Nach einem Schritt ist der Weg weiter weg als 2.")]
    [TestCase(12, "After 12 steps, the path is further away than 2.", "Nach 12 Schritten ist der Weg weiter weg als 2.")]
    public void TheSentenceOfAStart(int? steps, string english, string german)
    {
        Assert.That(Starts.Sentence(Lang.En, steps), Is.EqualTo(english));
        Assert.That(Starts.Sentence(Lang.De, steps), Is.EqualTo(german));
    }

    // Black is only for starts that stay.
    [Test]
    public void EachNumberOfStepsHasAColourOfItsOwn()
    {
        Assert.That(Starts.Colours, Has.Length.EqualTo(Starts.Black + 1));
        Assert.That(Starts.Colours[Starts.Black], Is.EqualTo("#000000"));
        Assert.That(Starts.Colours.Take(Starts.Explained), Is.Unique);
        for (int steps = 0; steps < Starts.Black; steps++)
        {
            int[] parts = [.. Enumerable.Range(0, 3).Select(i => Convert.ToInt32(Starts.Colours[steps].Substring(1 + 2 * i, 2), 16))];
            Assert.That(parts.Max(), Is.GreaterThan(40), $"{steps} steps: {Starts.Colours[steps]}");
        }
    }

    // "At 0.26 everything is dust": nobody should take the inside of this picture for black.
    [Test]
    public void ThePictureOfTheFirstDustIsBrightInside()
    {
        foreach (Complex start in new Complex[] { 0, new(0, 0.5), new(0.2, -0.4), new(-0.3, 0.3) })
        {
            (byte red, byte green, byte blue) = Starts.Colouring.At(0, Escape.Smooth(Family.Mandelbrot, start, 0.26, 1000)!.Value);
            Assert.That(red + green + blue, Is.GreaterThan(400), $"{start}");
        }
    }

    // "2 stops", "3 stops" and "5 stops" say what the path from 0 does, and "Lightning" has no black.
    [Test]
    public void TheExamplesAreWhatTheirNamesSay()
    {
        Assert.That(JuliaDemo.Places.Select(c => Journey.Of(0, c, 1).Loop.Length), Is.EqualTo(new[] { 2, 3, 5, 2 }));
        Assert.That(JuliaDemo.Places.Select(c => JuliaSet.StepsUntilZeroFlees(Family.Mandelbrot, c)), Is.All.Null);

        Complex[] grid = Starts.Grid(0.013);
        Assert.That(JuliaDemo.Places.Select(c => grid.Count(start => Escape.Count(Family.Mandelbrot, start, c, 1000) == 1000) > 500),
            Is.EqualTo(new[] { true, true, true, false }));
        Assert.That(grid.Count(start => Escape.Count(Family.Mandelbrot, start, Complex.ImaginaryOne, 1000) == 1000), Is.LessThan(3), "only a start exactly on the line");
    }

    [TestCase(0, 0, "The path from 0 comes to rest.", "Der Weg ab der 0 kommt zur Ruhe.")]
    [TestCase(-0.5, 0.56, "The path from 0 ends in a loop of 5 stops.", "Der Weg ab der 0 endet in einer Schleife mit 5 Stopps.")]
    [TestCase(1, 0, "The path from 0 flees.", "Der Weg ab der 0 flieht.")]
    [TestCase(-1.9, 0, "The path from 0 stays.", "Der Weg ab der 0 bleibt.")]
    [TestCase(-1.36, 0.03, "The path from 0 flees.", "Der Weg ab der 0 flieht.")]
    public void TheSentenceBelowTheLargePicture(double x, double y, string english, string german)
    {
        Assert.That(JuliaDemo.Sentence(Lang.En, new Complex(x, y)), Is.EqualTo(english));
        Assert.That(JuliaDemo.Sentence(Lang.De, new Complex(x, y)), Is.EqualTo(german));
    }

    [TestCase(0.25, 0, "The path from 0 stays, and the Julia set is in one piece.", "Der Weg ab der 0 bleibt, und die Julia-Menge ist ein Stück.")]
    [TestCase(0, 1, "The path from 0 stays, and the Julia set is in one piece.", "Der Weg ab der 0 bleibt, und die Julia-Menge ist ein Stück.")]
    [TestCase(0.26, 0, "The path from 0 flees after 30 steps, and the Julia set is dust.", "Der Weg ab der 0 flieht nach 30 Schritten, und die Julia-Menge ist Staub.")]
    [TestCase(1, 0, "The path from 0 flees after 3 steps, and the Julia set is dust.", "Der Weg ab der 0 flieht nach 3 Schritten, und die Julia-Menge ist Staub.")]
    [TestCase(-1.36, 0.03, "The path from 0 flees after more than 200 steps, and the Julia set is dust.",
        "Der Weg ab der 0 flieht nach mehr als 200 Schritten, und die Julia-Menge ist Staub.")]
    public void OnePieceOrDust(double x, double y, string english, string german)
    {
        var pieces = new Pieces();
        pieces.Try(new Complex(x, y));
        Assert.That(pieces.Sentence(Lang.En), Is.EqualTo(english));
        Assert.That(pieces.Sentence(Lang.De), Is.EqualTo(german));
    }

    // The ring reaches as far as a distance of 2. No path from 0 is further away than that after a single step, so "after 1 steps" never appears.
    [Test]
    public void NoReachableCFleesAfterOneStep()
    {
        for (int i = -200; i <= 200; i++)
        {
            double y = Math.Floor(100 * Math.Sqrt(4 - i * i / 10_000.0)) / 100;
            Assert.That(JuliaSet.StepsUntilZeroFlees(Family.Mandelbrot, new Complex(i / 100.0, y)), Is.Null.Or.GreaterThan(1));
        }
    }

    [Test]
    public void EveryTriedCLeavesOneDot()
    {
        var pieces = new Pieces();
        foreach (Complex c in new Complex[] { 0, 1, 0, -1, 1, Complex.ImaginaryOne })
        {
            pieces.Try(c);
        }

        Assert.That(pieces.Places, Is.EqualTo(new Complex[] { 0, 1, -1, Complex.ImaginaryOne }));
        Assert.That(pieces.Kinds, Is.EqualTo(new byte[] { 0, 1, 0, 0 }));
        Assert.That(pieces.Steps, Is.Null);
        Assert.That(Pieces.Colours, Is.EqualTo(new[] { Colour.Arrow1, Colour.Arrow2 }), "yellow and blue, as the text says");
    }

    // The second question.
    [Test]
    public void ThePathForTheSecondQuestion() =>
        Assert.That(Orbit.Points(Family.Mandelbrot, 0, 1, 4), Is.EqualTo(new Complex[] { 0, 1, 2, 5 }));

    // "In the large pictures, it gives up after 1,000. The deeper you zoom, the more steps it takes."
    [Test]
    public void TheNumberOfTheFormula()
    {
        FractalRule rule = new(Family.Mandelbrot, -1);
        View home = new(0, 0, 4);
        Assert.That(rule.StepLimit(home with { Width = 4 }), Is.GreaterThanOrEqualTo(1000));
        Assert.That(rule.StepLimit(new View(0, 0, 0.04)), Is.GreaterThan(rule.StepLimit(home)));
        Assert.That(new FractalRule(Family.Mandelbrot).StepLimit(home), Is.EqualTo(home.StepLimit), "only Julia pictures need more");
    }
}

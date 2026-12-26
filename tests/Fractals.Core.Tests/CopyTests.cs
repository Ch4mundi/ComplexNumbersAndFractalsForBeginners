using System.Numerics;

namespace Fractals.Core.Tests;

/// <summary>Copies, lines made of copies, and a point that jumps between them.</summary>
public class CopyTests
{
    private static readonly Copy[] Halves = [new(0.5, 0), new(0.5, 0.5), new(0.5, new Complex(0.25, 0.5))];

    [Test]
    public void ACopyTurnsShrinksAndMoves()
    {
        Copy copy = Copy.OfLine(new Complex(1, 1), new Complex(1, 3));

        Assert.That(copy.Of(0), Is.EqualTo(new Complex(1, 1)));
        Assert.That(copy.Of(1), Is.EqualTo(new Complex(1, 3)));
        Assert.That(copy.Of(Complex.ImaginaryOne), Is.EqualTo(new Complex(-1, 1)), "a turn to the left stays one");
    }

    [Test]
    public void TheUsualWayOfWritingGivesTheSameCopy()
    {
        Copy copy = Copy.FromParts(-0.15, 0.28, 0.26, 0.24, 0.1, 0.44);
        foreach (Complex z in new Complex[] { 0, 1, Complex.ImaginaryOne, new(-2.5, 7) })
        {
            Complex expected = new(-0.15 * z.Real + 0.28 * z.Imaginary + 0.1, 0.26 * z.Real + 0.24 * z.Imaginary + 0.44);
            Assert.That((copy.Of(z) - expected).Magnitude, Is.LessThan(1e-15), $"{z}");
        }
    }

    [Test]
    public void TheSnowflakeHasFourTimesAsManyLinesAndEachIsAThirdAsLong([Range(0, 6)] int steps)
    {
        Complex[] places = LineRule.Snowflake(LineRule.SnowflakeTip).Draw(steps);

        Assert.That(places, Has.Length.EqualTo(Math.Pow(4, steps) + 1));
        Assert.That((places[0], places[^1]), Is.EqualTo((Complex.Zero, Complex.One)));
        Assert.That(places.Zip(places.Skip(1), (a, b) => (b - a).Magnitude), Has.All.EqualTo(Math.Pow(1.0 / 3, steps)).Within(1e-12));
        Assert.That(places.Select(place => place.Imaginary), Has.All.InRange(-1e-12, Math.Sqrt(3) / 6 + 1e-12), "all teeth point outwards");
    }

    // The corners of a dragon lie on a grid. In whole numbers, turned back and enlarged, nothing can hide in rounding.
    [Test]
    public void TheDragonTurnsByAQuarterEverywhereAndUsesNoLineTwice()
    {
        const int Steps = 12;
        LineRule dragon = LineRule.Dragon(LineRule.DragonTip);
        Complex enlarge = Complex.Pow(new Complex(1, 1), Steps);
        (int X, int Y)[] grid = [.. dragon.Draw(Steps).Select(place => place * enlarge).Select(place => ((int)Math.Round(place.Real), (int)Math.Round(place.Imaginary)))];

        var used = new HashSet<(int, int, int, int)>();
        for (int i = 1; i < grid.Length; i++)
        {
            ((int x0, int y0), (int x1, int y1)) = (grid[i - 1], grid[i]);
            Assert.That(Math.Abs(x1 - x0) + Math.Abs(y1 - y0), Is.EqualTo(1), $"line {i} leads to a neighbour");
            Assert.That(used.Add((Math.Min(x0, x1), Math.Min(y0, y1), Math.Max(x0, x1), Math.Max(y0, y1))), $"line {i} is new");
            if (i > 1)
            {
                (int x, int y) = grid[i - 2];
                Assert.That((x1 - x0) * (x0 - x) + (y1 - y0) * (y0 - y), Is.Zero, $"a quarter turn before line {i}");
            }
        }

        Assert.That(dragon.Count(Steps), Is.EqualTo(4096));
    }

    // "Each colour is a smaller copy of the whole picture."
    [Test]
    public void EveryPartIsACopyOfTheWholeThatWasOnlyTurnedShrunkAndMoved()
    {
        foreach (LineRule rule in new[] { LineRule.Snowflake(new Complex(0.4, 0.35)), LineRule.Dragon(new Complex(0.45, 0.4)) })
        {
            Complex[] before = rule.Draw(4);
            Complex[] after = rule.Draw(5);
            for (int piece = 0; piece < rule.Pieces; piece++)
            {
                Assert.That(rule.Copies[piece].Mirrored, Is.EqualTo(Complex.Zero));
                Complex[] part = after[(piece * (before.Length - 1))..((piece + 1) * (before.Length - 1) + 1)];
                Complex[] copy = [.. before.Select(rule.Copies[piece].Of)];
                double forwards = part.Zip(copy, (a, b) => (a - b).Magnitude).Max();
                double backwards = part.Reverse().Zip(copy, (a, b) => (a - b).Magnitude).Max();
                Assert.That(Math.Min(forwards, backwards), Is.LessThan(1e-12), $"piece {piece}");
            }
        }
    }

    [Test]
    public void ANewStepGrowsOutOfTheLines()
    {
        LineRule rule = LineRule.Dragon(LineRule.DragonTip);
        Complex[] before = rule.Draw(3);

        Complex[] almostNothing = rule.Draw(3, 1e-9);
        for (int i = 0; i < before.Length; i++)
        {
            Assert.That((almostNothing[2 * i] - before[i]).Magnitude, Is.LessThan(1e-8));
        }

        Assert.That(rule.Draw(3, 1).Zip(rule.Draw(4), (a, b) => (a - b).Magnitude).Max(), Is.LessThan(1e-12));
        Assert.That(rule.Draw(3, 0), Is.EqualTo(before));
    }

    // Only the tooth grows. The two outer lines are at their place from the beginning.
    [Test]
    public void WhatLiesOnTheLineDoesNotSlide()
    {
        Complex[] places = LineRule.Snowflake(LineRule.SnowflakeTip).Draw(0, 0.5);

        Assert.That(places, Is.EqualTo(new Complex[] { 0, 1.0 / 3, new(0.5, LineRule.SnowflakeTip.Imaginary / 2), 2.0 / 3, 1 }).Using<Complex>((a, b) => (a - b).Magnitude < 1e-15));
    }

    [Test]
    public void WrongRulesAreRefused()
    {
        Assert.That(() => new LineRule([0, 1]), Throws.InstanceOf<ArgumentException>());
        Assert.That(() => new LineRule([0, 0.5, 2]), Throws.InstanceOf<ArgumentException>());
        Assert.That(() => new LineRule([0, 0.5, 1], [true]), Throws.InstanceOf<ArgumentException>());
    }

    [Test]
    public void TheLotsHaveTheirWeights()
    {
        var jumps = new Jumps(100_000, [1, 85, 7, 7], new Random(4));

        double[] shares = [.. Enumerable.Range(0, 4).Select(copy => jumps.Lots.Count(lot => lot == copy) / 100_000.0)];
        Assert.That(shares[0], Is.EqualTo(0.01).Within(0.002));
        Assert.That(shares[1], Is.EqualTo(0.85).Within(0.005));
        Assert.That(shares[2], Is.EqualTo(0.07).Within(0.004));
        Assert.That(shares[3], Is.EqualTo(0.07).Within(0.004));
    }

    // "The start is soon forgotten": after ten jumps, less than a thousandth is left of the distance.
    [Test]
    public void AnotherStartEndsAtTheSamePlaces()
    {
        var jumps = new Jumps(60, [1, 1, 1], new Random(1));
        var (first, second) = (new Complex[60], new Complex[60]);
        jumps.Follow(Halves, 0, first);
        jumps.Follow(Halves, new Complex(3, -4), second);

        for (int i = 0; i < 50; i++)
        {
            Assert.That((first[i] - second[i]).Magnitude, Is.EqualTo(5 * Math.Pow(0.5, i + 1)).Within(1e-12));
        }

        Assert.That(Math.Pow(0.5, 10), Is.LessThan(0.001));
    }

    // With the corners 0, 1 and i in whole numbers of 1/1024: a place of the triangle never has a 1 in both numbers at the same digit.
    [Test]
    public void TheJumpingPointDrawsTheTriangle()
    {
        Copy[] copies = [new(0.5, 0), new(0.5, 0.5), new(0.5, new Complex(0, 0.5))];
        var jumps = new Jumps(10_000, [1, 1, 1], new Random(2));
        var places = new Complex[10_000];
        jumps.Follow(copies, 0, places);

        var fields = new HashSet<(int, int)>();
        foreach (Complex place in places)
        {
            (int x, int y) = ((int)(place.Real * 64), (int)(place.Imaginary * 64));
            Assert.That(x & y, Is.Zero, $"{place} lies in a hole");
            fields.Add((x, y));
        }

        Assert.That(fields, Has.Count.EqualTo(729), "3 to the power of 6: every small triangle has been hit");
    }
}

using System.Numerics;
using Fractals.Core;
using Fractals.Web.Client.Demos;
using Fractals.Web.Client.Interop;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Tests;

/// <summary>What the experiments of chapter 8 calculate and say. How they look and move is tested in the browser.</summary>
public class ChapterEightTests
{
    // The middles of the bulbs of the small Mandelbrot set, calculated in another language: a loop of so many stops that begins in the middle.
    private static readonly (int Stops, Complex Pink)[] BulbsOfTheSpot =
    [
        (3, new(0, 2.9380691373730667)),
        (6, new(0, 2.964166903913053)),
        (9, new(0.020366527241845973, 2.943656525060095)),
        (9, new(-0.020366527241845973, 2.943656525060095)),
        (15, new(0.014306832482619321, 2.9527161526905505)),
    ];

    // ---------------------------------------------------------------- the rectangle

    // "4, then 7, then 13, and then all 24." From the worst guess, 4, it takes one step more.
    [TestCase(3, new[] { 0, 1, 2, 4, 7, 13, 24 })]
    [TestCase(4, new[] { 0, 0, 1, 2, 5, 10, 21, 24 })]
    [TestCase(1, new[] { 1, 1, 3, 6, 12, 24 })]
    [TestCase(1.4, new[] { 2, 5, 9, 18, 24 })]
    public void TheNumberOfRightDigitsAboutDoubles(decimal guess, int[] digits)
    {
        Rectangle rectangle = Improved(guess);
        Assert.That(rectangle.Widths.Select(Rectangle.RightDigits), Is.EqualTo(digits));
    }

    [Test]
    public void EveryGuessArrivesAndNoneNeedsMoreStepsThanTheWorst()
    {
        int[] steps = [.. Rectangle.Guesses.Select(guess => Improved(guess).Steps)];
        Assert.That(steps.Max(), Is.EqualTo(7));
        Assert.That(steps[^1], Is.EqualTo(7));
        Assert.That(steps[Rectangle.Guesses.ToList().IndexOf(3)], Is.EqualTo(6), "one step fewer for the guess in the text");
        Assert.That((Rectangle.Guesses[0], Rectangle.Guesses[^1], Rectangle.Guesses.Count), Is.EqualTo((1m, 4m, 31)));
    }

    // The digits themselves, from a table of the square root of 2: 1.41421 35623 73095 04880 16887 24209 69807 ...
    [Test]
    public void TheDigitsAreRight()
    {
        Assert.That(Rectangle.Split(Lang.En, Improved(3).Width), Is.EqualTo(("1.41421356237309504880168", "")));
        Assert.That(Rectangle.Split(Lang.De, Improved(3).Widths[2]), Is.EqualTo(("1,4", "6212121212121212121212")));
        Assert.That(Rectangle.Split(Lang.En, 1.8333333333333333333333333333m), Is.EqualTo(("1", ".83333333333333333333333")));
        Assert.That(Rectangle.Split(Lang.En, 3), Is.EqualTo(("", "3.00000000000000000000000")));
        Assert.That("1.41421356237309504880168".Count(char.IsDigit), Is.EqualTo(Rectangle.Digits));
    }

    // The fold: the error of the next guess is e² / (2x).
    [Test]
    public void TheErrorIsSquared()
    {
        const decimal Root = 1.4142135623730950488016887242m;
        Rectangle rectangle = Improved(3);
        for (int i = 0; i < 4; i++)
        {
            decimal error = rectangle.Widths[i] - Root;
            Assert.That((double)(rectangle.Widths[i + 1] - Root), Is.EqualTo((double)(error * error / (2 * rectangle.Widths[i]))).Within(1e-24));
        }
    }

    [Test]
    public void TheRectangleAlwaysHasTheArea2()
    {
        Assert.That(Rectangle.Guesses.Select(guess => (double)(guess * Rectangle.Height(guess))), Has.All.EqualTo(2).Within(1e-12));
        Assert.That(Rectangle.Corner(2.5), Is.EqualTo(new Complex(2.5, 0.8)));
        Assert.That(Lang.De.Format((double)Rectangle.Height(3), "0.##"), Is.EqualTo("0,67"), "as in the text");
    }

    [Test]
    public void WhatTheRectangleSays()
    {
        Rectangle rectangle = new(4);
        Assert.That(rectangle.Sentence(Lang.En), Is.EqualTo("One side is too long, the other one too short. The average of both is the next guess."));
        rectangle.Improve();
        Assert.That(rectangle.Sentence(Lang.En), Is.EqualTo("After one step, no digit is right yet."));
        Assert.That(rectangle.Sentence(Lang.De), Is.EqualTo("Nach einem Schritt stimmt noch keine Ziffer."));
        rectangle.Improve();
        Assert.That(rectangle.Sentence(Lang.De), Is.EqualTo("Nach 2 Schritten stimmt eine Ziffer."));
        rectangle.Improve();
        Assert.That(rectangle.Sentence(Lang.En), Is.EqualTo("After 3 steps, 2 digits are right."));
        Assert.That(Improved(3).Sentence(Lang.De), Is.EqualTo("Nach 6 Schritten stimmen alle 24 Ziffern."));
    }

    // ---------------------------------------------------------------- which solution wins

    // "With two solutions, every start finds the one that is closer." And on the line between them, nothing is ever found.
    [Test]
    public void TwoSolutionsShareThePlaneAlongALine()
    {
        Complex[] starts = Starts.Grid(0.1);
        Assert.That(starts.Where(start => Search.Kind(start, Search.OfSquare) != (start.Real > 0 ? 0 : start.Real < 0 ? 1 : Search.Black)), Is.Empty);

        foreach (Complex start in starts.Where(start => start.Real == 0))
        {
            Search search = Search.From(start, Search.OfSquare);
            Assert.That(search.Path.Select(stop => stop.Real), Has.All.Zero, "the path stays on the border");
            Assert.That(search.Stops, Is.Null, $"no loop from {start}");
            Assert.That(search.IsStuck, Is.EqualTo(start.Imaginary is 0 or 1 or -1));
        }
    }

    // "Wherever two colours are about to touch, the third one pushes in between." Around every point of the border, there are all three.
    [Test]
    public void ThreeSolutionsMeetAtEveryPointOfTheBorder()
    {
        int borders = 0;
        for (double y = -1.95; y < 2; y += 0.1)
        {
            for (double x = -2; x < 2; x += 0.1)
            {
                (Complex left, Complex right) = (new(x, y), new(x + 0.1, y));
                (byte colour, byte other) = (Search.Kind(left, Search.OfCube), Search.Kind(right, Search.OfCube));
                if (colour == other)
                {
                    continue;
                }

                while ((right - left).Magnitude > 1e-9)
                {
                    Complex middle = (left + right) / 2;
                    (left, right) = Search.Kind(middle, Search.OfCube) == colour ? (middle, right) : (left, middle);
                }

                HashSet<byte> found = [];
                for (int i = 0; i < 20_000 && found.Count < 3; i++)
                {
                    found.Add(Search.Kind(left + Polar.At(137.5 * i, 1e-6 * Math.Sqrt(i / 20_000.0)), Search.OfCube));
                }

                Assert.That(found, Is.SupersetOf(new byte[] { 0, 1, 2 }), $"near {left}");
                borders++;
            }
        }

        Assert.That(borders, Is.GreaterThan(80));
    }

    [Test]
    public void TheThreeSolutionsAreThoseFromChapter3()
    {
        Assert.That(Search.OfCube.Select(solution => (solution * solution * solution - 1).Magnitude), Has.All.LessThan(1e-12));
        Assert.That(Search.OfSquare.Select(solution => solution * solution), Has.All.EqualTo(Complex.One));
        Assert.That(Starts.Grid(0.025).Where(start => Search.Kind(start, Search.OfCube) == Search.Black), Is.EqualTo(new[] { Complex.Zero }), "only 0 finds nothing");
    }

    // The first question.
    [Test]
    public void AStartALittleOnTheLeftFindsTheLeftSolution()
    {
        Search search = Search.From(new Complex(-0.1, 2), Search.OfSquare);
        Assert.That(search.Found?.Solution, Is.EqualTo(1));
        Assert.That(Search.OfSquare[1], Is.EqualTo(new Complex(-1, 0)));
    }

    [Test]
    public void AFoundPathEndsAtItsSolution()
    {
        foreach (Complex start in Starts.Grid(0.1).Where(start => start != 0))
        {
            Search search = Search.From(start, Search.OfCube);
            Assert.That(search.Path, Has.Length.EqualTo(search.Found!.Value.Steps + 1));
            Assert.That(search.Path[0], Is.EqualTo(start));
            Assert.That((search.Path[^1] - Search.OfCube[search.Found.Value.Solution]).Magnitude, Is.LessThan(0.001));
        }
    }

    [Test]
    public void WhatTheSearchSays()
    {
        Assert.That(Say(1, Search.OfCube), Is.EqualTo(("The start already lies on the yellow solution.", "Der Start liegt schon auf der gelben Lösung.")));
        Assert.That(Say(Search.OfCube[2], Search.OfCube), Is.EqualTo(("The start already lies on the pink solution.", "Der Start liegt schon auf der rosa Lösung.")));
        Assert.That(Say(1.01, Search.OfCube), Is.EqualTo(("After one step, the path has found the yellow solution.", "Nach einem Schritt hat der Weg die gelbe Lösung gefunden.")));
        Assert.That(Say(new Complex(0.4, -1.5), Search.OfCube), Is.EqualTo(("After 6 steps, the path has found the pink solution.", "Nach 6 Schritten hat der Weg die rosa Lösung gefunden.")));
        Assert.That(Say(0, Search.OfCube), Is.EqualTo(("At one place, the path cannot go on. There is no next step.", "An einer Stelle kommt der Weg nicht weiter. Es gibt keinen nächsten Schritt.")));
        Assert.That(Say(new Complex(0, 0.5), Search.OfSquare), Is.EqualTo(("Even after 1000 steps, the path has found nothing.", "Auch nach 1000 Schritten hat der Weg nichts gefunden.")));

        Search middle = Solutions.Spot.PathFor(Solutions.Spot.Heart);
        Assert.That(middle.Sentence(Lang.En, isFromTheMiddle: true), Is.EqualTo("In the end, the path from the middle runs in a loop of 3 stops."));
        Assert.That(middle.Sentence(Lang.De, isFromTheMiddle: true), Is.EqualTo("Am Ende läuft der Weg ab der Mitte in einer Schleife mit 3 Stopps."));

        static (string, string) Say(Complex start, IReadOnlyList<Complex> solutions) =>
            (Search.From(start, solutions).Sentence(Lang.En), Search.From(start, solutions).Sentence(Lang.De));
    }

    // The rings, the dots and the picture from the graphics card have to agree.
    [Test]
    public void EverySolutionHasTheSameColourEverywhere() =>
        Assert.That(Palette.ForSolutions.Select(palette => palette.At(0.18)).Select(c => $"#{c.Red:x2}{c.Green:x2}{c.Blue:x2}"), Is.EqualTo(Search.Colours.Take(3)));

    // ---------------------------------------------------------------- your own solutions

    [Test]
    public void OnlyTheThirdExampleHasBlackSpots()
    {
        int[] black = [.. Solutions.Examples.Select(example => Starts.Grid(0.025).Count(start => start != 0 && Search.Kind(start, example.Places) == Search.Black))];
        Assert.That(black[0], Is.Zero);
        Assert.That(black[1], Is.Zero);
        Assert.That(black[2], Is.GreaterThan(20));

        Area frame = Solutions.Frame;
        Assert.That(Solutions.Examples.SelectMany(example => example.Places.Append(example.Start)).Where(place =>
            place.Real < frame.XMin || place.Real > frame.XMax || place.Imaginary < frame.YMin || place.Imaginary > frame.YMax), Is.Empty);
        Assert.That(Solutions.Examples.Select(example => example.NameDe), Is.Unique);
    }

    // "Yellow and pink still meet", although blue lies between them.
    [Test]
    public void InTheRowAllThreeColoursStillMeet()
    {
        IReadOnlyList<Complex> row = Solutions.Examples[1].Places;
        double border = Enumerable.Range(0, 1200).Select(i => -1.2 + i / 1000.0).First(x => Search.Kind(new Complex(x, 0.2), row) != 0);
        HashSet<byte> found = [.. from i in Enumerable.Range(-50, 101) from j in Enumerable.Range(-50, 101) select Search.Kind(new Complex(border + i / 1000.0, 0.2 + j / 1000.0), row)];
        Assert.That(found, Is.EquivalentTo(new byte[] { 0, 1, 2 }));
    }

    // The black spot in the middle is the Julia set "3 stops" from chapter 6. Three steps are nearly one step of z² + c, seen in another size
    // and direction. Newton's method and the old rule have to agree about which starts stay.
    [Test]
    public void TheBlackSpotIsAJuliaSet()
    {
        Solutions.Example example = Solutions.Examples[2];
        Complex[] solutions = [.. example.Places];
        Complex middle = Newton.Middle(solutions);
        Assert.That((middle - example.Start).Magnitude, Is.LessThan(1e-7));
        Assert.That(Search.From(example.Start, solutions).Stops, Is.EqualTo(9));

        // Close to the middle, three steps lead to m + d + k (z - m)². With the scale k, this becomes w² + c.
        Complex Three(Complex z) => Enumerable.Range(0, 3).Aggregate(z, (place, _) => Newton.Next(place, solutions)!.Value);
        const double Small = 1e-3;
        Complex k = (Three(middle + Small) + Three(middle - Small) - 2 * Three(middle)) / (2 * Small * Small);
        Complex c = k * (Three(middle) - middle);
        Complex julia = JuliaDemo.Places[1];
        Assert.That((c - julia).Magnitude, Is.LessThan(0.12), $"{c} is near the c of chapter 6, {julia}");

        (int same, int all) = (0, 0);
        for (double x = -1.3; x <= 1.3; x += 0.05)
        {
            for (double y = -1.3; y <= 1.3; y += 0.05)
            {
                Complex w = new(x, y);
                bool staysThere = Escape.Smooth(Family.Mandelbrot, w, new Complex(-0.1225611668766536, 0.7448617666197442), 500) is null;
                bool staysHere = Newton.Find(middle + w / k, 1000, solutions) is null;
                same += staysThere == staysHere ? 1 : 0;
                all++;
            }
        }

        Assert.That(same / (double)all, Is.GreaterThan(0.93), "almost exactly the same shape");
    }

    // ---------------------------------------------------------------- the map

    // "If it finds a solution, the whole picture has no black spot. Only if it finds none can there be any."
    [Test]
    public void TheMiddleDecides()
    {
        var random = new Random(8);
        for (int i = 0; i < 60; i++)
        {
            Complex pink = i < BulbsOfTheSpot.Length ? BulbsOfTheSpot[i].Pink : new Complex(4 * random.NextDouble() - 2, 3.4 * random.NextDouble());
            Complex[] solutions = [-1, 1, pink];
            int black = Starts.Grid(0.1).Count(start => Newton.Find(start, 1000, solutions) is null && Newton.LoopLength(start, 5000, solutions) is not null);
            Assert.That(black > 0, Is.EqualTo(Solutions.Spot.PathFor(pink).Found is null), $"pink at {pink}: {black} black starts");
        }
    }

    // "Here there are 3, 6 and 9, always three times as many", and 15 in the third question.
    [Test]
    public void InTheSmallSetTheLoopsHaveThreeTimesAsManyStops()
    {
        Area whole = Solutions.Spot.Whole;
        foreach ((int stops, Complex pink) in BulbsOfTheSpot)
        {
            Assert.That(Solutions.Spot.PathFor(pink).Stops, Is.EqualTo(stops), $"{pink}");
            Assert.That(pink.Real > whole.XMin && pink.Real < whole.XMax && pink.Imaginary > whole.YMin && pink.Imaginary < whole.YMax);

            // The visitor drags the ring in steps of a ten-thousandth there. Nobody has to hit the middle.
            Complex near = new(Math.Round(pink.Real, 4), Math.Round(pink.Imaginary, 4));
            Assert.That(Solutions.Spot.PathFor(near).Stops, Is.EqualTo(stops), $"{near}");
        }

        Assert.That(Solutions.Spot.PathFor(Solutions.Spot.Heart).Stops, Is.EqualTo(3));
        Assert.That(Track.StepIn(whole.XMax - whole.XMin), Is.EqualTo(0.0001).Within(1e-12));
    }

    // It stands upright: c = 0 of the old set lies at the heart, and c = -1, the circle, above it.
    [Test]
    public void TheSpotIsTheWholeMandelbrotSet()
    {
        (Complex heart, Complex circle) = (BulbsOfTheSpot[0].Pink, BulbsOfTheSpot[1].Pink);
        (int same, int all) = (0, 0);
        for (double x = -1.9; x <= 0.5; x += 0.05)
        {
            for (double y = -1.15; y <= 1.15; y += 0.05)
            {
                bool isInTheOldSet = Escape.Smooth(Family.Mandelbrot, 0, new Complex(x, y), 500) is null;
                bool isBlack = Solutions.Spot.PathFor(heart - new Complex(x, y) * (circle - heart)).Found is null;
                same += isInTheOldSet == isBlack ? 1 : 0;
                all++;
            }
        }

        Assert.That(same / (double)all, Is.GreaterThan(0.93));
        Assert.That(circle.Imaginary, Is.GreaterThan(heart.Imaginary));
    }

    [Test]
    public void TheMapShowsTheOthersAndTheSpot()
    {
        Area map = Solutions.Spot.Map;
        Assert.That(Solutions.Spot.Others, Is.EqualTo(new Complex[] { -1, 1 }));
        Assert.That(Solutions.Spot.Rule.IsMap, Is.True);
        Assert.That(Solutions.Spot.Rule.Solutions, Has.Count.EqualTo(3));
        Assert.That(new[] { -1, 1, Solutions.Spot.Heart }.Where(place => place.Real < map.XMin || place.Real > map.XMax || place.Imaginary < map.YMin || place.Imaginary > map.YMax), Is.Empty);
    }

    [Test]
    public void AFlightLeadsThereAndBack()
    {
        PictureSize size = new(1000, 600);
        View home = Around(Solutions.Spot.Map), spot = Around(Solutions.Spot.Whole);
        Assert.That(Flight.IsInSight(home, spot), Is.True);
        Assert.That(Flight.IsInSight(new View(-1, 0, 0.1), spot), Is.False);

        foreach (Flight flight in new Flight[] { new(home, spot), new(spot, home) })
        {
            Assert.That(flight.On(1), Is.EqualTo(flight.End));
            Assert.That(new[] { flight.On(0).X.High, flight.On(0).Y.High, flight.On(0).Width }, Is.EqualTo(new[] { flight.Start.X.High, flight.Start.Y.High, flight.Start.Width }).Within(1e-12));
            Assert.That(flight.Seconds, Is.InRange(2, 4));
            for (double share = 0; share < 1; share += 0.01)
            {
                View view = flight.On(share);
                Assert.That(view.Width, Is.InRange(spot.Width, home.Width));
                Assert.That(Flight.IsInSight(view, spot), Is.True, "the spot never leaves the picture");
            }
        }

        View Around(Area area) => View.Around(area.XMin, area.YMin, area.XMax, area.YMax, size);
    }

    private static Rectangle Improved(decimal guess)
    {
        Rectangle rectangle = new(guess);
        while (!rectangle.IsDone)
        {
            rectangle.Improve();
        }

        return rectangle;
    }
}

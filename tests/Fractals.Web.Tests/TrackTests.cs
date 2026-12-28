using System.Numerics;
using Fractals.Core;
using Fractals.Web.Client.Interop;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Tests;

/// <summary>Where a handle goes when the visitor drags it or presses a key. The rest of the plane is tested in the browser.</summary>
public class TrackTests
{
    private static readonly Area Visible = new(-4.25, -3, 4.25, 3);

    [Test]
    public void AFreeHandleFollowsThePointerAndStopsAtTheEdge()
    {
        Track track = Track.Free();

        Assert.That(track.Nearest(new Complex(1.2345, -2.5), Visible), Is.EqualTo(new Complex(1.2345, -2.5)));
        Assert.That(track.Nearest(new Complex(9, -9), Visible), Is.EqualTo(new Complex(4.25, -3)));
    }

    [TestCase(1.4, 2.6, 1, 3)]
    [TestCase(-0.4, -1.6, 0, -2)]
    [TestCase(9, 9, 4, 3, TestName = "The last whole number that can be seen, not 4.25")]
    [TestCase(-4.25, 0, -4, 0, TestName = "The same on the left")]
    public void WithSnapThereAreOnlyWholeNumbers(double x, double y, double expectedX, double expectedY) =>
        Assert.That(Track.Free(snap: 1).Nearest(new Complex(x, y), Visible), Is.EqualTo(new Complex(expectedX, expectedY)));

    [Test]
    public void HundredthsAreExact()
    {
        Complex place = Track.Free(snap: 0.01).Nearest(new Complex(0.2949, 1.1051), Visible);

        // The same doubles that a person would type, not 0.28999999999999998.
        Assert.That(place, Is.EqualTo(new Complex(0.29, 1.11)));
    }

    [TestCase(1, 0, 2.1, 1.04)]
    [TestCase(-1, 0, 1.9, 1.04)]
    [TestCase(0, 1, 2.04, 1.1)]
    [TestCase(0, -10, 2.04, 0)]
    [TestCase(10, 0, 3, 1.04)]
    public void AKeyLeadsToTheNextTenthAndLeavesTheOtherPartAlone(int right, int up, double expectedX, double expectedY)
    {
        Complex place = Track.Free().Step(new Complex(2.04, 1.04), right, up, Visible);

        Assert.That((place - new Complex(expectedX, expectedY)).Magnitude, Is.LessThan(1e-12));
    }

    // In a picture that can be enlarged, a step is always about a pixel, and the number has as many decimals as it needs.
    [TestCase(4, 0.01, 2)]
    [TestCase(40, 0.01, 2)]
    [TestCase(1.7, 0.001, 3)]
    [TestCase(0.12, 0.0001, 4)]
    [TestCase(0.0005, 0.000001, 6)]
    public void TheStepsBecomeSmallerWithTheZoom(double width, double step, int decimals)
    {
        Assert.That(Track.StepIn(width), Is.EqualTo(step).Within(1e-15));
        Assert.That(Track.DecimalsIn(width), Is.EqualTo(decimals));

        Track track = Track.InPicture(() => width);
        Area all = new(-1, -1, 1, 1);
        Complex place = track.Nearest(new Complex(0.1234567891, -0.1), all);
        Assert.That(place, Is.EqualTo(new Complex(Math.Round(0.1234567891, decimals), -0.1)));
        Assert.That((track.Step(place, 1, -2, all) - place - step * new Complex(5, -10)).Magnitude, Is.LessThan(1e-12));
        Assert.That(track.Nearest(new Complex(3, -3), all), Is.EqualTo(new Complex(1, -1)), "a ring never leaves the picture");
        Assert.That(track.Describe(Lang.De, place), Is.EqualTo($"{Lang.De.Format(place.Real, "0.######")}\u00A0−\u00A00,1i"));
    }

    [Test]
    public void AmongPlacesTheHandleTakesTheNearestAndAKeyTheNext()
    {
        Complex[] places = [new(-1, 0), new(0, 1), new(2, 0)];
        Track track = Track.Among(places);

        Assert.That(track.IsFlat, Is.False);
        Assert.That(track.Nearest(new Complex(-0.6, 0.3), Visible), Is.EqualTo(places[0]));
        Assert.That(track.Nearest(new Complex(0.4, 0.6), Visible), Is.EqualTo(places[1]));
        Assert.That(track.Step(places[0], 1, 0, Visible), Is.EqualTo(places[1]));
        Assert.That(track.Step(places[1], 0, 1, Visible), Is.EqualTo(places[2]));
        Assert.That(track.Step(places[1], -1, 0, Visible), Is.EqualTo(places[0]));
        Assert.That(track.Step(places[2], 10, 0, Visible), Is.EqualTo(places[2]), "there is nothing behind the last one");
        Assert.That(track.Step(places[0], 0, -1, Visible), Is.EqualTo(places[0]));
    }

    [Test]
    public void AKeyNeverMovesBackwards()
    {
        // The edge is at 4.25, and the last tenth before it at 4.2.
        Assert.That(Track.Free().Step(new Complex(4.23, 0), 1, 0, Visible).Real, Is.EqualTo(4.23));
        Assert.That(Track.Free().Step(new Complex(4.23, 0), -1, 0, Visible).Real, Is.EqualTo(4.1));
    }

    [Test]
    public void KeysReachEveryWholeNumber() =>
        Assert.That(Track.Free(snap: 1).Step(new Complex(2, 1), 1, 0, Visible), Is.EqualTo(new Complex(3, 1)));

    [Test]
    public void OnACircleOnlyTheDirectionCounts()
    {
        var centre = new Complex(1, -0.5);
        Track track = Track.Circle(centre, 2);

        Complex place = track.Nearest(centre + new Complex(30, 30), Visible);

        Assert.That((place - centre).Magnitude, Is.EqualTo(2).Within(1e-12));
        Assert.That((place - centre).Phase, Is.EqualTo(Math.PI / 4).Within(1e-12));
        Assert.That(track.IsFlat, Is.False);
        Assert.That(track.Describe(Lang.En, place), Is.EqualTo("45°"));
    }

    [Test]
    public void QuarterTurnsAreExact()
    {
        Track track = Track.Circle(0, 1, snapInDegrees: 15);

        Assert.That(track.Nearest(new Complex(0.05, 3), Visible), Is.EqualTo(Complex.ImaginaryOne));
        Assert.That(track.Nearest(new Complex(-3, -0.05), Visible), Is.EqualTo(new Complex(-1, 0)));
    }

    // Also over the place where the direction jumps from 180 to -180 degrees.
    [TestCase(1, 0)]
    [TestCase(0, 1)]
    [TestCase(-1, 0)]
    [TestCase(0, -1)]
    public void AKeyLeadsAllTheWayAroundACircle(int right, int up)
    {
        Track track = Track.Circle(0, 1);
        Complex place = 1;
        double turned = 0;
        for (int i = 0; i < 360; i++)
        {
            Complex next = track.Step(place, right, up, Visible);
            turned += (next / place).Phase;
            place = next;
        }

        Assert.That(turned, Is.EqualTo((right + up) * 2 * Math.PI).Within(1e-9));
        Assert.That((place - 1).Magnitude, Is.LessThan(1e-9));
    }

    [Test]
    public void ALineHasTwoEnds()
    {
        Track track = Track.Line(new Complex(-3, 0), new Complex(3, 0), snap: 1);

        Assert.That(track.Nearest(new Complex(1.4, 2), Visible), Is.EqualTo(new Complex(1, 0)));
        Assert.That(track.Nearest(new Complex(9, 2), Visible), Is.EqualTo(new Complex(3, 0)));
        Assert.That(track.Nearest(new Complex(-9, 2), Visible), Is.EqualTo(new Complex(-3, 0)));
        Assert.That(track.Step(new Complex(1, 0), 0, 1, Visible), Is.EqualTo(new Complex(2, 0)));
        Assert.That(track.Step(new Complex(1, 0), -10, 0, Visible), Is.EqualTo(new Complex(-3, 0)));
    }

    [Test]
    public void ALineMayBeSlanted()
    {
        Complex place = Track.Line(0, new Complex(2, 2)).Nearest(new Complex(0, 2), Visible);

        Assert.That((place - new Complex(1, 1)).Magnitude, Is.LessThan(1e-12));
    }

    [Test]
    public void AnAreaKeepsTheHandleInside()
    {
        Track track = Track.Free(snap: 0.5, within: new Area(-2.5, -2, 2.5, 2));

        Assert.That(track.Nearest(new Complex(4, -4), Visible), Is.EqualTo(new Complex(2.5, -2)));
        Assert.That(track.Step(new Complex(2.5, 2), 1, 1, Visible), Is.EqualTo(new Complex(2.5, 2)));
        Assert.That(track.Step(new Complex(2.5, 2), -1, 0, Visible), Is.EqualTo(new Complex(2, 2)));
    }

    [Test]
    public void AnAreaThatIsLargerThanThePictureDoesNotLeadOutOfIt() =>
        Assert.That(Track.Free(snap: 0.5, within: new Area(-9, -9, 9, 9)).Nearest(new Complex(8, 8), Visible), Is.EqualTo(new Complex(4, 3)));

    [Test]
    public void ADiscIsNeverLeft()
    {
        Track track = Track.Disc(radius: 5, snap: 0.5);
        for (int degrees = 0; degrees < 360; degrees++)
        {
            foreach (double length in (double[])[0, 2.2, 4.9, 5, 5.1, 40])
            {
                Complex pointer = Complex.FromPolarCoordinates(length, double.DegreesToRadians(degrees));
                Complex place = track.Nearest(pointer, Visible);

                Assert.That(place.Magnitude, Is.LessThanOrEqualTo(5 + 1e-9), $"{length} at {degrees}°");
                Assert.That((place.Real * 2 % 1, place.Imaginary * 2 % 1), Is.EqualTo((0.0, 0.0)), $"{length} at {degrees}°");
                if (length <= 5)
                {
                    Assert.That((place - pointer).Magnitude, Is.LessThan(0.75), $"{length} at {degrees}°");
                }
            }
        }
    }

    [TestCase(4.1, 2.9, 4, 3)]
    [TestCase(8, 6, 4, 3, TestName = "Far outside, but in the direction of a place on the edge")]
    [TestCase(0.2, -0.2, 0, 0)]
    public void ADiscHasPlacesOnItsEdge(double x, double y, double expectedX, double expectedY) =>
        Assert.That(Track.Disc(radius: 5, snap: 0.5).Nearest(new Complex(x, y), Visible), Is.EqualTo(new Complex(expectedX, expectedY)));

    [Test]
    public void KeysReachEveryPlaceOfADiscAndStayInside()
    {
        Track track = Track.Disc(radius: 5, snap: 0.5);
        HashSet<Complex> seen = [Complex.Zero];
        Queue<Complex> next = new(seen);
        while (next.TryDequeue(out Complex place))
        {
            foreach ((int right, int up) in ((int, int)[])[(1, 0), (-1, 0), (0, 1), (0, -1)])
            {
                Complex reached = track.Step(place, right, up, Visible);
                Assert.That(reached.Magnitude, Is.LessThanOrEqualTo(5 + 1e-9));
                if (seen.Add(reached))
                {
                    next.Enqueue(reached);
                }
            }
        }

        int expected = Enumerable.Range(-10, 21).Sum(x => Enumerable.Range(-10, 21).Count(y => x * x + y * y <= 100));
        Assert.That(seen, Has.Count.EqualTo(expected));
    }

    [TestCase(1.9, 46, 2, 45)]
    [TestCase(9, 181, 2, 180)]
    [TestCase(0.01, 93, 0.5, 90, TestName = "Never at 0, where there is no direction")]
    [TestCase(1.2, -8, 1, 345)]
    [TestCase(1.3, 359, 1.5, 0)]
    public void ATrackWithStepsOfLengthAndDirection(double length, double degrees, double expectedLength, double expectedDegrees)
    {
        Complex place = Track.Polar(0.5, 2, snap: 0.5, snapInDegrees: 15)
            .Nearest(Complex.FromPolarCoordinates(length, double.DegreesToRadians(degrees)), Visible);

        Assert.That((place - Complex.FromPolarCoordinates(expectedLength, double.DegreesToRadians(expectedDegrees))).Magnitude, Is.LessThan(1e-12));
    }

    [Test]
    public void KeysTurnAndStretchOnSuchATrack()
    {
        Track track = Track.Polar(0.5, 2, snap: 0.5, snapInDegrees: 15);
        Complex place = Complex.One;
        for (int i = 0; i < 24; i++)
        {
            place = track.Step(place, 1, 0, Visible);
            Assert.That(place.Magnitude, Is.EqualTo(1).Within(1e-12));
        }

        Assert.That(place, Is.EqualTo(Complex.One), "once around");
        Assert.That(track.Step(place, 0, 5, Visible), Is.EqualTo(new Complex(2, 0)));
        Assert.That(track.Step(place, 0, -5, Visible), Is.EqualTo(new Complex(0.5, 0)));
        Assert.That(track.Step(place, 6, 1, Visible), Is.EqualTo(new Complex(0, 1.5)));
        Assert.That(track.Describe(Lang.De, new Complex(0, 1.5)).Replace('\u00A0', ' '), Is.EqualTo("1,5 bei 90°"));
    }

    [Test]
    public void ADiscCanLieElsewhereAndBeCutOff()
    {
        Track track = Track.Disc(radius: 0.5, snap: 0.1, centre: new Complex(1, 0), keySteps: 2, within: new Area(0, 0, 2, 1));
        Area visible = new(-5, -5, 5, 5);

        Assert.That(track.Nearest(new Complex(9, 0), visible), Is.EqualTo(new Complex(1.5, 0)));
        Assert.That(track.Nearest(new Complex(1, 9), visible), Is.EqualTo(new Complex(1, 0.5)));
        Assert.That(track.Nearest(new Complex(1, -9), visible), Is.EqualTo(new Complex(1, 0)));
        Assert.That(track.Step(new Complex(1, 0), 1, 0, visible), Is.EqualTo(new Complex(1.2, 0)));
    }

    // ---------------------------------------------------------------- a ring that may not go everywhere

    private static readonly Complex Usual = new(0.5, 0.288675);

    private static Track Held(double width) => Track.InPicture(
        () => width, place => place.Magnitude > 1 ? place / place.Magnitude : place, place => place.Magnitude <= 1 + 1e-12, () => Usual);

    [TestCase(3.0)]
    [TestCase(0.003)]
    public void ARingNeverLeavesTheAllowedPlaces(double width)
    {
        Track track = Held(width);
        for (int degrees = 0; degrees < 360; degrees += 7)
        {
            Complex place = track.Nearest(Complex.FromPolarCoordinates(3, double.DegreesToRadians(degrees)), Visible);
            Assert.That(place.Magnitude, Is.LessThanOrEqualTo(1 + 1e-12).And.GreaterThan(1 - 2 * Track.StepIn(width)), $"{degrees}°");
            Assert.That(Math.Abs(double.DegreesToRadians(degrees) - (place.Phase + Math.Tau) % Math.Tau), Is.LessThan(0.03).Or.GreaterThan(Math.Tau - 0.03));
        }
    }

    // It lies between two steps, so nobody could go back to it otherwise.
    [Test]
    public void TheUsualPlaceAttractsTheRing()
    {
        Assert.That(Held(3).Nearest(Usual + new Complex(0.015, 0.015), Visible), Is.EqualTo(Usual));
        Assert.That(Held(3).Nearest(Usual + new Complex(0.03, 0.03), Visible), Is.EqualTo(new Complex(0.53, 0.32)));
        Assert.That(Held(0.03).Nearest(Usual + new Complex(0.015, 0.015), Visible), Is.Not.EqualTo(Usual), "enlarged, it is far away");
    }

    [Test]
    public void TheKeysLeadAwayFromTheUsualPlaceAndBack()
    {
        Track track = Held(3);
        foreach ((int right, int up) in ((int, int)[])[(1, 0), (-1, 0), (0, 1), (0, -1)])
        {
            Complex away = track.Step(Usual, right, up, Visible);
            Assert.That((away - Usual).Magnitude, Is.EqualTo(0.05).Within(0.01), $"{right}, {up}");
            Assert.That(track.Step(away, -right, -up, Visible), Is.EqualTo(Usual));
        }
    }
}

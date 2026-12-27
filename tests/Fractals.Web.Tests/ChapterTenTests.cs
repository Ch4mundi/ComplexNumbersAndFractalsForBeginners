using System.Numerics;
using Fractals.Core;
using Fractals.Web.Client.Demos;
using Fractals.Web.Client.Interop;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Tests;

/// <summary>What the experiments of chapter 10 calculate and say. How the bodies look and turn is tested in the browser.</summary>
public class ChapterTenTests
{
    private static readonly PictureSize Desktop = new(1000, 600);

    // ---------------------------------------------------------------- cards and dice

    [Test]
    public void TheCardsEndTheSameWayAndTheDiceDoNot()
    {
        Assert.That(Dice.Direction(largeFirst: true, 2), Is.EqualTo(225).And.EqualTo(Dice.Direction(largeFirst: false, 2)));
        Assert.That((Dice.Direction(largeFirst: true, 1), Dice.Direction(largeFirst: false, 1)), Is.EqualTo((180.0, 135.0)), "in between, they lie differently");
        Assert.That((Dice.OnTop(turnsFirst: true), Dice.OnTop(turnsFirst: false)), Is.EqualTo((3, 5)));
    }

    // Worked out by hand, for a die with the 2 in front, the 3 on the right and the 1 on top. Opposite faces add up to seven.
    [TestCase(true, 0, new[] { 1, 2, 3 })]
    [TestCase(true, 1, new[] { 1, 2, 4 })]
    [TestCase(true, 2, new[] { 1, 2, 3 })]
    [TestCase(false, 1, new[] { 1, 3, 5 })]
    [TestCase(false, 2, new[] { 1, 4, 5 })]
    public void ThreeFacesOfADieCanBeSeen(bool turnsFirst, double time, int[] eyes)
    {
        IReadOnlyList<Dice.Face> faces = Dice.Faces(turnsFirst, time);
        Assert.That(faces.Select(face => face.Eyes).Order(), Is.EqualTo(eyes));
        Assert.That(faces.Select(face => face.Dots.Length), Is.EqualTo(faces.Select(face => face.Eyes)));
    }

    // Also in the middle of a movement, both stay in the drawing and beside each other.
    [Test]
    public void NothingLeavesTheDrawing()
    {
        for (double time = 0; time <= 2; time += 0.05)
        {
            foreach (bool order in (bool[])[true, false])
            {
                Complex[] corners = [.. Dice.Faces(order, time).SelectMany(face => face.Corners), .. Dice.Card(Dice.Direction(order, time)).Corners];
                Assert.That(corners.Select(corner => Math.Abs(corner.Real)).Max(), Is.LessThan(Dice.Beside), $"{order} {time}");
                Assert.That(corners.Select(corner => Math.Abs(corner.Imaginary)).Max(), Is.LessThan(Dice.Frame.YMax), $"{order} {time}");
            }
        }
    }

    [TestCase(false, false, "Both cards lie the same way. Each will make a quarter turn and an eighth of a turn, but in a different order.", "Beide Karten liegen gleich. Jede macht gleich eine Vierteldrehung und eine Achteldrehung, aber in anderer Reihenfolge.")]
    [TestCase(false, true, "Both cards lie the same way again. The order makes no difference.", "Beide Karten liegen wieder gleich. Die Reihenfolge ist egal.")]
    [TestCase(true, false, "Both dice lie the same way, with the 1 on top. Each will turn once to the left and tip once forward, but in a different order.", "Beide Würfel liegen gleich, mit der 1 oben. Jeder dreht sich gleich einmal nach links und kippt einmal nach vorn, aber in anderer Reihenfolge.")]
    [TestCase(true, true, "Now the 3 is on top of one die and the 5 on top of the other. The order makes a difference.", "Jetzt liegt bei einem Würfel die 3 oben und beim anderen die 5. Die Reihenfolge ist nicht egal.")]
    public void TheSentenceBelowTheDiceFits(bool isInSpace, bool isDone, string english, string german) =>
        Assert.That((Dice.Sentence(Lang.En, isInSpace, isDone), Dice.Sentence(Lang.De, isInSpace, isDone)), Is.EqualTo((english, german)));

    // ---------------------------------------------------------------- the globe

    // 2 · cos(2b) / cos(b), calculated by hand.
    [TestCase(0, 2.0)]
    [TestCase(15, 1.793)]
    [TestCase(30, 1.155)]
    [TestCase(40, 0.453)]
    [TestCase(45, 0.0)]
    public void TheRingIsSquashedTowardsThePole(int latitude, double sideways) =>
        Assert.That(new Globe(20, latitude).Sideways, Is.EqualTo(sideways).Within(0.001));

    // Measured at the drawing: where the parallel of the blue place crosses the doubled ring, its width is as the sentence says. A small ring
    // on a ball becomes narrower only by the slant, and that is the same for the round ring around the same place.
    [Test]
    public void TheRingInTheDrawingFitsTheSentence([Range(0, 40, 5)] int latitude)
    {
        // Of a small ring, the first point lies east of the place and the 37th west of it.
        Globe globe = new(20, latitude), there = new(40, 2 * latitude);
        (Complex[] ring, Complex[] doubled) = globe.Rings();
        double width = (doubled[0] - doubled[36]).Magnitude, height = (doubled[18] - doubled[54]).Magnitude;
        Complex[] round = there.Rings().Ring;
        Assert.That(width / (round[0] - round[36]).Magnitude, Is.EqualTo(globe.Sideways).Within(0.12), "width");
        Assert.That(height / (round[18] - round[54]).Magnitude, Is.EqualTo(2).Within(0.05), "height");
        Assert.That(ring, Has.Length.EqualTo(72));
    }

    // "Pinched like a bow tie": both ends of the middle are almost at the pole, and above and below, the ring is wider.
    [Test]
    public void AtHalfTheWayToThePoleTheRingIsPinched()
    {
        Globe globe = new(20, 45);
        (_, Complex[] doubled) = globe.Rings();
        double At(int i, int j) => (doubled[i] - doubled[j]).Magnitude;
        Assert.That(At(0, 36), Is.LessThan(0.03));
        Assert.That(At(9, 27), Is.GreaterThan(0.1));
        Assert.That(At(63, 45), Is.GreaterThan(0.1));
    }

    [Test]
    public void EveryPlaceOnTheGlobeCanBeReachedWithTheKeys()
    {
        Complex place = new Globe(0, 0).Place;
        Assert.That(Globe.Track.IsFlat);
        for (int i = 1; i <= 12; i++)
        {
            place = Globe.Track.Step(place, right: 1, up: 0, Globe.Frame);
            Assert.That(Globe.From(place), Is.EqualTo(new Globe(Math.Min(50, 5 * i), 0)));
        }

        for (int i = 1; i <= 12; i++)
        {
            place = Globe.Track.Step(place, right: 0, up: 1, Globe.Frame);
            Assert.That(Globe.From(place), Is.EqualTo(new Globe(50, Math.Min(45, 5 * i))));
        }

        Assert.That(Globe.From(Globe.Track.Step(place, -1, -1, Globe.Frame)), Is.EqualTo(new Globe(45, 40)));
        Assert.That(Globe.From(Globe.Track.Nearest(new Globe(25, 20).Place + new Complex(0.02, -0.02), Globe.Frame)), Is.EqualTo(new Globe(25, 20)));
    }

    // From the front, both places are always on the visible half of the globe.
    [Test]
    public void BothPlacesAreInFrontOfTheGlobe()
    {
        (_, _, Point3 back) = Photo.CameraAt(double.DegreesToRadians(45), double.DegreesToRadians(28));
        foreach (int longitude in Enumerable.Range(0, 11).Select(i => 5 * i))
        {
            foreach (int latitude in Enumerable.Range(0, 10).Select(i => 5 * i))
            {
                (double sin, double cos) = Math.SinCos(double.DegreesToRadians(2 * longitude));
                (double sinUp, double cosUp) = Math.SinCos(double.DegreesToRadians(2 * latitude));
                Point3 doubled = new(cosUp * cos, cosUp * sin, sinUp);
                Assert.That(doubled.Dot(back), Is.GreaterThan(0), $"{longitude} {latitude}");
                Globe globe = new(longitude, latitude);
                Assert.That(globe.DoubledPlace.Magnitude, Is.LessThan(1.0001));
                Assert.That((globe.DoubledPlace - new Complex(doubled.Dot(Photo.CameraAt(Math.PI / 4, double.DegreesToRadians(28)).Right), doubled.Dot(Photo.CameraAt(Math.PI / 4, double.DegreesToRadians(28)).Up))).Magnitude, Is.LessThan(1e-9));
            }
        }
    }

    [TestCase(0, "On the equator, the ring becomes twice as high and twice as wide. It stays round.", "Am Äquator wird der Ring doppelt so hoch und doppelt so breit. Er bleibt rund.")]
    [TestCase(30, "Here the ring becomes twice as high, but in the middle only 1.15\u00A0times as wide.", "Hier wird der Ring doppelt so hoch, aber in der Mitte nur 1,15-\u2060mal so breit.")]
    [TestCase(45, "Here the middle of the ring lands on the pole, and there its width is 0. The ring is pinched like a bow tie.", "Hier landet die Mitte des Rings auf dem Pol, und dort ist seine Breite 0. Der Ring ist eingeschnürt wie eine Fliege am Hemdkragen.")]
    public void TheSentenceBelowTheGlobeFits(int latitude, string english, string german)
    {
        Globe globe = new(35, latitude);
        Assert.That((globe.Sentence(Lang.En), globe.Sentence(Lang.De)), Is.EqualTo((english, german)));
    }

    // ---------------------------------------------------------------- the bodies

    [TestCase(2, 20, 0, "The knife cuts at height 0. The cut face is the Mandelbrot set.", "Das Messer schneidet auf der Höhe 0. Die Schnittfläche ist die Mandelbrot-Menge.")]
    [TestCase(2, 12, 0, "The knife cuts at height 0. The cut face is the Mandelbrot set.", "Das Messer schneidet auf der Höhe 0. Die Schnittfläche ist die Mandelbrot-Menge.")]
    [TestCase(2, 11, 0, "The knife cuts at height 0. With more steps, the cut face becomes the Mandelbrot set.", "Das Messer schneidet auf der Höhe 0. Mit mehr Schritten wird die Schnittfläche zur Mandelbrot-Menge.")]
    [TestCase(8, 8, 0, "The knife cuts at height 0. The cut face shows the flat picture for z⁸ + c.", "Das Messer schneidet auf der Höhe 0. Die Schnittfläche zeigt das flache Bild zu z⁸ + c.")]
    [TestCase(10, 8, 0, "The knife cuts at height 0. The cut face shows the flat picture for z¹⁰ + c.", "Das Messer schneidet auf der Höhe 0. Die Schnittfläche zeigt das flache Bild zu z¹⁰ + c.")]
    [TestCase(2, 20, 0.3, "With the power 2, the body looks smeared, as if someone had wiped over it.", "Mit der Potenz 2 sieht der Körper verwischt aus, als hätte jemand darübergestrichen.")]
    [TestCase(3, 8, 1.3, "With the power 3, the same pattern comes twice around the upright axis.", "Mit der Potenz 3 kommt dasselbe Muster rings um die senkrechte Achse zweimal.")]
    [TestCase(8, 8, 1.3, "With the power 8, the same pattern comes 7\u00A0times around the upright axis.", "Mit der Potenz 8 kommt dasselbe Muster rings um die senkrechte Achse 7-\u2060mal.")]
    public void TheSentenceBelowTheMandelbulbFits(int power, int steps, double knife, string english, string german) =>
        Assert.That((Bodies.Bulb(Lang.En, power, steps, knife), Bodies.Bulb(Lang.De, power, steps, knife)), Is.EqualTo((english, german)));

    [TestCase(-1, 0, 1.3, "This is the whole body for this c.", "Das ist der ganze Körper zu diesem c.")]
    [TestCase(-1, 0, 0, "The cut face is the Julia set for this c.", "Die Schnittfläche ist die Julia-Menge zu diesem c.")]
    [TestCase(0.28, 0.53, -0.2, "The knife does not cut at height 0, so this is not the Julia set.", "Das Messer schneidet nicht auf der Höhe 0, deshalb ist das nicht die Julia-Menge.")]
    [TestCase(0.6, 0.6, 0, "This c lies outside of the black. You see what is left after 40 steps, and every further step takes some of it away.", "Dieses c liegt außerhalb der schwarzen Fläche. Du siehst, was nach 40 Schritten übrig ist, und jeder weitere nimmt etwas davon weg.")]
    public void TheSentenceBelowTheJuliaBodyFits(double real, double imaginary, double knife, string english, string german) =>
        Assert.That((Bodies.Julia(Lang.En, new(real, imaginary), knife), Bodies.Julia(Lang.De, new(real, imaginary), knife)), Is.EqualTo((english, german)));

    // All four buttons lead to numbers in the Mandelbrot set. Otherwise there would be no whole body.
    [Test]
    public void TheNumbersOfTheButtonsBelongToTheMandelbrotSet() =>
        Assert.That(Bodies.Numbers.Where(c => JuliaSet.StepsUntilZeroFlees(Family.Mandelbrot, c) is not null), Is.Empty);

    // A slider in steps of 0.05 that begins at −1.3 reaches 0 only almost.
    [Test]
    public void TheKnifeReachesZeroExactly()
    {
        double[] stops = [.. Enumerable.Range(0, 53).Select(i => Bodies.Snapped(Bodies.Lowest + i * 0.05))];
        Assert.That(stops, Does.Contain(0.0).And.Contain(Bodies.Highest));
        Assert.That(stops.Where(stop => double.IsNegative(stop) && stop == 0), Is.Empty, "nobody wants to read −0.00");
        foreach (double almost in (double[])[5.6e-17, -5.6e-17, -0.0])
        {
            Assert.That(BitConverter.DoubleToInt64Bits(Bodies.Snapped(almost)), Is.Zero, "exactly 0, and without a minus");
        }

        Assert.That((Bodies.Height(Lang.En, 0), Bodies.Height(Lang.De, 0)), Is.EqualTo(("height 0.00", "Höhe 0,00")));
        Assert.That((Bodies.Height(Lang.En, 1.3), Bodies.Height(Lang.De, 1.3)), Is.EqualTo(("cuts nothing", "schneidet nichts ab")));
        Assert.That((Bodies.Cut(1.3), Bodies.Cut(1.25)), Is.EqualTo((BodyRule.NoKnife, 1.25)));
    }

    // "Cuts nothing" has to be true for every position of the sliders, also for the ball of two steps.
    [Test]
    public void NoBodyReachesTheKnifeAtItsHighestPlace([Range(2, 10)] int power, [Values(2, 3, 8)] int steps)
    {
        View view = View.Around(-1.5, -1.5, 1.5, 1.5, Desktop);
        BodyRule whole = new(new Mandelbulb(power), steps), cut = whole with { Knife = BodyRule.NoKnife + 5 };
        foreach ((int x, int y) in (IEnumerable<(int, int)>)[(500, 300), (500, 60), (350, 200), (700, 500)])
        {
            Assert.That(whole.PhotoOf(view, Desktop).At(x, y), Is.EqualTo(cut.PhotoOf(view, Desktop).At(x, y)));
        }
    }

    // ---------------------------------------------------------------- the camera

    [Test]
    public void TheCameraStopsAboveAndBelowButNotAround()
    {
        BodyRule rule = new(new Mandelbulb(8), 8);
        View home = View.Around(rule.Home.XMin, rule.Home.YMin, rule.Home.XMax, rule.Home.YMax, Desktop);
        Assert.That((home.X.High, home.Y.High), Is.EqualTo(BodyRule.Beginning).Using<(double X, double Y)>((a, b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y) < 1e-12));

        Assert.That(rule.Hold(home with { Y = 9 }, home).Y.High, Is.EqualTo(Math.PI / 2));
        Assert.That(rule.Hold(home with { Y = -9 }, home).Y.High, Is.EqualTo(-Math.PI / 2));
        Assert.That(rule.Hold(home with { X = 50 }, home).X.High, Is.EqualTo(50), "around the body, there is no end");
        Assert.That(rule.Hold(home with { Width = 1000 }, home).Width, Is.EqualTo(4 * home.Width));
        Assert.That(home.Width / rule.Deepest(Desktop), Is.EqualTo(BodyRule.DeepestZoom).Within(1e-9));
    }

    // "From above" must not turn the body around several times, if somebody has flown around it several times before.
    [Test]
    public void TheWayToAnotherSideIsTheShorterOne([Values(-20.0, -4.7, -1.1, 0.0, 1.5, 13.0)] double direction)
    {
        View above = BodyRule.From(new View(direction, 0.45, 5), BodyRule.Top);
        Assert.That(Math.Abs(above.X.High - direction), Is.LessThanOrEqualTo(Math.PI + 1e-9));
        Assert.That(Math.Cos(above.X.High - BodyRule.Top.Direction), Is.EqualTo(1).Within(1e-9), "the same side");
        Assert.That((above.Y.High, above.Width), Is.EqualTo((Math.PI / 2, 5.0)));
    }

    // Another power or other steps keep the view, but the other kind of body begins anew.
    [Test]
    public void TheViewStaysWithTheSameKindOfBody()
    {
        BodyRule bulb = new(new Mandelbulb(8), 8), julia = new(new JuliaBody(-1), 40);
        Assert.That(bulb.IsLike(new BodyRule(new Mandelbulb(2), 20, 0)));
        Assert.That(julia.IsLike(new BodyRule(new JuliaBody(0), 40)));
        Assert.That(bulb.IsLike(julia), Is.False);
        Assert.That(bulb.IsLike(new FractalRule(Family.Mandelbrot)), Is.False);
    }

    // ---------------------------------------------------------------- without a graphics card

    [Test]
    public void AStillPictureShowsTheBodyAndTheBoardBesideIt()
    {
        PictureSize size = new(60, 36);
        BodyRule rule = new(new Mandelbulb(8), 8);
        View view = View.Around(rule.Home.XMin, rule.Home.YMin, rule.Home.XMax, rule.Home.YMax, size);
        byte[] pixels = new byte[4 * size.Width * size.Height];
        for (int row = 0; row < size.Height; row++)
        {
            StillPicture.DrawRow(pixels, row, rule, view, size, Bodies.BulbColours, isDust: false);
        }

        Assert.That(pixels[..4], Is.EqualTo(new byte[4]), "beside the body, nothing is drawn");
        Photo photo = rule.PhotoOf(view, size);
        (byte red, byte green, byte blue) = Bodies.BulbColours.At(photo.At(30.5, 18.5)!.Value);
        Assert.That(pixels[(4 * (18 * 60 + 30))..(4 * (18 * 60 + 31))], Is.EqualTo(new byte[] { red, green, blue, 255 }));

        // The body is about 2.3 wide, the picture 5.
        double share = pixels.Where((_, i) => i % 4 == 3).Average(alpha => alpha / 255.0);
        Assert.That(share, Is.InRange(0.2, 0.4));
    }

    // "Who has been hiding in there?" The cut seen from above is the picture of chapter 7, in the same place: nothing of the set is missing,
    // and what is seen beside it lies close to it. The threads of the set look thicker, because a ray arrives a pixel before them, and in
    // some places the lower half of the body sticks out a little below the cut.
    [Test]
    public void TheCutSeenFromAboveIsTheMandelbrotSet()
    {
        View view = View.Around(BodyRule.Top.Direction - 1.5, BodyRule.Top.Height - 1.5, BodyRule.Top.Direction + 1.5, BodyRule.Top.Height + 1.5, Desktop);
        Photo photo = new BodyRule(new Mandelbulb(2), 20, 0).PhotoOf(view, Desktop);
        double pixel = view.PixelStep(Desktop);
        (int inside, int beside) = (0, 0);
        for (int row = 5; row < Desktop.Height; row += 10)
        {
            for (int column = 5; column < Desktop.Width; column += 10)
            {
                Complex c = new((column - 500) * pixel, (300 - row) * pixel);
                bool isSeen = photo.At(column, row) is not null;
                double distance = Distance(c);
                if (distance == 0)
                {
                    inside++;
                    Assert.That(isSeen, $"{c} belongs to the set");
                }
                else if (distance > 0.11)
                {
                    beside++;
                    Assert.That(isSeen, Is.False, $"{c} is {distance:0.000} away from the set");
                }
            }
        }

        Assert.That(inside, Is.InRange(590, 625), "the set covers 1.5 of the 15 square units in the picture");
        Assert.That(beside, Is.GreaterThan(4500));

        // The well-known estimate for the distance to the Mandelbrot set, 2 |z| ln |z| / |dz/dc|. It is at most four times too large.
        static double Distance(Complex c)
        {
            (Complex z, Complex change) = (0, 0);
            for (int i = 0; i < 1000; i++)
            {
                (z, change) = (z * z + c, 2 * z * change + 1);
                if (z.Magnitude > 100)
                {
                    return 2 * z.Magnitude * Math.Log(z.Magnitude) / change.Magnitude;
                }
            }

            return 0;
        }
    }
}

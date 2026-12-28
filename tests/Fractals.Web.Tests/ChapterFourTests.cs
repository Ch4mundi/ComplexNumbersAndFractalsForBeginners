using System.Numerics;
using Fractals.Core;
using Fractals.Web.Client.Demos;
using Fractals.Web.Client.Interop;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Tests;

/// <summary>What the experiments of chapter 4 calculate and say. How they move is tested in the browser.</summary>
public class ChapterFourTests
{
    private static readonly LineRule Snowflake = LineRule.Snowflake(LineRule.SnowflakeTip);
    private static readonly LineRule Dragon = LineRule.Dragon(LineRule.DragonTip);
    private static readonly Area Everything = new(-10, -10, 10, 10);

    [TestCase(0, "This is the start: one line from 0 to 1.", "Das ist der Start: ein Strich von 0 nach 1.")]
    [TestCase(1, "The line has become 4 smaller ones.", "Aus dem Strich sind 4 kleinere geworden.")]
    [TestCase(3, "Each line has become 4 smaller ones: 4 · 16 = 64.", "Aus jedem Strich sind 4 kleinere geworden: 4 · 16 = 64.")]
    [TestCase(6, "4 · 1024 = 4096 lines. You would hardly see any more.", "4 · 1024 = 4096 Striche. Mehr würdest du kaum sehen.")]
    public void LinesAreCounted(int steps, string english, string german)
    {
        Assert.That(Plain(Growth.Sentence(Lang.En, Snowflake, steps, Growth.MostForSnowflake)), Is.EqualTo(english));
        Assert.That(Plain(Growth.Sentence(Lang.De, Snowflake, steps, Growth.MostForSnowflake)), Is.EqualTo(german));
    }

    // "You would hardly see any more" is only true if every line has become short.
    [Test]
    public void TheLastSentenceDependsOnTheLengthOfTheLines()
    {
        string known = Plain(Growth.Sentence(Lang.De, Dragon, Growth.MostForDragon, Growth.MostForDragon));
        string slanted = Plain(Growth.Sentence(Lang.De, LineRule.Dragon(new Complex(0.8, 0.4)), Growth.MostForDragon, Growth.MostForDragon));

        Assert.That(known, Is.EqualTo("2 · 8192 = 16.384 Striche. Mehr würdest du kaum sehen."));
        Assert.That(slanted, Is.EqualTo("2 · 8192 = 16.384 Striche. Das ist hier der letzte Schritt."));
        foreach ((LineRule rule, int most) in new[] { (Snowflake, Growth.MostForSnowflake), (Dragon, Growth.MostForDragon) })
        {
            Complex[] places = rule.Draw(most);
            Assert.That(places.Zip(places.Skip(1), (a, b) => (b - a).Magnitude).Max(), Is.EqualTo(rule.Longest(most)).Within(1e-12).And.LessThan(0.01));
        }
    }

    // The visitor should be able to come back to the exact snowflake, and the arrow keys must not get caught there.
    [Test]
    public void TheTipOfTheSnowflakeIsAMagnet()
    {
        Track track = Growth.TrackOfTheTip;

        Assert.That(track.Nearest(new Complex(0.502, 0.291), Everything), Is.EqualTo(LineRule.SnowflakeTip));
        Assert.That(track.Nearest(new Complex(0.5, 0.31), Everything), Is.EqualTo(new Complex(0.5, 0.31)));
        foreach ((int right, int up) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
        {
            Complex next = track.Step(LineRule.SnowflakeTip, right, up, Everything);
            Assert.That((next - LineRule.SnowflakeTip).Magnitude, Is.InRange(0.01, 0.03));
            Assert.That(Math.Sign(Math.Round((next - LineRule.SnowflakeTip).Real, 6)), Is.EqualTo(right));
        }
    }

    [Test]
    public void TheTipStaysWhereNoCopyIsLargerThanTheWhole()
    {
        for (double x = -1; x <= 2; x += 0.07)
        {
            for (double y = -1; y <= 1; y += 0.07)
            {
                Complex tip = Growth.TrackOfTheTip.Nearest(new Complex(x, y), Everything);
                Assert.That(tip.Imaginary, Is.InRange(0, 0.5));
                Assert.That(LineRule.Dragon(tip).Copies.Max(copy => copy.Turn.Magnitude), Is.LessThanOrEqualTo(1 + 1e-9));
                Assert.That(LineRule.Snowflake(tip).Copies.Max(copy => copy.Turn.Magnitude), Is.LessThan(0.7));
            }
        }

        Assert.That(Growth.TrackOfTheTip.Nearest(new Complex(0.5, 3), Everything), Is.EqualTo(LineRule.DragonTip), "the dragon is at the edge");
    }

    // "Halfway to A" is what the copy does, for the corner that the sentence names.
    [Test]
    public void EveryJumpLeadsHalfwayToTheCornerThatIsNamed()
    {
        Assert.That(Corners.All.Select((_, i) => Corners.Name(i)), Is.EqualTo(new[] { "A", "B", "C" }));
        Assert.That(Corners.All.Zip([.. Corners.All.Skip(1), Corners.All[0]], (a, b) => (b - a).Magnitude), Has.All.EqualTo(2).Within(1e-12));
        for (int corner = 0; corner < 3; corner++)
        {
            Complex landed = Corners.Copies[corner].Of(Corners.Start);
            Assert.That((landed - (Corners.Start + Corners.All[corner]) / 2).Magnitude, Is.LessThan(1e-15));
        }

        Assert.That(Corners.Sentence(Lang.En, 4, 1, isLast: true), Is.EqualTo("Jump 4: halfway to B."));
        Assert.That(Corners.Sentence(Lang.De, 4, 2, isLast: true), Is.EqualTo("Sprung 4: den halben Weg zu C."));
        Assert.That(Corners.DrawLots().Lots, Has.Count.EqualTo(Corners.Most).And.All.LessThan(3));
    }

    // Question 1: from anywhere in the triangle, a jump leads into one of the three small ones and never into the hole between them.
    [Test]
    public void NoJumpLeadsIntoTheHole()
    {
        Complex[] hole = [.. Corners.All.Select((corner, i) => (corner + Corners.All[(i + 1) % 3]) / 2)];
        for (double a = 0; a <= 1; a += 0.05)
        {
            for (double b = 0; b <= 1 - a + 1e-9; b += 0.05)
            {
                Complex place = a * Corners.All[0] + b * Corners.All[1] + (1 - a - b) * Corners.All[2];
                Assert.That(Corners.Copies.Select(copy => IsInside(copy.Of(place), hole)), Has.All.False, $"{place}");
            }
        }

        Assert.That(IsInside(new Complex(0, 0.6), hole), "the middle does lie in it");

        static bool IsInside(Complex place, Complex[] corners) => corners
            .Select((corner, i) => ((place - corner) * Complex.Conjugate(corners[(i + 1) % 3] - corner)).Imaginary)
            .All(side => side < -1e-9);
    }

    // The table of the book, as it is quoted everywhere: a, b, c, d, e, f.
    [Test]
    public void TheFernIsBarnsleys()
    {
        double[][] table = [[0.85, 0.04, -0.04, 0.85, 0, 1.6], [0.2, -0.26, 0.23, 0.22, 0, 1.6], [-0.15, 0.28, 0.26, 0.24, 0, 0.44], [0, 0, 0, 0.16, 0, 0]];
        IReadOnlyList<Copy> copies = Patterns.Fern(Fern.Largest);

        foreach (Complex z in new Complex[] { 0, new(-1, 5), new(2, 9) })
        {
            for (int i = 0; i < 4; i++)
            {
                double[] row = table[i];
                Complex expected = new(row[0] * z.Real + row[1] * z.Imaginary + row[4], row[2] * z.Real + row[3] * z.Imaginary + row[5]);
                Assert.That((copies[i].Of(z) - expected).Magnitude, Is.LessThan(0.01), $"copy {i}"); // the stem: 0.1606 and not 0.16
            }
        }

        Assert.That(copies[0].Mirrored, Is.EqualTo(Complex.Zero), "the text says that it is a multiplication and an addition");
        Assert.That(copies.Skip(1).Select(copy => copy.Mirrored), Has.None.EqualTo(Complex.Zero), "the others need more, says the formula");
    }

    // "Each piece of the stem is the one before it times w", wherever the ring is.
    [Test]
    public void TheStemConsistsOfThePowersOfW()
    {
        for (double degrees = 0; degrees < 360; degrees += 13)
        {
            Complex place = Fern.TrackOfTheRing.Nearest(Fern.Shoot + Polar.At(degrees, 5), Everything);
            Complex w = Fern.NumberAt(place);
            Copy largest = Patterns.Fern(w)[0];
            Complex[] joints = [0, Fern.Shoot, largest.Of(Fern.Shoot), largest.Of(largest.Of(Fern.Shoot))];

            Assert.That(w.Magnitude, Is.InRange(0.88, 0.9 + 1e-9), "never as long as 1");
            Assert.That((joints[2] - place).Magnitude, Is.LessThan(1e-12), "the ring is at the end of the second piece");
            Assert.That((joints[3] - joints[2] - w * (joints[2] - joints[1])).Magnitude, Is.LessThan(1e-12));
            Assert.That((Fern.PlaceOf(w) - place).Magnitude, Is.LessThan(1e-12));
        }
    }

    [TestCase(0.85, -0.04, "0.85 times as long as the one before it and turned by 3° to the right.", "0,85-mal so lang wie das davor und um 3° nach rechts gedreht.")]
    [TestCase(0.6, 0.4, "0.72 times as long as the one before it and turned by 34° to the left.", "0,72-mal so lang wie das davor und um 34° nach links gedreht.")]
    [TestCase(0.8, 0, "0.8 times as long as the one before it and points in the same direction.", "0,8-mal so lang wie das davor und zeigt in dieselbe Richtung.")]
    [TestCase(-0.5, 0, "0.5 times as long as the one before it and turned by 180° to the left.", "0,5-mal so lang wie das davor und um 180° nach links gedreht.")]
    public void TheStemIsDescribed(double real, double imaginary, string english, string german)
    {
        Assert.That(Plain(Fern.Sentence(Lang.En, new Complex(real, imaginary))), Is.EqualTo("Each piece of the stem is " + english));
        Assert.That(Plain(Fern.Sentence(Lang.De, new Complex(real, imaginary))), Is.EqualTo("Jedes Stück des Stängels ist " + german));
    }

    [Test]
    public void NothingIsLeftOfTheStemTimesZero() => Assert.That(Fern.Sentence(Lang.De, 0), Does.StartWith("Mal 0 bleibt vom zweiten Stück nichts übrig."));

    [TestCase(81, 3, 243)]
    [TestCase(27, 12, 324)]
    [TestCase(9, 48, 432)]
    [TestCase(3, 192, 576)]
    [TestCase(1, 768, 768)]
    public void TheSnowflakeIslandGetsALongerCoastWithEveryRuler(int ruler, int times, int length)
    {
        CoastLength coast = Coast.Measure(isRound: false, ruler);

        Assert.That((coast.WholeSteps, coast.Rest, coast.Length), Is.EqualTo((times, 0, length)));
        AssertThatTheRulerWasPutDownProperly(coast);
        Assert.That(coast.Places.Select(place => Coast.Outline(false).Min(other => (other - place).Magnitude)), Has.All.LessThan(1e-9), "from coast to coast");
        Assert.That(Plain(Coast.Sentence(Lang.En, coast)), Is.EqualTo($"{times} times {ruler} km make {length} km."));
        Assert.That(Plain(Coast.Sentence(Lang.De, coast)), Is.EqualTo($"{times}-mal {ruler} km ergeben {length} km."));
    }

    [TestCase(81, "3 times 81 km make 243 km.", "3-mal 81 km ergeben 243 km.")]
    [TestCase(27, "10 times 27 km and another 19.8 km make 289.8 km.", "10-mal 27 km und ein Rest von 19,8 km ergeben 289,8 km.")]
    [TestCase(1, "293 times 1 km and another 0.8 km make 293.8 km.", "293-mal 1 km und ein Rest von 0,8 km ergeben 293,8 km.")]
    public void TheRoundIslandIsMeasured(int ruler, string english, string german)
    {
        CoastLength coast = Coast.Measure(isRound: true, ruler);

        AssertThatTheRulerWasPutDownProperly(coast);
        Assert.That(Plain(Coast.Sentence(Lang.En, coast)), Is.EqualTo(english));
        Assert.That(Plain(Coast.Sentence(Lang.De, coast)), Is.EqualTo(german));
    }

    // "The length of the round coast settles at 293.8 km", and there the ruler fits about three times as often each time.
    [Test]
    public void OnlyTheRoundCoastSettles()
    {
        double[] round = [.. Coast.Rulers.Select(ruler => Coast.Measure(true, ruler).Length)];
        double around = Math.Tau * 81 / Math.Sqrt(3);

        Assert.That(round, Is.Ordered.Ascending.And.All.LessThan(around));
        Assert.That(round[^2..].Select(length => Coast.Kilometres(Lang.En, length)), Has.All.EqualTo("293.8\u00A0km"));
        Assert.That(Coast.Kilometres(Lang.En, around), Is.EqualTo("293.8\u00A0km"));
        Assert.That(Coast.Measure(true, 1).Steps / Coast.Measure(true, 3).Steps, Is.EqualTo(3).Within(0.01));
        // The numbers in the sentence add up, although each of them is rounded.
        foreach (CoastLength coast in Coast.Rulers.Select(ruler => Coast.Measure(true, ruler)))
        {
            Assert.That(coast.WholeSteps * coast.Ruler + Math.Round(coast.Rest, 1), Is.EqualTo(Math.Round(coast.Length, 1)).Within(1e-9));
        }
    }

    // Question 3: the round island holds the whole snowflake, and both go through the same corners.
    [Test]
    public void TheSnowflakeFitsIntoTheRoundIsland()
    {
        double radius = Coast.Outline(true)[0].Magnitude;

        Assert.That(Coast.Outline(true).Select(place => place.Magnitude), Has.All.EqualTo(radius).Within(1e-9));
        Assert.That(Coast.Outline(false).Select(place => place.Magnitude), Has.All.LessThanOrEqualTo(radius + 1e-9));
        Assert.That(Coast.Outline(false).Count(place => place.Magnitude > radius - 1e-9), Is.GreaterThanOrEqualTo(6));
    }

    // The numbers of the table, the questions and the formula.
    [Test]
    public void TheDimensionsOfTheText()
    {
        Assert.That(Math.Pow(3, 1.26), Is.EqualTo(4).Within(0.01));
        Assert.That(Math.Log(4) / Math.Log(3), Is.EqualTo(1.262).Within(0.0005));
        Assert.That(Math.Log(3) / Math.Log(2), Is.EqualTo(1.585).Within(0.0005));
    }

    [Test]
    public void HowOftenStaysOnOneLine()
    {
        Assert.That(Lang.En.Times(10.7), Is.EqualTo("10.7\u00A0times"));
        Assert.That(Lang.De.Times(10.7), Is.EqualTo("10,7-\u2060mal"));
    }

    private static void AssertThatTheRulerWasPutDownProperly(CoastLength coast)
    {
        double[] steps = [.. coast.Places.Zip(coast.Places.Skip(1), (a, b) => (b - a).Magnitude)];
        Assert.That(steps[..coast.WholeSteps], Has.All.EqualTo(coast.Ruler).Within(1e-9));
        Assert.That(steps.Sum(), Is.EqualTo(coast.Length).Within(1e-6), "the length of what is drawn");
        Assert.That((coast.Places[^1] - coast.Places[0]).Magnitude, Is.LessThan(1e-9), "back at the start");
    }

    private static string Plain(string text) => text.Replace('\u00A0', ' ').Replace("\u2060", "");
}

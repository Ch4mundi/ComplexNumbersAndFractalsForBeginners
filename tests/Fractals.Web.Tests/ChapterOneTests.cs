using System.Numerics;
using Fractals.Web.Client.Demos;
using Fractals.Web.Client.Interop;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Tests;

/// <summary>What chapter 1 claims, tried with every step that its experiments allow.</summary>
public class ChapterOneTests
{
    [Test]
    public void NoStepOnTheNumberLineReachesTheGoal()
    {
        for (int tenths = -StepTwice.MostTenths; tenths <= StepTwice.MostTenths; tenths++)
        {
            double once = StepTwice.OnceOnLine(tenths);
            double twice = StepTwice.TwiceOnLine(tenths);

            Assert.That(twice, Is.EqualTo(once * once).Within(1e-12));
            Assert.That(twice, Is.GreaterThanOrEqualTo(0));
            Assert.That(StepTwice.OnLine(tenths), Is.EqualTo(once switch
            {
                1 => StepResult.NoStep,
                0 => StepResult.Lost,
                -1 => StepResult.ThereAndBack,
                > 0 => StepResult.StaysRight,
                _ => StepResult.CrossesTwice,
            }), $"times {once}");
        }
    }

    [Test]
    public void ExactlyTwoTurnsReachTheGoal()
    {
        var reached = new List<int>();
        for (int degrees = 0; degrees < 360; degrees += StepTwice.DegreeStep)
        {
            Complex once = StepTwice.Turned(degrees);
            Complex twice = StepTwice.Turned(2 * degrees);
            Assert.That((once * once - twice).Magnitude, Is.LessThan(1e-12), "turning twice is multiplying twice");

            bool isThere = twice == StepTwice.Goal; // not almost
            StepResult result = StepTwice.OnCircle(degrees);
            Assert.That(result is StepResult.QuarterLeft or StepResult.QuarterRight, Is.EqualTo(isThere), $"{degrees}°");
            if (isThere)
            {
                reached.Add(degrees);
            }
            else if (degrees is not 0 and not 180)
            {
                Assert.That(result, Is.EqualTo(2 * degrees < 180 ? StepResult.TooShort : 2 * degrees < 360 ? StepResult.TooFar : StepResult.OnceAround), $"{degrees}°");
            }
        }

        Assert.That(reached, Is.EqualTo(new[] { 90, 270 }));
        Assert.That(StepTwice.OnCircle(0), Is.EqualTo(StepResult.NoStep));
        Assert.That(StepTwice.OnCircle(180), Is.EqualTo(StepResult.ThereAndBack));
    }

    // The third question: 45°, 135°, 225° and 315° lead to −1 in four steps, and nothing else does.
    [Test]
    public void FourTurnsReachTheGoalInFourWays()
    {
        int[] found = [.. Enumerable.Range(0, 360).Where(degrees => StepTwice.Turned(4 * degrees) == StepTwice.Goal)];

        Assert.That(found, Is.EqualTo(new[] { 45, 135, 225, 315 }));
    }

    [TestCase(1, "one quarter turn", "eine Vierteldrehung")]
    [TestCase(2, "2 quarter turns, together a half turn", "2 Vierteldrehungen, zusammen eine halbe Drehung")]
    [TestCase(3, "3 quarter turns", "3 Vierteldrehungen")]
    [TestCase(4, "4 quarter turns, that is once around and back at the start", "4 Vierteldrehungen, also einmal herum und zurück am Start")]
    [TestCase(5, "5 quarter turns, that is once around and 1 more", "5 Vierteldrehungen, also einmal herum und noch 1 weiter")]
    [TestCase(8, "8 quarter turns, that is 2 times around and back at the start", "8 Vierteldrehungen, also 2-mal herum und zurück am Start")]
    [TestCase(11, "11 quarter turns, that is 2 times around and 3 more", "11 Vierteldrehungen, also 2-mal herum und noch 3 weiter")]
    public void QuarterTurnsAreCountedInWords(int turns, string english, string german)
    {
        Assert.That(TimesIDemo.InWords(turns, Lang.En), Is.EqualTo(english));
        Assert.That(TimesIDemo.InWords(turns, Lang.De), Is.EqualTo(german));
    }

    [Test]
    public void AMovementStartsAndEndsGentlyAndNeverGoesBack()
    {
        double[] course = [.. Enumerable.Range(0, 101).Select(i => Motion.Course(i / 100.0))];

        Assert.That(course[0], Is.Zero);
        Assert.That(course[^1], Is.EqualTo(1));
        Assert.That(course, Is.Ordered);
        Assert.That(Motion.Course(0.5), Is.EqualTo(0.5).Within(1e-12));
        Assert.That(course[5], Is.LessThan(0.01));
        Assert.That(course[95], Is.GreaterThan(0.99));
        Assert.That(Motion.Course(-1), Is.Zero);
        Assert.That(Motion.Course(7), Is.EqualTo(1));
    }
}

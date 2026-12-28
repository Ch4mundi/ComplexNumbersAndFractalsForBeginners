using System.Numerics;
using Fractals.Core;
using Fractals.Web.Client.Demos;
using Fractals.Web.Client.Interop;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Tests;

/// <summary>What the experiments of chapter 2 say. How they move is tested in the browser.</summary>
public class ChapterTwoTests
{
    [TestCase(3, 2, "3 to the right and 2 up", "3 nach rechts und 2 nach oben")]
    [TestCase(-2, 1, "2 to the left and 1 up", "2 nach links und 1 nach oben")]
    [TestCase(-2.5, -1.5, "2.5 to the left and 1.5 down", "2,5 nach links und 1,5 nach unten")]
    [TestCase(1.5, -2, "1.5 to the right and 2 down", "1,5 nach rechts und 2 nach unten")]
    [TestCase(4, 0, "4 to the right", "4 nach rechts")]
    [TestCase(-3, 0, "3 to the left", "3 nach links")]
    [TestCase(0, 2.5, "2.5 up", "2,5 nach oben")]
    [TestCase(0, -3, "3 down", "3 nach unten")]
    [TestCase(0, 0, "", "")]
    [TestCase(1e-17, 3, "3 up", "3 nach oben", TestName = "A trace of rounding is not a step")]
    public void TheWayToAPlace(double real, double imaginary, string english, string german)
    {
        Assert.That(Places.Way(Lang.En, new Complex(real, imaginary)), Is.EqualTo(english));
        Assert.That(Places.Way(Lang.De, new Complex(real, imaginary)), Is.EqualTo(german));
    }

    [TestCase(0, 0, "the beginning of all arrows", "der Anfang aller Pfeile")]
    [TestCase(-3, 0, "3 to the left, on the number line", "3 nach links, auf der Zahlengeraden")]
    [TestCase(0, 2, "2 up, straight above 0", "2 nach oben, senkrecht über der 0")]
    [TestCase(0, -2, "2 down, straight below 0", "2 nach unten, senkrecht unter der 0")]
    [TestCase(3, 2, "3 to the right and 2 up", "3 nach rechts und 2 nach oben")]
    public void WhatIsSpecialAboutAPlace(double real, double imaginary, string english, string german)
    {
        Assert.That(Places.Describe(Lang.En, new Complex(real, imaginary)), Is.EqualTo(english));
        Assert.That(Places.Describe(Lang.De, new Complex(real, imaginary)), Is.EqualTo(german));
    }

    [Test]
    public void EveryNumberToLookForCanBeReached()
    {
        Track track = Track.Free(Places.Snap);
        Area onAPhone = new(-4.4, -3.3, 4.4, 3.3);

        Assert.That(Places.ToFind, Is.Unique);
        Assert.That(Places.ToFind, Is.All.Matches<Complex>(place => track.Nearest(place, onAPhone) == place));
        Assert.That(Places.ToFind, Has.None.EqualTo(new Complex(1, 1)), "The ring begins there.");
    }

    [Test]
    public void TheNumbersToLookForAreOnAllSides()
    {
        Assert.That(Places.ToFind.Select(place => (Math.Sign(place.Real), Math.Sign(place.Imaginary))).Distinct().Count(), Is.EqualTo(7),
            "Four corners, above, below and on the number line.");
        Assert.That(Places.ToFind.Any(place => place.Real % 1 != 0), "One with a half.");
    }

    [TestCase(2, -1, "2 − 1 = 1", "2 − 1 = 1")]
    [TestCase(-1, 2, "−1 + 2 = 1", "−1 + 2 = 1")]
    [TestCase(1, 1.5, "1 + 1.5 = 2.5", "1 + 1,5 = 2,5")]
    [TestCase(-0.5, -2, "−0.5 − 2 = −2.5", "−0,5 − 2 = −2,5")]
    [TestCase(2, 0, "2 + 0 = 2", "2 + 0 = 2")]
    [TestCase(2, -2, "2 − 2 = 0", "2 − 2 = 0")]
    public void SumsAsOneWritesThem(double first, double second, string english, string german)
    {
        Assert.That(Places.Sum(Lang.En, first, second).Replace('\u00A0', ' '), Is.EqualTo(english));
        Assert.That(Places.Sum(Lang.De, first, second).Replace('\u00A0', ' '), Is.EqualTo(german));
    }
}

using System.Globalization;
using System.Numerics;

namespace Fractals.Core.Tests;

public class TwoDoublesTests
{
    private static readonly Exact Truth = new(400);

    [Test]
    public void Keeps_what_a_double_loses()
    {
        TwoDoubles sum = (TwoDoubles)1 + 1e-20;

        Assert.That(1 + 1e-20 - 1, Is.Zero);
        Assert.That((double)(sum - 1), Is.EqualTo(1e-20));
        // (1 + 1e-10)² = 1 + 2e-10 + 1e-20
        TwoDoubles square = ((TwoDoubles)1 + 1e-10) * ((TwoDoubles)1 + 1e-10);
        Assert.That((double)(square - 1 - 2e-10), Is.EqualTo(1e-20).Within(1e-26));
    }

    [Test]
    public void Thirty_digits_are_right_in_every_operation()
    {
        Random random = new(1);
        for (int i = 0; i < 20_000; i++)
        {
            (TwoDoubles a, TwoDoubles b) = (Any(random), Any(random));
            (BigInteger exactA, BigInteger exactB) = (Truth.Of(a), Truth.Of(b));

            AssertClose(a + b, exactA + exactB, exactA + exactB);
            AssertClose(a - b, exactA - exactB, exactA - exactB);
            AssertClose(a * b, exactA * exactB >> 400, exactA * exactB >> 400);
            Assert.That(Truth.Of(-a), Is.EqualTo(-exactA));
        }
    }

    // Numbers that are nearly equal are the hard case: almost all digits cancel out, and the few that are left have to be right.
    [Test]
    public void Differences_of_nearly_equal_numbers_are_right()
    {
        Random random = new(2);
        for (int i = 0; i < 20_000; i++)
        {
            TwoDoubles a = Any(random);
            TwoDoubles b = a + random.NextDouble() * 1e-18;

            AssertClose(a - b, Truth.Of(a) - Truth.Of(b), Truth.Of(a) / 1000);
        }
    }

    [Test]
    public void The_first_double_is_always_the_nearest_one()
    {
        TwoDoubles value = new(1, 3);
        Assert.That((value.High, value.Low), Is.EqualTo((4.0, 0.0)));
        Assert.That(new TwoDoubles(1e-20, 1), Is.EqualTo(new TwoDoubles(1, 1e-20)));
    }

    [Test]
    public void Text_and_back_gives_exactly_the_same_number()
    {
        Random random = new(3);
        for (int i = 0; i < 20_000; i++)
        {
            TwoDoubles value = Any(random);
            string text = value.ToString();

            Assert.That(TwoDoubles.TryParse(text, out TwoDoubles again), text);
            Assert.That(again, Is.EqualTo(value), text);
        }
    }

    // Links are made on computers in many languages, and a plus in an address means a space.
    [Test]
    public void Text_is_the_same_in_every_language_and_may_stand_in_an_address()
    {
        CultureInfo before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");

            Assert.That(new TwoDoubles(-0.75).ToString(), Is.EqualTo("-0.75"));
            Assert.That(new TwoDoubles(0.1, 3e-18).ToString(), Is.EqualTo("0.1~3E-18"));
            Assert.That(new TwoDoubles(1.5e300).ToString(), Is.EqualTo("1.5E300"));
            Assert.That(TwoDoubles.TryParse("0.1~3E-18", out TwoDoubles value) && value == new TwoDoubles(0.1, 3e-18));
            Assert.That(TwoDoubles.TryParse("1.5E300", out value) && value == 1.5e300);
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("~")]
    [TestCase("1~")]
    [TestCase("~1")]
    [TestCase("1~2~3")]
    [TestCase("1,5")]
    [TestCase("1 5")]
    [TestCase("abc")]
    [TestCase("NaN")]
    [TestCase("Infinity")]
    [TestCase("1~-Infinity")]
    [TestCase("1E999")]
    [TestCase("1.7E308~1.7E308")]
    public void Other_texts_are_rejected(string? text)
    {
        Assert.That(TwoDoubles.TryParse(text, out TwoDoubles value), Is.False);
        Assert.That(value, Is.EqualTo(default(TwoDoubles)));
    }

    // Between -2 and 2, sometimes very small, with both doubles in use.
    private static TwoDoubles Any(Random random)
    {
        double high = (random.NextDouble() * 4 - 2) * Math.Pow(10, -random.Next(0, 12));
        return new TwoDoubles(high, high * (random.NextDouble() - 0.5) * 1e-16);
    }

    private static void AssertClose(TwoDoubles actual, BigInteger expected, BigInteger scale)
    {
        BigInteger error = BigInteger.Abs(Truth.Of(actual) - expected);
        Assert.That(error, Is.LessThanOrEqualTo(BigInteger.Abs(scale) / BigInteger.Pow(10, 30)));
    }
}

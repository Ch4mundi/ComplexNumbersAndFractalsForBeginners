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
    public void Text_and_back_is_right_to_the_last_decimal()
    {
        Random random = new(3);
        for (int i = 0; i < 20_000; i++)
        {
            TwoDoubles value = Any(random);
            int decimals = random.Next(0, 30);
            string text = value.ToText(decimals);

            Assert.That(TwoDoubles.TryParse(text, out TwoDoubles again), text);
            Assert.That(BigInteger.Abs(Truth.Of(again) - Truth.Of(value)) * 2 * BigInteger.Pow(10, decimals), Is.LessThanOrEqualTo((BigInteger.One << 400) + (BigInteger.One << 330)), text);
            Assert.That(again.ToText(decimals), Is.EqualTo(text), "written again");
        }
    }

    // Links are made on computers in many languages.
    [TestCase("")]
    [TestCase("de-DE")]
    [TestCase("ar-SA")]
    public void Text_is_the_same_in_every_language(string culture)
    {
        CultureInfo before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);

            Assert.That(new TwoDoubles(-0.75).ToText(5), Is.EqualTo("-0.75"));
            Assert.That(new TwoDoubles(12).ToText(3), Is.EqualTo("12"));
            Assert.That(new TwoDoubles(1200).ToText(0), Is.EqualTo("1200"));
            Assert.That(new TwoDoubles(0).ToText(3), Is.EqualTo("0"));
            Assert.That(new TwoDoubles(-0.0004).ToText(3), Is.EqualTo("0"), "no minus before a 0");
            Assert.That(new TwoDoubles(0.9996).ToText(3), Is.EqualTo("1"));
            Assert.That(new TwoDoubles(0.05).ToText(3), Is.EqualTo("0.05"));
            Assert.That(new TwoDoubles(1.5e20).ToText(3), Is.EqualTo("150000000000000000000"));
            Assert.That(((TwoDoubles)0.1 + 3e-18).ToText(20), Is.EqualTo("0.10000000000000000855"), "0.1 is not exactly 0.1 for a computer");
            Assert.That(TwoDoubles.TryParse("-1234.5", out TwoDoubles value) && value == -1234.5);
            Assert.That(TwoDoubles.TryParse("1.5E300", out value) && value == 1.5e300);
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    // As if the number had been written down with a pencil: all of its digits are there, not only the first 16.
    [TestCase("-0.7436438870371587047891234567")]
    [TestCase("0.1318259042053119754321")]
    [TestCase("123456789.123456789123456789")]
    [TestCase("0.1")]
    [TestCase("5.")]
    [TestCase(".5")]
    [TestCase("-0.000000000000000000012345678901234567")]
    public void All_digits_are_read(string text)
    {
        Assert.That(TwoDoubles.TryParse(text, out TwoDoubles value), text);
        string plain = text.TrimStart('-');
        string[] parts = plain.Split('.');
        BigInteger digits = BigInteger.Parse($"0{parts[0]}{parts[1]}", CultureInfo.InvariantCulture) * (text[0] == '-' ? -1 : 1);
        AssertClose(value, (digits << 400) / BigInteger.Pow(10, parts[1].Length), Truth.Of(value));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("-")]
    [TestCase(".")]
    [TestCase("1.2.3")]
    [TestCase("1-2")]
    [TestCase("--1")]
    [TestCase("1,5")]
    [TestCase("1 5")]
    [TestCase(" 1")]
    [TestCase("abc")]
    [TestCase("\u0661")]
    [TestCase("NaN")]
    [TestCase("Infinity")]
    [TestCase("1E999")]
    [TestCase("1111111111111111111111111111111111111111111111111111111111111")]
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

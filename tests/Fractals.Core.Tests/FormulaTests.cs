using System.Diagnostics;
using System.Numerics;
using System.Text.RegularExpressions;
using Fractals.Core.Formulas;

namespace Fractals.Core.Tests;

public class FormulaTests
{
    private static Formula Read(string text)
    {
        Reading reading = Formula.Read(text);
        return reading.Formula ?? throw new AssertionException($"{text}: {reading.Mistake}");
    }

    // ---------------------------------------------------------------- what a formula means

    // The text for the graphics card shows what has been understood.
    [TestCase("z^2 + c", "hold(power2(z) + c)")]
    [TestCase("z*z+c", "hold(times(z, z) + c)")]
    [TestCase("2z", "times(vec2(2., 0.), z)")]
    [TestCase("2zc", "times(times(vec2(2., 0.), z), c)")]
    [TestCase("z(z+1)", "times(z, hold(z + vec2(1., 0.)))")]
    [TestCase("(z)(c)", "times(z, c)")]
    [TestCase("c sin(z)", "times(c, complexSin(z))")]
    [TestCase("csin(z)", "times(c, complexSin(z))")]
    [TestCase("absin(z)", "times(times(a, b), complexSin(z))")]
    [TestCase("abs(z)", "complexAbs(z)")]
    [TestCase("abc", "times(times(a, b), c)")]
    [TestCase("eexp(pii)", "times(vec2(2.71828183, 0.), complexExp(times(vec2(3.14159265, 0.), vec2(0., 1.))))")]
    [TestCase("ln(z)", "complexLog(z)")]
    [TestCase("a-b-c", "hold(hold(a - b) - c)")]
    [TestCase("a/b/c", "dividedBy(dividedBy(a, b), c)")]
    [TestCase("a/b*c", "times(dividedBy(a, b), c)")]
    [TestCase("a/2z", "times(dividedBy(a, vec2(2., 0.)), z)")]
    [TestCase("a+b*c", "hold(a + times(b, c))")]
    [TestCase("a*b^2", "times(a, power2(b))")]
    [TestCase("-z^2", "(-power2(z))")]
    [TestCase("(-z)^2", "power2((-z))")]
    [TestCase("-z*c", "times((-z), c)")]
    [TestCase("z--c", "hold(z - (-c))")]
    [TestCase("z*-c", "times(z, (-c))")]
    [TestCase("z^-2", "dividedBy(vec2(1., 0.), power2(z))")]
    [TestCase("z^15", "power15(z)")]
    [TestCase("z^16", "power(z, vec2(16., 0.))")]
    [TestCase("z^0.5", "power(z, vec2(0.5, 0.))")]
    [TestCase("z^c", "power(z, c)")]
    [TestCase("2^3^z", "power(vec2(2., 0.), power(vec2(3., 0.), z))")]
    [TestCase("z^2^3", "power(z, power3(vec2(2., 0.)))")]
    [TestCase("z^2c", "times(power2(z), c)")]
    [TestCase("0,5z", "times(vec2(0.5, 0.), z)")]
    [TestCase(".5z", "times(vec2(0.5, 0.), z)")]
    [TestCase("5.z", "times(vec2(5., 0.), z)")]
    [TestCase("0.00001", "vec2(1E-05, 0.)")]
    [TestCase("1000000", "vec2(1000000., 0.)")]
    [TestCase("0.12345678912345", "vec2(0.123456789, 0.)")]
    public void It_is_read_as_in_every_book(string text, string expected) => Assert.That(Read(text).ForTheCard, Is.EqualTo(expected));

    // A phone writes a capital letter at the beginning, and a copied text has signs that no keyboard has.
    [TestCase("Z^2 + C", "z^2 + c")]
    [TestCase("  z  ", "z")]
    [TestCase("z² + c", "z^2 + c")]
    [TestCase("z¹²", "z^12")]
    [TestCase("z³·c", "z^3*c")]
    [TestCase("2×z ÷ c", "2*z / c")]
    [TestCase("z − c", "z - c")]
    [TestCase("z\u00a0+\u2009c", "z + c")]
    [TestCase("π*z", "pi*z")]
    [TestCase("0,5*z", "0,5*z")]
    public void Unusual_signs_are_understood(string typed, string text)
    {
        Assert.That(Read(typed).Text, Is.EqualTo(text));
        Assert.That(Read(typed), Is.EqualTo(Read(text)));
    }

    [Test]
    public void The_way_it_is_written_does_not_matter()
    {
        Assert.That(Read("2z^2+c"), Is.EqualTo(Read("2 * (z^2) + c")));
        Assert.That(Read("2z^2+c").GetHashCode(), Is.EqualTo(Read("2 * (z^2) + c").GetHashCode()));
        Assert.That(Read("z^2+c"), Is.Not.EqualTo(Read("c+z^2")));
        Assert.That(Read("z+a").Has(Letter.A));
        Assert.That(Read("z+a").Has(Letter.B), Is.False);
        Assert.That(Read("abs(z)").Has(Letter.A), Is.False);
    }

    // ---------------------------------------------------------------- what is wrong

    // The place is where the visitor has to look, counted in what they have typed.
    [TestCase("", MistakeKind.Empty, 0, 0, "")]
    [TestCase("   ", MistakeKind.Empty, 0, 0, "")]
    [TestCase("z +", MistakeKind.NothingAfter, 3, 0, "+")]
    [TestCase("z +  ", MistakeKind.NothingAfter, 3, 0, "+")]
    [TestCase("z^2 + c*", MistakeKind.NothingAfter, 8, 0, "*")]
    [TestCase("z^*2", MistakeKind.NothingAfter, 2, 0, "^")]
    [TestCase("(z + )", MistakeKind.NothingAfter, 4, 0, "+")]
    [TestCase("sin(", MistakeKind.NothingAfter, 4, 0, "(")]
    [TestCase("-", MistakeKind.NothingAfter, 1, 0, "-")]
    [TestCase("*z", MistakeKind.NothingBefore, 0, 1, "*")]
    [TestCase(" ^2", MistakeKind.NothingBefore, 1, 1, "^")]
    [TestCase("²z", MistakeKind.NothingBefore, 0, 1, "^")]
    [TestCase("+z", MistakeKind.NothingBefore, 0, 1, "+")]
    [TestCase("z^2 + c* + b", MistakeKind.NothingAfter, 8, 0, "*")]
    [TestCase("z + sin( )", MistakeKind.NothingBetween, 7, 3, "()")]
    [TestCase("()", MistakeKind.NothingBetween, 0, 2, "()")]
    [TestCase("c*sin(z", MistakeKind.NotClosed, 5, 1, "(")]
    [TestCase("((z)", MistakeKind.NotClosed, 0, 1, "(")]
    [TestCase("(z + (c", MistakeKind.NotClosed, 5, 1, "(")]
    [TestCase("z)", MistakeKind.NotOpened, 1, 1, ")")]
    [TestCase("z²)", MistakeKind.NotOpened, 2, 1, ")")]
    [TestCase(")z", MistakeKind.NotOpened, 0, 1, ")")]
    [TestCase("sin z", MistakeKind.NoBracketAfterFunction, 0, 3, "sin")]
    [TestCase("2sinz", MistakeKind.NoBracketAfterFunction, 1, 3, "sin")]
    [TestCase("z + cosh", MistakeKind.NoBracketAfterFunction, 4, 4, "cosh")]
    [TestCase("sin^2(z)", MistakeKind.NoBracketAfterFunction, 0, 3, "sin")]
    [TestCase("z2", MistakeKind.NoSignBefore, 1, 1, "2")]
    [TestCase("(z 2.5)", MistakeKind.NoSignBefore, 3, 3, "2.5")]
    [TestCase("(z)2", MistakeKind.NoSignBefore, 3, 1, "2")]
    [TestCase("2 3", MistakeKind.NoSignBefore, 2, 1, "3")]
    [TestCase("x^2 + c", MistakeKind.UnknownWord, 0, 1, "x")]
    [TestCase("z^2 + cot(z)", MistakeKind.UnknownWord, 6, 3, "cot")]
    [TestCase("2arg(z)", MistakeKind.UnknownWord, 1, 3, "arg")]
    [TestCase("z + SÍN(z)", MistakeKind.UnknownWord, 4, 1, "s")]
    [TestCase("z = c", MistakeKind.UnknownSign, 2, 1, "=")]
    [TestCase("z + ä", MistakeKind.UnknownSign, 4, 1, "ä")]
    [TestCase("z😀", MistakeKind.UnknownSign, 1, 2, "😀")]
    [TestCase("<script>", MistakeKind.UnknownSign, 0, 1, "<")]
    [TestCase("1.2.3", MistakeKind.NoNumber, 0, 5, "1.2.3")]
    [TestCase("1,5,", MistakeKind.NoNumber, 0, 4, "1,5,")]
    [TestCase("z + .", MistakeKind.NoNumber, 4, 1, ".")]
    [TestCase("1000001z", MistakeKind.NumberTooLarge, 0, 7, "1000001")]
    public void The_first_mistake_is_found_where_it_is(string text, MistakeKind kind, int place, int length, string word)
    {
        Reading reading = Formula.Read(text);
        Assert.That(reading.Formula, Is.Null);
        Assert.That(reading.Mistake, Is.EqualTo(new Mistake(kind, place, length, word)));
    }

    [Test]
    public void There_are_limits()
    {
        Read(new string(' ', 99) + "z");
        AssertMistake(new string('z', 101), MistakeKind.TooLong, 100, 1);
        AssertMistake("z" + new string(' ', 99) + "+z", MistakeKind.TooLong, 100, 2);
        AssertMistake(new string('π', 51), MistakeKind.TooLong, 50, 1);

        Read(new string('z', 41));
        AssertMistake(new string('z', 42), MistakeKind.TooManyOperations, 41, 1);
        Read(new string('-', 40) + "z");
        AssertMistake(new string('-', 41) + "z", MistakeKind.TooManyOperations, 40, 1);
        Read("abs(z)" + string.Concat(Enumerable.Repeat("+re(z)", 13)));

        Read(new string('(', 12) + "z" + new string(')', 12));
        AssertMistake(new string('(', 13) + "z" + new string(')', 13), MistakeKind.TooManyBrackets, 12, 1);
        Read(string.Concat(Enumerable.Repeat("(z)", 30)));

        static void AssertMistake(string text, MistakeKind kind, int place, int length)
        {
            Mistake? mistake = Formula.Read(text).Mistake;
            Assert.That((mistake?.Kind, mistake?.Place, mistake?.Length), Is.EqualTo(((MistakeKind?)kind, (int?)place, (int?)length)), text);
        }
    }

    // Links bring formulas from strangers.
    [Test]
    public void No_text_leads_to_an_error()
    {
        string[] parts =
        [
            "z", "c", "a", "b", "i", "pi", "e", "sin", "cosh", "log", "abs", "(", ")", "(", ")", "+", "-", "*", "/", "^", "²", "2", "0.5", "1,5", " ", ".", "x",
            "<", "&", "\"", "\u0000", "\ud83d", "\ude00", "ß", "É", "\u0301", "١", "½", "١", "∞", "ſ", "K",
        ];
        Random random = new(1);
        HashSet<MistakeKind> found = [];
        int right = 0;
        long start = Stopwatch.GetTimestamp();
        for (int i = 0; i < 100_000; i++)
        {
            int kinds = random.Next(3) == 0 ? parts.Length : 23;
            string text = string.Concat(Enumerable.Range(0, random.Next(1, random.Next(8) == 0 ? 200 : 14)).Select(_ => parts[random.Next(kinds)]));
            Reading reading = Formula.Read(text);
            Assert.That(reading.Formula is null, Is.Not.EqualTo(reading.Mistake is null), text);
            if (reading.Formula is { } formula)
            {
                right++;
                Assert.That(formula.Text.All(sign => char.IsAsciiLetterLower(sign) || char.IsAsciiDigit(sign) || " .,+-*/^()".Contains(sign)), text);
                Assert.That(Read(formula.Text), Is.EqualTo(formula), text);
                AssertOnlyKnownWords(formula.ForTheCard);
                AssertAllowed(formula.Next(new Complex(random.NextDouble(), 1), 2, new Settings(3, -1)), text);
            }
            else
            {
                Mistake mistake = reading.Mistake!;
                found.Add(mistake.Kind);
                Assert.That(mistake.Place, Is.InRange(0, text.Length), text);
                Assert.That(mistake.Place + mistake.Length, Is.InRange(mistake.Place, text.Length), text);
            }
        }

        Assert.That(right, Is.GreaterThan(4000));
        Assert.That(found, Is.SupersetOf(Enum.GetValues<MistakeKind>().Except([MistakeKind.TooManyOperations, MistakeKind.NumberTooLarge, MistakeKind.TooManyBrackets])));
        Assert.That(Stopwatch.GetElapsedTime(start), Is.LessThan(TimeSpan.FromSeconds(30)));
    }

    // Whatever has been typed: this is all that ever reaches the graphics card.
    private static void AssertOnlyKnownWords(string text)
    {
        string[] words =
        [
            .. Enum.GetNames<Function>().Select(name => "complex" + name), .. Enumerable.Range(0, 16).Select(power => $"power{power}"),
            "power", "hold", "times", "dividedBy", "vec2", "z", "c", "a", "b",
        ];
        Assert.That(Regex.Replace(text, @"(?<![a-z0-9])[0-9]+(\.[0-9]*)?(E-?[0-9]+)?", "").Split([' ', ',', '(', ')', '+', '-'], StringSplitOptions.RemoveEmptyEntries).Except(words), Is.Empty, text);
    }

    // ---------------------------------------------------------------- calculating

    [Test]
    public void It_calculates_like_the_library_of_NET()
    {
        Random random = new(3);
        SomeFormulas some = new(random);
        int compared = 0;
        HashSet<string> functions = [];
        for (int i = 0; i < 20_000; i++)
        {
            (string text, SomeFormulas.Value value) = some.Next();
            Complex z = Place(), c = Place(), a = Place(), b = Place();
            double largest = 1;
            Complex expected = value(z, c, a, b, ref largest);
            Complex actual = Read(text).Next(z, c, new Settings(a, b));
            AssertAllowed(actual, text);
            if (!(largest < 1e12))
            {
                continue;
            }

            // Behind sin, a mistake in the last digit of a large number has become as large as that number.
            compared++;
            functions.UnionWith(Regex.Matches(text, "[a-z]+(?=\\()").Select(match => match.Value));
            if (largest < 1e3)
            {
                Assert.That((actual - expected).Magnitude, Is.LessThan(1e-7), $"{text} at z = {z}, c = {c}, a = {a}, b = {b}");
            }
        }

        Assert.That(compared, Is.GreaterThan(10_000));
        Assert.That(functions.Count(name => name is "sin" or "cos" or "tan" or "sinh" or "cosh" or "exp" or "log" or "ln" or "sqrt" or "conj" or "abs" or "re" or "im"), Is.EqualTo(13));

        Complex Place() => new(4 * random.NextDouble() - 2, 4 * random.NextDouble() - 2);
    }

    // z^0.5 and its relatives go over the logarithm.
    [TestCase("z^0.5", 4, 2)]
    [TestCase("z^0.5", -4, 0, 2)]
    [TestCase("z^z", 2, 4)]
    [TestCase("2^z", 3, 8)]
    [TestCase("z^16", 2, 65536)]
    [TestCase("e^(i*pi)", 0, -1)]
    [TestCase("z^0", 0, 1)]
    [TestCase("z^-1", 4, 0.25)]
    [TestCase("i^2", 0, -1)]
    public void Any_power_can_be_calculated(string text, double z, double x, double y = 0)
    {
        Complex actual = Read(text).Next(z, 0, default);
        Assert.That((actual - new Complex(x, y)).Magnitude, Is.LessThan(1e-9), $"{actual}");
    }

    // Everything stays within what the graphics card can write down.
    [Test]
    public void No_number_is_ever_infinite()
    {
        double[] parts = [0, -0.0, 1, -1, 1e-30, -1e-18, 1e-300, 50, -50, 1e7, 1e18, -1e18];
        Complex[] numbers = [.. from x in parts from y in parts select new Complex(x, y)];
        string[] formulas =
        [
            "z*c", "z/c", "z^c", "z+c", "z-c", "z^15", "z^-15", "1/z", "sin(z)", "cos(z)", "tan(z)", "sinh(z)", "cosh(z)", "exp(z)", "log(z)", "sqrt(z)", "conj(z)",
            "abs(z)", "re(z)", "im(z)", "-z", "exp(exp(z))", "tan(z*c)", "z^z^c", "log(z)/sin(c)",
        ];
        foreach (string text in formulas)
        {
            Formula formula = Read(text);
            foreach (Complex z in numbers)
            {
                foreach (Complex c in numbers)
                {
                    AssertAllowed(formula.Next(z, c, default), $"{text} at z = {z}, c = {c}");
                }
            }
        }

        Assert.That(Read("1/z").Next(0, 0, default), Is.EqualTo(new Complex(Held.Largest, 0)));
        Assert.That(Read("z*z").Next(1e18, 0, default), Is.EqualTo(new Complex(Held.Largest, 0)));
    }

    // conj(z) turns the 0 of a real number into −0. Without care, its angle would be half a turn to the other side, and the card knows no such zero.
    [Test]
    public void A_zero_with_a_minus_is_a_zero()
    {
        Assert.That(Read("log(conj(z))").Next(-1, 0, default), Is.EqualTo(new Complex(0, Math.PI)));
        foreach (string text in new[] { "log(z)", "sqrt(z)", "z^0.5", "z^c" })
        {
            Complex difference = Read(text).Next(new Complex(-2, -0.0), 0.3, default) - Read(text).Next(-2, 0.3, default);
            Assert.That(difference.Magnitude, Is.EqualTo(0), text);
        }
    }

    private static void AssertAllowed(Complex number, string message)
    {
        if (!(Math.Abs(number.Real) <= 2 * Held.Largest && Math.Abs(number.Imaginary) <= Held.Largest))
        {
            Assert.Fail($"{message}: {number}");
        }
    }

    // ---------------------------------------------------------------- following a path

    // The first point is c instead of 0, which leaves out one step, and the border is 1000 instead of 2.
    [Test]
    public void The_formula_of_the_Mandelbrot_set_shows_the_Mandelbrot_set()
    {
        Formula formula = Read("z^2 + c");
        double difference = Math.Log2(Math.Log2(Formula.Far)) - 1;
        Random random = new(5);
        int fled = 0;
        for (int i = 0; i < 5000; i++)
        {
            Complex c = new(-2.1 + 2.8 * random.NextDouble(), -1.2 + 2.4 * random.NextDouble());
            double? family = Escape.Smooth(Family.Mandelbrot, 0, c, 400);
            Fled? own = formula.Flee(c, c, default, 400);
            Assert.That(own is null, Is.EqualTo(family is null), $"{c}");
            if (own is { } there)
            {
                fled++;
                Assert.That(there.Smooth, Is.EqualTo(family!.Value + difference).Within(0.02), $"{c}");
                Assert.That(there.Smooth, Is.InRange(there.Steps - 1, there.Steps));
            }
        }

        Assert.That(fled, Is.GreaterThan(2000));
    }

    // Where a path stops right on the border of 1000 and needs another step, while the one beside it has just passed, a line would appear if the
    // decimals did not meet. Behind sin and exp, a path can also turn back so far away, and then nothing can meet.
    [TestCase("z^2 + c")]
    [TestCase("c*sin(z)")]
    [TestCase("c*cos(z)")]
    [TestCase("z^3 + c*sin(z)")]
    [TestCase("sin(z^2) + c")]
    [TestCase("z^2 + c/z^2")]
    [TestCase("exp(z) + c")]
    [TestCase("(z^3 + c)/(z + 1)")]
    [TestCase("3*z + c")]
    public void There_is_no_line_between_two_bands(string text)
    {
        Formula formula = Read(text);
        Random random = new(6);
        int borders = 0;
        for (int i = 0; i < 4000; i++)
        {
            Complex here = Place(), there = here + new Complex(0.02 * random.NextDouble(), 0.02 * random.NextDouble());
            if (At(here) is not { } first || At(there) is not { } second || first.Steps == second.Steps || first.Steps > 12 || second.Steps > 12)
            {
                continue;
            }

            for (int half = 0; half < 60; half++)
            {
                Complex middle = (here + there) / 2;
                if (At(middle) is not { } between)
                {
                    break;
                }

                (here, first, there, second) = between.Steps == first.Steps ? (middle, between, there, second) : (here, first, middle, between);
            }

            (Complex longer, int steps) = first.Steps > second.Steps ? (here, second.Steps) : (there, first.Steps);
            Complex z = Enumerable.Range(0, steps).Aggregate(longer, (z, _) => formula.Next(z, longer, default));
            if (Math.Abs(first.Steps - second.Steps) > 1 || Held.Length(z) < Formula.Far - 1)
            {
                continue;
            }

            borders++;
            Assert.That(second.Smooth, Is.EqualTo(first.Smooth).Within(1e-3), $"{here}: {first} and {second}");
        }

        Assert.That(borders, Is.GreaterThan(10));

        Fled? At(Complex c) => formula.Flee(c, c, default, 100);

        Complex Place() => new(6 * random.NextDouble() - 3, 4 * random.NextDouble() - 2);
    }

    [Test]
    public void A_path_that_stays_is_followed_to_the_end()
    {
        Assert.That(Read("z").Flee(0, 0, default, 100), Is.Null);
        Assert.That(Read("1/z").Flee(2, 0, default, 1000), Is.Null);
        Assert.That(Read("1/z").Flee(0, 0, default, 1000)?.Steps, Is.EqualTo(1));
        Assert.That(Read("2z").Flee(1, 0, default, 1000)?.Steps, Is.EqualTo(10));
        Assert.That(Read("2z").Flee(1, 0, default, 9), Is.Null);
        Assert.That(Read("2z").Flee(1, 0, default, 10)?.Steps, Is.EqualTo(10));
        Assert.That(Read("z").Flee(2000, 0, default, 10), Is.EqualTo(new Fled(0, 0)));
        Assert.That(Read("a*z + b").Next(2, 0, new Settings(3, new Complex(0, 1))), Is.EqualTo(new Complex(6, 1)));
    }
}

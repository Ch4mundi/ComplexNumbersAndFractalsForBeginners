using System.Globalization;
using System.Numerics;

namespace Fractals.Core.Tests;

/// <summary>Any formula that a visitor could write, by lot.</summary>
internal sealed class SomeFormulas(Random random)
{
    /// <summary>What a formula says, calculated with nothing but the functions of .NET.</summary>
    /// <param name="z">The numbers for the letters.</param>
    /// <param name="largest">
    /// Takes part in every step: the largest number on the way. A small difference of two large numbers is not worth much, and beyond a trillion
    /// nothing is compared.
    /// </param>
    public delegate Complex Value(Complex z, Complex c, Complex a, Complex b, ref double largest);

    /// <summary>A formula that is neither too long nor has too many operations or brackets.</summary>
    public (string Text, Value Value) Next()
    {
        while (true)
        {
            (string text, Value value, _) = Some(random.Next(1, 5));
            if (text.Length <= 100 && text.Count(sign => sign == '(') <= 12)
            {
                return (text, value);
            }
        }
    }

    // The last number says how strongly it holds together: 3 a single thing, 2 a power, 1 a product, 0 a sum.
    private (string Text, Value Value, int Strength) Some(int depth)
    {
        if (depth == 0 || random.Next(6) == 0)
        {
            return Single();
        }

        switch (random.Next(8))
        {
            case 0:
                (string of, Value inner, int strength) = Some(depth - 1);
                return ("-" + (strength < 2 ? $"({of})" : of), Checked((_, one, _) => -one, inner, inner), 0);
            case 1 or 2:
                (string argument, Value about, _) = Some(depth - 1);
                (string name, Func<Complex, Complex> function) = Functions[random.Next(Functions.Length)];
                return ($"{name}({argument})", Checked((_, one, _) => function(one), about, about), 3);
            case 3:
                int power = random.Next(0, 5);
                (string bottom, Value ground, int hold) = Some(depth - 1);
                return ($"{(hold < 3 ? $"({bottom})" : bottom)}^{power}", Checked((_, one, _) => Enumerable.Repeat(one, power).Aggregate(Complex.One, (all, next) => all * next), ground, ground), 2);
            case 4:
                (string left, Value first, int firstHold) = Some(depth - 1);
                (string right, Value second, int secondHold) = Some(depth - 1);
                return (
                    $"{(firstHold < 1 ? $"({left})" : left)}{Space()}/{Space()}{(secondHold < 2 ? $"({right})" : right)}",
                    Checked((_, one, other) => other.Magnitude < 1e-6 ? double.NaN : one / other, first, second), 1);
            case 5:
                (left, first, firstHold) = Some(depth - 1);
                (right, second, secondHold) = Some(depth - 1);
                (left, right) = (firstHold < 1 ? $"({left})" : left, secondHold < 2 ? $"({right})" : right);

                // Without a sign, wherever no number follows.
                bool needsSign = char.IsAsciiDigit(right[0]) || random.Next(2) == 0;
                return (needsSign ? $"{left}{Space()}*{Space()}{right}" : $"{left}{Space()}{right}", Checked((_, one, other) => one * other, first, second), 1);
            default:
                (left, first, _) = Some(depth - 1);
                (right, second, secondHold) = Some(depth - 1);
                bool isMinus = random.Next(2) == 0;
                right = secondHold < 1 ? $"({right})" : right;
                return ($"{left}{Space()}{(isMinus ? '-' : '+')}{Space()}{right}", Checked((_, one, other) => isMinus ? one - other : one + other, first, second), 0);
        }
    }

    private static readonly (string Name, Func<Complex, Complex> Function)[] Functions =
    [
        ("sin", Complex.Sin), ("cos", Complex.Cos), ("sinh", Complex.Sinh), ("cosh", Complex.Cosh), ("exp", Complex.Exp),
        ("tan", z => Complex.Cos(z).Magnitude < 1e-6 ? double.NaN : Math.Abs(z.Imaginary) > 15 ? double.NaN : Complex.Tan(z)),
        ("log", z => IsNearCut(z) ? double.NaN : Complex.Log(z)), ("ln", z => IsNearCut(z) ? double.NaN : Complex.Log(z)),
        ("sqrt", z => IsNearCut(z) ? double.NaN : Complex.Sqrt(z)),
        ("conj", Complex.Conjugate), ("abs", z => z.Magnitude), ("re", z => z.Real), ("im", z => z.Imaginary),
    ];

    // On the cut, the last digit decides on which side a number lies.
    private static bool IsNearCut(Complex z) => z.Magnitude < 1e-6 || (z.Real < 0 && Math.Abs(z.Imaginary) < 1e-9 * z.Magnitude);

    private (string Text, Value Value, int Strength) Single()
    {
        double number = random.Next(3) == 0 ? random.Next(0, 20) : Math.Round(random.NextDouble() * 5, random.Next(1, 4));
        string digits = number.ToString(CultureInfo.InvariantCulture).Replace('.', random.Next(2) == 0 ? '.' : ',');
        return random.Next(10) switch
        {
            0 or 1 or 2 => ("z", (Complex z, Complex _, Complex _, Complex _, ref double _) => z, 3),
            3 or 4 => ("c", (Complex _, Complex c, Complex _, Complex _, ref double _) => c, 3),
            5 => ("a", (Complex _, Complex _, Complex a, Complex _, ref double _) => a, 3),
            6 => ("b", (Complex _, Complex _, Complex _, Complex b, ref double _) => b, 3),
            7 => random.Next(3) switch
            {
                0 => ("i", Always(Complex.ImaginaryOne), 3),
                1 => ("pi", Always(Math.PI), 3),
                _ => ("e", Always(Math.E), 3),
            },
            _ => (digits, Always(number), 3),
        };
    }

    private string Space() => random.Next(2) == 0 ? "" : " ";

    private static Value Always(Complex number) => (Complex _, Complex _, Complex _, Complex _, ref double _) => number;

    private static Value Checked(Func<Complex, Complex, Complex, Complex> together, Value first, Value second) =>
        (Complex z, Complex c, Complex a, Complex b, ref double largest) =>
        {
            Complex one = first(z, c, a, b, ref largest), other = ReferenceEquals(first, second) ? one : second(z, c, a, b, ref largest);
            Complex result = together(z, one, other);
            largest = Math.Max(largest, Math.Max(result.Magnitude, Math.Max(one.Magnitude, other.Magnitude)));
            return result;
        };
}

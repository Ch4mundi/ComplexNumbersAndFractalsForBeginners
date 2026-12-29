using System.Numerics;

namespace Fractals.Core.Formulas;

/// <summary>What has become of a text: a formula, or the first mistake in it. One of the two is always null.</summary>
public sealed record Reading(Formula? Formula, Mistake? Mistake);

/// <summary>A path that has fled.</summary>
/// <param name="Steps">After so many steps, it was further away from 0 than <see cref="Formula.Far"/>.</param>
/// <param name="Smooth">The same with decimals, for colours without visible bands. It is at most one step less.</param>
public readonly record struct Fled(int Steps, double Smooth);

/// <summary>The numbers a and b, which the visitor can drag.</summary>
public readonly record struct Settings(Complex A, Complex B);

/// <summary>What becomes of z in each step, as a visitor has written it.</summary>
public sealed class Formula : IEquatable<Formula>
{
    /// <summary>A longer text is not read.</summary>
    public const int LongestText = 100;

    /// <summary>So many signs, functions and products a formula can have. Each of them is work for every step of every pixel.</summary>
    public const int MostOperations = 40;

    /// <summary>So many brackets can lie in each other.</summary>
    public const int MostBrackets = 12;

    /// <summary>A larger number cannot be written.</summary>
    public const double LargestNumber = 1_000_000;

    /// <summary>
    /// A path that is further away from 0 counts as fleeing. For z² + c, 2 would be enough. With sin or exp, many paths go far away and come back.
    /// </summary>
    public const double Far = 1000;

    // Between two places that lie nearly at the same distance, and nothing may be divided by 0.
    private const double SmallestDifference = 1e-9;

    private static Memory? s_last;

    private readonly Step[] _steps; // first the numbers, then what is done with them, so that no brackets are needed
    private readonly int _depth;

    internal Formula(string text, Term root)
    {
        (Text, Root) = (text, root);
        List<Step> steps = [];
        _depth = Put(root, steps, 0);
        _steps = [.. steps];
        ForTheCard = CardText.Of(root);
    }

    private enum Code { Number, Z, C, A, B, Negative, Plus, Minus, Times, DividedBy, Power, WholePower, Function }

    /// <summary>As it was written, but only with characters that a link can have.</summary>
    public string Text { get; }

    /// <summary>The same as a tree.</summary>
    public Term Root { get; }

    /// <summary>The same in the language of the graphics card. It consists only of fixed words and of numbers that C# has written.</summary>
    public string ForTheCard { get; }

    /// <summary>Reads a formula.</summary>
    /// <param name="text">What somebody has typed, or what stands in a link.</param>
    public static Reading Read(string text)
    {
        // The parts of a page ask for the same formula one after the other, in every frame while a ring is dragged.
        Memory? last = s_last;
        if (last?.Text != text)
        {
            s_last = last = new Memory(text, FormulaReader.Read(text));
        }

        return last.Reading;
    }

    /// <summary>The name of a function, as it has to be typed.</summary>
    public static string NameOf(Function function) => function.ToString().ToLowerInvariant();

    /// <summary>The value of a constant.</summary>
    public static Complex ValueOf(Constant constant) => constant switch
    {
        Constant.I => Complex.ImaginaryOne,
        Constant.Pi => Math.PI,
        _ => Math.E,
    };

    /// <summary>True if this letter stands in it.</summary>
    public bool Has(Letter letter) => _steps.Any(step => step.Code == CodeOf(letter));

    /// <summary>The point after z.</summary>
    public Complex Next(Complex z, Complex c, Settings settings) => Next(z, c, settings, stackalloc Complex[_depth]);

    /// <summary>
    /// Follows a path until it has fled. Null if it is still there after the last step.
    /// </summary>
    /// <remarks>
    /// For the decimals, the function <see cref="Height"/> has to say where between the last place inside and the first one outside the border
    /// lies. If the path just reaches the border, the share is 0, and if it has started there, it is 1. So two bands always meet without a line
    /// between them, whatever the formula is. For z² + c, this and <see cref="Escape.Smooth"/> differ by the same amount everywhere.
    /// </remarks>
    /// <param name="start">Where the path begins.</param>
    /// <param name="c">The number c.</param>
    /// <param name="settings">The numbers a and b.</param>
    /// <param name="limit">After so many steps the search ends.</param>
    public Fled? Flee(Complex start, Complex c, Settings settings, int limit)
    {
        Span<Complex> numbers = stackalloc Complex[_depth];
        (Complex z, double before, double distance) = (start, 0, Held.Length(start));
        int steps = 0;
        for (; steps < limit && distance <= Far; steps++)
        {
            z = Next(z, c, settings, numbers);
            (before, distance) = (distance, Held.Length(z));
        }

        if (distance <= Far)
        {
            return null;
        }

        double height = Height(Math.Min(distance, Held.Largest));
        return new Fled(steps, steps == 0 ? 0 : steps - (height - Height(Far)) / Math.Max(height - Height(before), SmallestDifference));
    }

    public bool Equals(Formula? other) => other is not null && other.Root == Root;

    public override bool Equals(object? obj) => Equals(obj as Formula);

    public override int GetHashCode() => Root.GetHashCode();

    public override string ToString() => Text;

    // Squaring a large number adds always the same. At 0 it is 0, and it grows everywhere.
    private static double Height(double distance) => Math.Log(Math.Log(distance * distance + Math.E));

    private static Code CodeOf(Letter letter) => letter switch { Letter.Z => Code.Z, Letter.C => Code.C, Letter.A => Code.A, _ => Code.B };

    /// <summary>Writes down in which order everything is calculated. Returns how many numbers have to be remembered at most.</summary>
    private static int Put(Term term, List<Step> steps, int remembered)
    {
        int depth;
        switch (term)
        {
            case NumberTerm number:
                steps.Add(new Step(Code.Number, number.Value));
                return remembered + 1;
            case ConstantTerm constant:
                steps.Add(new Step(Code.Number, ValueOf(constant.Constant)));
                return remembered + 1;
            case LetterTerm letter:
                steps.Add(new Step(CodeOf(letter.Letter)));
                return remembered + 1;
            case NegativeTerm negative:
                depth = Put(negative.Of, steps, remembered);
                steps.Add(new Step(Code.Negative));
                return depth;
            case CallTerm call:
                depth = Put(call.Of, steps, remembered);
                steps.Add(new Step(Code.Function, Function: call.Function));
                return depth;
            case PairTerm { WholePower: { } power } pair:
                depth = Put(pair.Left, steps, remembered);
                steps.Add(new Step(Code.WholePower, WholePower: power));
                return depth;
            case PairTerm pair:
                depth = Math.Max(Put(pair.Left, steps, remembered), Put(pair.Right, steps, remembered + 1));
                steps.Add(new Step(pair.Operation switch
                {
                    Operation.Plus => Code.Plus,
                    Operation.Minus => Code.Minus,
                    Operation.Times => Code.Times,
                    Operation.DividedBy => Code.DividedBy,
                    _ => Code.Power,
                }));
                return depth;
            default:
                throw new NotSupportedException($"Nobody can calculate {term.GetType().Name}.");
        }
    }

    private Complex Next(Complex z, Complex c, Settings settings, Span<Complex> numbers)
    {
        int last = -1;
        foreach (ref readonly Step step in _steps.AsSpan())
        {
            switch (step.Code)
            {
                case Code.Number: numbers[++last] = step.Number; break;
                case Code.Z: numbers[++last] = z; break;
                case Code.C: numbers[++last] = c; break;
                case Code.A: numbers[++last] = settings.A; break;
                case Code.B: numbers[++last] = settings.B; break;
                case Code.Negative: numbers[last] = -numbers[last]; break;
                case Code.Function: numbers[last] = Call(step.Function, numbers[last]); break;
                case Code.WholePower: numbers[last] = Held.Power(numbers[last], step.WholePower); break;
                case Code.Plus: last--; numbers[last] = Held.Plus(numbers[last], numbers[last + 1]); break;
                case Code.Minus: last--; numbers[last] = Held.Minus(numbers[last], numbers[last + 1]); break;
                case Code.Times: last--; numbers[last] = Held.Times(numbers[last], numbers[last + 1]); break;
                case Code.DividedBy: last--; numbers[last] = Held.DividedBy(numbers[last], numbers[last + 1]); break;
                default: last--; numbers[last] = Held.Power(numbers[last], numbers[last + 1]); break;
            }
        }

        return numbers[0];
    }

    private static Complex Call(Function function, Complex z) => function switch
    {
        Function.Sin => Held.Sin(z),
        Function.Cos => Held.Cos(z),
        Function.Tan => Held.Tan(z),
        Function.Sinh => Held.Sinh(z),
        Function.Cosh => Held.Cosh(z),
        Function.Exp => Held.Exp(z),
        Function.Log => Held.Log(z),
        Function.Sqrt => Held.Sqrt(z),
        Function.Conj => Complex.Conjugate(z),
        Function.Abs => Held.Length(z),
        Function.Re => z.Real,
        _ => z.Imaginary,
    };

    private readonly record struct Step(Code Code, Complex Number = default, Function Function = default, int WholePower = 0);

    private sealed record Memory(string Text, Reading Reading);
}

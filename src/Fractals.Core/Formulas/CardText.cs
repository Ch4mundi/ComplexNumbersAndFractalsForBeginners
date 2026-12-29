using System.Globalization;

namespace Fractals.Core.Formulas;

/// <summary>Writes a formula in the language of the graphics card.</summary>
/// <remarks>
/// The functions stand in js/fractal.js, beside the program that uses them, and are twins of those in <see cref="Held"/>. Every word that is written
/// here is one of those below. Nothing that a visitor has typed is ever copied.
/// </remarks>
internal static class CardText
{
    public static string Of(Term term) => term switch
    {
        NumberTerm number => Number(number.Value, 0),
        ConstantTerm constant => Number(Formula.ValueOf(constant.Constant).Real, Formula.ValueOf(constant.Constant).Imaginary),
        LetterTerm letter => letter.Letter switch { Letter.Z => "z", Letter.C => "c", Letter.A => "a", _ => "b" },
        NegativeTerm negative => $"(-{Of(negative.Of)})",
        CallTerm call => $"{Function(call.Function)}({Of(call.Of)})",
        PairTerm { WholePower: >= 0 and var power } pair => $"power{power.ToString(CultureInfo.InvariantCulture)}({Of(pair.Left)})",
        PairTerm { WholePower: { } power } pair => $"dividedBy({Number(1, 0)}, power{(-power).ToString(CultureInfo.InvariantCulture)}({Of(pair.Left)}))",
        PairTerm pair => pair.Operation switch
        {
            Operation.Plus => $"hold({Of(pair.Left)} + {Of(pair.Right)})",
            Operation.Minus => $"hold({Of(pair.Left)} - {Of(pair.Right)})",
            Operation.Times => $"times({Of(pair.Left)}, {Of(pair.Right)})",
            Operation.DividedBy => $"dividedBy({Of(pair.Left)}, {Of(pair.Right)})",
            _ => $"power({Of(pair.Left)}, {Of(pair.Right)})",
        },
        _ => throw new NotSupportedException($"The graphics card does not know {term.GetType().Name}."),
    };

    // The card has functions with some of these names, but only for real numbers.
    private static string Function(Function function) => $"complex{function}";

    private static string Number(double x, double y) => $"vec2({Part(x)}, {Part(y)})";

    // Nine digits are more than the card has. A number without a point would be a whole one, which cannot be mixed with others.
    private static string Part(double value)
    {
        string text = value.ToString("G9", CultureInfo.InvariantCulture);
        return text.Contains('.') || text.Contains('E') ? text : text + ".";
    }
}

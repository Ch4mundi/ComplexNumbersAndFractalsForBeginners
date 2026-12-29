using System.Net;
using Fractals.Core.Formulas;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Client.Generator;

/// <summary>Writes a formula as in a book, with all signs and brackets, so that the visitor sees how it has been understood.</summary>
/// <remarks>It is made from the tree: letters, names and numbers that C# writes itself. Nothing that somebody has typed is ever copied.</remarks>
public static class FormulaLine
{
    // How strongly a part holds together. A weaker one gets brackets inside a stronger one.
    private const int Sum = 1, Product = 2, Raised = 3, Single = 4;

    private const string Digits = "0.##############################";

    /// <summary>The formula as HTML.</summary>
    public static string Of(Term term, Lang lang) => term switch
    {
        NumberTerm number => WebUtility.HtmlEncode(lang.Format(number.Value, Digits)),
        ConstantTerm { Constant: Constant.Pi } => "π",
        ConstantTerm { Constant: Constant.E } => "<var>e</var>",
        ConstantTerm => "<var>i</var>",
        LetterTerm letter => letter.Letter switch { Letter.Z => "<var>z</var>", Letter.C => "<var>c</var>", Letter.A => "<var>a</var>", _ => "<var>b</var>" },
        NegativeTerm negative => $"−{In(negative.Of, Product, lang)}",
        CallTerm call => $"{Formula.NameOf(call.Function)}({Of(call.Of, lang)})",
        PairTerm { Operation: Operation.Plus } sum => $"{Of(sum.Left, lang)} + {In(sum.Right, Product, lang)}",
        PairTerm { Operation: Operation.Minus } difference => $"{Of(difference.Left, lang)} − {In(difference.Right, Product, lang)}",
        PairTerm { Operation: Operation.Times } product => $"{First(product.Left, lang)}·{In(product.Right, Raised, lang)}",
        PairTerm { Operation: Operation.DividedBy } quotient => $"{First(quotient.Left, lang)}/{In(quotient.Right, Raised, lang)}",
        PairTerm power => $"{In(power.Left, Single, lang)}<sup>{Of(power.Right, lang)}</sup>",
        _ => throw new NotSupportedException($"Nobody can write {term.GetType().Name}."),
    };

    private static string In(Term term, int atLeast, Lang lang) => StrengthOf(term) >= atLeast ? Of(term, lang) : $"({Of(term, lang)})";

    // -z·c needs no brackets. But whoever types 1/2z has to see that this is (1/2)·z.
    private static string First(Term term, Lang lang) =>
        term is NegativeTerm ? Of(term, lang) : term is PairTerm { Operation: Operation.DividedBy } ? $"({Of(term, lang)})" : In(term, Product, lang);

    private static int StrengthOf(Term term) => term switch
    {
        NegativeTerm or PairTerm { Operation: Operation.Plus or Operation.Minus } => Sum,
        PairTerm { Operation: Operation.Power } => Raised,
        PairTerm pair => BeginsWithMinus(pair) ? Sum : Product,
        _ => Single,
    };

    private static bool BeginsWithMinus(Term term) =>
        term is NegativeTerm || (term is PairTerm { Operation: Operation.Times or Operation.DividedBy } pair && BeginsWithMinus(pair.Left));
}

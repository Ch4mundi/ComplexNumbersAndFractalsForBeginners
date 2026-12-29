using Fractals.Core.Formulas;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Client.Generator;

/// <summary>Says what is wrong with a formula, and shows where.</summary>
public static class Mistakes
{
    private const string Letters = "z, c, a, b, i, pi, e";
    private const string Functions = "sin, cos, tan, sinh, cosh, exp, log, sqrt, conj, abs, re";
    private const int LongestWord = 12;

    // So many characters around the mistake fit into one line of the settings.
    private const int Around = 11;

    /// <summary>Everything that can stand in a formula.</summary>
    public static string Possible(Lang lang) => lang.Pick(
        $"You can use {Letters}, numbers, + − * / ^, brackets, and {Functions} and im.",
        $"Möglich sind {Letters}, Zahlen, + − * / ^, Klammern sowie {Functions} und im.");

    /// <summary>What is wrong, and if it is not clear, what to do.</summary>
    public static string Sentence(this Mistake mistake, Lang lang)
    {
        string word = mistake.Word.Length > LongestWord ? mistake.Word[..LongestWord] + "…" : mistake.Word;
        return mistake.Kind switch
        {
            MistakeKind.Empty => lang.Pick("Type a formula, for example z^2 + c.", "Schreib eine Formel, zum Beispiel z^2 + c."),
            MistakeKind.NothingAfter => lang.Pick(
                $"After the {word} a number, a letter or a bracket is missing.",
                $"Nach {(word == "(" ? "der" : "dem")} {word} fehlt eine Zahl, ein Buchstabe oder eine Klammer."),
            MistakeKind.NothingBefore => lang.Pick(
                $"Before the {word} a number, a letter or a bracket is missing.", $"Vor dem {word} fehlt eine Zahl, ein Buchstabe oder eine Klammer."),
            MistakeKind.NothingBetween => lang.Pick("There is nothing between these brackets.", "Zwischen diesen Klammern steht nichts."),
            MistakeKind.NotClosed => lang.Pick("This bracket is never closed. A ) is missing.", "Diese Klammer geht nie wieder zu. Es fehlt eine )."),
            MistakeKind.NotOpened => lang.Pick("This bracket closes, but none is open.", "Diese Klammer geht zu, aber vorher geht keine auf."),
            MistakeKind.NoBracketAfterFunction => lang.Pick($"After {word} there has to be a bracket: {word}(z).", $"Nach {word} muss eine Klammer kommen: {word}(z)."),
            MistakeKind.NoSignBefore => lang.Pick(
                $"Before the {word} a sign is missing. Write ^{word} for a power, and *{word} for a product.",
                $"Vor der {word} fehlt ein Zeichen. Schreib ^{word} für eine Potenz und *{word} für ein Produkt."),
            MistakeKind.UnknownWord when mistake.Word.Length == 1 => lang.Pick(
                $"The letter {word} means nothing here. You can use {Letters}.", $"Der Buchstabe {word} bedeutet hier nichts. Möglich sind {Letters}."),
            MistakeKind.UnknownWord => lang.Pick(
                $"“{word}” means nothing here. You can use {Functions} and im.", $"„{word}“ bedeutet hier nichts. Möglich sind {Functions} und im."),
            MistakeKind.UnknownSign => lang.Pick(
                $"The sign {word} means nothing here. You can use + − * / ^ and brackets.", $"Das Zeichen {word} bedeutet hier nichts. Möglich sind + − * / ^ und Klammern."),
            MistakeKind.NoNumber => lang.Pick($"{word} is not a number.", $"{word} ist keine Zahl."),
            MistakeKind.NumberTooLarge => lang.Pick(
                $"This number is too large. {lang.Count((long)Formula.LargestNumber)} is the limit.",
                $"Diese Zahl ist zu groß. Möglich ist höchstens {lang.Count((long)Formula.LargestNumber)}."),
            MistakeKind.TooLong => lang.Pick(
                $"This formula is too long. {Formula.LongestText} characters are the limit.",
                $"Diese Formel ist zu lang. Möglich sind höchstens {Formula.LongestText} Zeichen."),
            MistakeKind.TooManyOperations => lang.Pick(
                $"This formula has too many operations. {Formula.MostOperations} are the limit.",
                $"Diese Formel hat zu viele Rechenschritte. Möglich sind höchstens {Formula.MostOperations}."),
            MistakeKind.TooManyBrackets => lang.Pick(
                $"Too many brackets lie inside each other. {Formula.MostBrackets} are the limit.",
                $"Hier stecken zu viele Klammern ineinander. Möglich sind höchstens {Formula.MostBrackets}."),
            _ => throw new ArgumentOutOfRangeException(nameof(mistake), mistake.Kind, "There is no sentence for this yet."),
        };
    }

    /// <summary>The text around the mistake, cut into three parts. The one in the middle is empty if something is missing there.</summary>
    /// <param name="text">What the visitor has typed.</param>
    /// <param name="mistake">What is wrong with it.</param>
    public static (string Before, string Marked, string After) Cut(string text, Mistake mistake)
    {
        int end = mistake.Place + mistake.Length;
        string marked = text[mistake.Place..end];
        return (
            mistake.Place > Around ? "…" + text[Whole(mistake.Place - Around + 1)..mistake.Place] : text[..mistake.Place],
            marked.Length > LongestWord ? marked[..Whole(LongestWord, marked)] + "…" : marked,
            text.Length - end > Around ? text[end..Whole(end + Around - 1)] + "…" : text[end..]);

        // Never in the middle of a sign that consists of two characters.
        int Whole(int place, string? of = null) => char.IsLowSurrogate((of ?? text)[place]) ? place + 1 : place;
    }
}

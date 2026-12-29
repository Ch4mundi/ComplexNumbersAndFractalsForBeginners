namespace Fractals.Core.Formulas;

/// <summary>What can be wrong with a formula.</summary>
public enum MistakeKind
{
    /// <summary>There is nothing.</summary>
    Empty,

    /// <summary>After this sign or bracket, something to calculate with is missing.</summary>
    NothingAfter,

    /// <summary>The formula begins with a sign that needs something before it.</summary>
    NothingBefore,

    /// <summary>( and ) with nothing between them.</summary>
    NothingBetween,

    /// <summary>A bracket is never closed.</summary>
    NotClosed,

    /// <summary>A bracket is closed that has never been opened.</summary>
    NotOpened,

    /// <summary>The name of a function without a bracket after it.</summary>
    NoBracketAfterFunction,

    /// <summary>A number stands directly behind something else. z2 could mean z² or 2z.</summary>
    NoSignBefore,

    /// <summary>A word or a letter that has no meaning here.</summary>
    UnknownWord,

    /// <summary>A sign that has no meaning here.</summary>
    UnknownSign,

    /// <summary>Digits with two points, or a point without digits.</summary>
    NoNumber,

    /// <summary>A number beyond <see cref="Formula.LargestNumber"/>.</summary>
    NumberTooLarge,

    /// <summary>More than <see cref="Formula.LongestText"/> characters.</summary>
    TooLong,

    /// <summary>More than <see cref="Formula.MostOperations"/> operations.</summary>
    TooManyOperations,

    /// <summary>More than <see cref="Formula.MostBrackets"/> brackets in each other.</summary>
    TooManyBrackets,
}

/// <summary>Why a formula cannot be read.</summary>
/// <param name="Kind">What is wrong.</param>
/// <param name="Place">Where, counted in characters of the text as it was written.</param>
/// <param name="Length">How many characters it concerns. 0 if something is missing at this place.</param>
/// <param name="Word">These characters, or for <see cref="MistakeKind.NothingAfter"/> the ones before them.</param>
public sealed record Mistake(MistakeKind Kind, int Place, int Length, string Word);

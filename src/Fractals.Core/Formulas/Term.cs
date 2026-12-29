namespace Fractals.Core.Formulas;

/// <summary>A letter in a formula that stands for a number which changes.</summary>
public enum Letter
{
    /// <summary>The point where the path is.</summary>
    Z,

    /// <summary>The number c of the picture.</summary>
    C,

    /// <summary>A number that the visitor can drag.</summary>
    A,

    /// <summary>Another one.</summary>
    B,
}

/// <summary>A number that is always the same and has a name.</summary>
public enum Constant
{
    /// <summary>The number whose square is -1.</summary>
    I,

    /// <summary>Half a turn on a circle with the radius 1.</summary>
    Pi,

    /// <summary>The base of exp and log.</summary>
    E,
}

/// <summary>What can be done with two numbers.</summary>
public enum Operation
{
    Plus,
    Minus,
    Times,
    DividedBy,
    Power,
}

/// <summary>What can be done with one number.</summary>
public enum Function
{
    Sin,
    Cos,
    Tan,
    Sinh,
    Cosh,
    Exp,
    Log,
    Sqrt,

    /// <summary>Mirrors at the horizontal axis.</summary>
    Conj,

    /// <summary>The length.</summary>
    Abs,

    /// <summary>The first part.</summary>
    Re,

    /// <summary>The second part, without i.</summary>
    Im,
}

/// <summary>A formula as a tree. Two terms are equal if they calculate the same in the same order, however they were written.</summary>
public abstract record Term;

/// <summary>A number that has been written with digits.</summary>
public sealed record NumberTerm(double Value) : Term;

/// <summary>i, pi or e.</summary>
public sealed record ConstantTerm(Constant Constant) : Term;

/// <summary>z, c, a or b.</summary>
public sealed record LetterTerm(Letter Letter) : Term;

/// <summary>Something with a minus before it.</summary>
public sealed record NegativeTerm(Term Of) : Term;

/// <summary>Two terms with a sign between them.</summary>
public sealed record PairTerm(Operation Operation, Term Left, Term Right) : Term
{
    /// <summary>A power up to this one is multiplied out. All others need a logarithm, and have a cut where its angle jumps.</summary>
    public const int HighestWholePower = 15;

    /// <summary>The exponent, if this is a power that can be multiplied out. Otherwise null.</summary>
    public int? WholePower => (Operation, Right) switch
    {
        (Operation.Power, NumberTerm number) => Whole(number.Value),
        (Operation.Power, NegativeTerm { Of: NumberTerm number }) => -Whole(number.Value),
        _ => null,
    };

    private static int? Whole(double value) => value <= HighestWholePower && value == Math.Floor(value) ? (int)value : null;
}

/// <summary>A function and what stands in its brackets.</summary>
public sealed record CallTerm(Function Function, Term Of) : Term;

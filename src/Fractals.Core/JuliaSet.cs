using System.Numerics;

namespace Fractals.Core;

/// <summary>What can be said about a Julia picture before it is drawn.</summary>
/// <remarks>
/// For z² + c and all other powers, the one orbit that begins at 0 decides (Fatou and Julia). If it stays, the picture is
/// in one piece. If it flees, the picture is dust: the starts that stay are single points, so scattered that no pixel ever shows one.
/// </remarks>
public static class JuliaSet
{
    /// <summary>
    /// So long the orbit of 0 is followed. Of all c with two decimals, the slowest one that flees, -1.36 + 0.03i, takes 20,266 steps.
    /// </summary>
    public const int Patience = 25_000;

    /// <summary>After how many steps the orbit of 0 is further away than 2, or null if it stays.</summary>
    /// <remarks>Up to about 280 steps the number is exact. After that, rounding can change it, but not whether there is one.</remarks>
    public static int? StepsUntilZeroFlees(Family family, Complex c) =>
        Escape.Count(family, Complex.Zero, c, Patience) is var steps and < Patience ? steps : null;

    /// <summary>True if every start that can be seen in the picture flees, even if it takes longer than anybody can wait.</summary>
    public static bool IsDust(Family family, Complex c) =>
        family.Fold == Fold.None && StepsUntilZeroFlees(family, c) is not null; // with a fold, there are more points than 0 that decide
}

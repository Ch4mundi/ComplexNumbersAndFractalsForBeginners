using System.Numerics;

namespace Fractals.Core;

/// <summary>One arrow of a plant that <see cref="Branches"/> has grown.</summary>
/// <param name="Start">Where it begins.</param>
/// <param name="Direction">Where it points and how long it is.</param>
/// <param name="Round">0 for the first arrow, 1 for those at its tip, and so on.</param>
/// <param name="Factor">Which of the factors has made it from the arrow before, counted from 0. The first arrow has -1.</param>
public readonly record struct Arrow(Complex Start, Complex Direction, int Round, int Factor)
{
    /// <summary>Where it ends, and where the next ones begin.</summary>
    public Complex Tip => Start + Direction;
}

/// <summary>
/// Grows a plant out of one arrow: at the tip of every arrow stand smaller copies of it, one for each factor. Multiplying by the
/// factor turns and shrinks the arrow.
/// </summary>
public static class Branches
{
    /// <summary>All arrows, round by round, beginning with the first one.</summary>
    /// <param name="first">The first arrow. It begins at 0.</param>
    /// <param name="factors">What every arrow is multiplied by to get those at its tip. All of them must be shorter than 1.</param>
    /// <param name="shortest">Arrows shorter than this are left out, and with them everything that would grow on them.</param>
    public static List<Arrow> Grow(Complex first, IReadOnlyList<Complex> factors, double shortest)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(shortest);
        if (factors.Any(factor => !(factor.Magnitude < 1)))
        {
            throw new ArgumentException("With a factor that does not shrink, the plant would never end.", nameof(factors));
        }

        List<Arrow> arrows = [new Arrow(0, first, 0, -1)];
        for (int i = 0; i < arrows.Count; i++)
        {
            Arrow arrow = arrows[i];
            for (int factor = 0; factor < factors.Count; factor++)
            {
                Complex direction = arrow.Direction * factors[factor];
                if (direction.Magnitude >= shortest)
                {
                    arrows.Add(new Arrow(arrow.Tip, direction, arrow.Round + 1, factor));
                }
            }
        }

        return arrows;
    }
}

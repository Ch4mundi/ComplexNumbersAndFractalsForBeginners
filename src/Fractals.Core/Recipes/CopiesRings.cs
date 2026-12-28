using System.Numerics;

namespace Fractals.Core.Recipes;

/// <summary>The rings with which the visitor changes a picture of copies: where they are, and where they may go.</summary>
public static class CopiesRings
{
    // Two rounding errors are as good as none.
    private const double Unseen = 1e-12;

    /// <summary>The places of the rings. The fern has none: the number that bends it does not lie anywhere in the picture.</summary>
    public static IReadOnlyList<Complex> Rings(this CopiesMotif motif) => motif.Pattern switch
    {
        Pattern.Fern => [],
        Pattern.Tree => [.. motif.Numbers.Select(EndOfBranch)],
        _ => motif.Numbers,
    };

    /// <summary>The same picture with a ring at another place.</summary>
    /// <param name="motif">The picture before.</param>
    /// <param name="ring">The number of the ring, beginning with 0.</param>
    /// <param name="place">A place that is <see cref="Allowed"/>.</param>
    public static CopiesMotif WithRing(this CopiesMotif motif, int ring, Complex place) =>
        motif with { Numbers = [.. motif.Numbers.Select((number, i) => i == ring ? NumberAt(motif.Pattern, place) : number)] };

    /// <summary>
    /// The nearest place to which the ring may go. Beyond it, the copies would be too large: there would be more and more of them on top of each other,
    /// and no end.
    /// </summary>
    /// <param name="motif">The picture.</param>
    /// <param name="ring">The number of the ring, beginning with 0.</param>
    /// <param name="place">Where the visitor would like to have it.</param>
    public static Complex Allowed(this CopiesMotif motif, int ring, Complex place)
    {
        (Complex Middle, double Radius)[] circles = CirclesFor(motif, ring);

        // Where all circles overlap. Going into one after the other leads there, because each is round.
        for (int round = 0; round < 50 && circles.Any(circle => IsOutside(circle, place)); round++)
        {
            foreach ((Complex middle, double radius) in circles)
            {
                double distance = (place - middle).Magnitude;
                place = distance > radius ? middle + radius * (1 - Unseen) / distance * (place - middle) : place;
            }
        }

        return place;
    }

    /// <summary>True if the ring may go exactly there.</summary>
    public static bool Allows(this CopiesMotif motif, int ring, Complex place) => !CirclesFor(motif, ring).Any(circle => IsOutside(circle, place));

    /// <summary>Where the ring is as long as nobody has moved it.</summary>
    public static Complex UsualRing(Pattern pattern, int ring) => new CopiesMotif(pattern).Rings()[ring];

    private static bool IsOutside((Complex Middle, double Radius) circle, Complex place) => (place - circle.Middle).Magnitude > circle.Radius * (1 + Unseen);

    private static (Complex Middle, double Radius)[] CirclesFor(CopiesMotif motif, int ring)
    {
        const double Longest = CopiesMotif.LongestCopy;
        switch (motif.Pattern)
        {
            case Pattern.Dragon:
                // Around the line from 0 to 1, and not too close to its ends.
                return [(0.5, 0.5), (0, Longest), (1, Longest)];
            case Pattern.Snowflake:
                // The two outer copies are a third as long as the line. This is what is left for the other two, whose lines begin at 1/3 and 2/3.
                return [(0.5, Math.Sqrt(13) / 6)];
            case Pattern.Triangle:
                return [(0, CopiesMotif.FarthestCorner)];
            case Pattern.Tree:
                double other = motif.Numbers[1 - ring].Magnitude;
                return [(CopiesMotif.Trunk, Math.Min(Longest, Math.Sqrt(Math.Max(0, 1 - other * other))))];
            default:
                return [];
        }
    }

    // A branch begins at the tip of the trunk. Its number has turned and shrunk the trunk.
    private static Complex EndOfBranch(Complex number) => CopiesMotif.Trunk + number * CopiesMotif.Trunk;

    // Without a trace of rounding: 0.3 and not 0.30000000000000004.
    private static Complex NumberAt(Pattern pattern, Complex place) => pattern == Pattern.Tree
        ? new Complex(Math.Round(place.Imaginary - 1, 14) + 0.0, Math.Round(-place.Real, 14) + 0.0)
        : place;
}

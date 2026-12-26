using System.Numerics;

namespace Fractals.Core;

/// <summary>
/// A point that jumps by lot: each time one of a few copies is drawn, and the point goes to the place that it has in this copy. The
/// places where it lands make the same picture as copies of copies of copies.
/// </summary>
/// <remarks>
/// The lots are drawn once and kept. If the copies or the start change afterwards, the point follows the same lots on another way.
/// So the picture bends, and does not flicker as it would with new lots in every frame.
/// </remarks>
public sealed class Jumps
{
    private readonly byte[] _lots;

    /// <summary>Draws the lots.</summary>
    /// <param name="count">How many jumps are possible.</param>
    /// <param name="weights">For each copy how often it is drawn compared with the others.</param>
    /// <param name="random">Where the chance comes from.</param>
    public Jumps(int count, IReadOnlyList<double> weights, Random random)
    {
        double sum = weights.Sum();
        _lots = new byte[count];
        for (int i = 0; i < count; i++)
        {
            double lot = random.NextDouble() * sum;
            int copy = 0;
            while (copy < weights.Count - 1 && lot >= weights[copy])
            {
                lot -= weights[copy++];
            }

            _lots[i] = (byte)copy;
        }
    }

    /// <summary>For each jump the number of the copy into which it leads.</summary>
    public IReadOnlyList<byte> Lots => _lots;

    /// <summary>The same as <see cref="Lots"/>, for many of them at once.</summary>
    public Span<byte> FirstLots(int count) => _lots.AsSpan(0, count);

    /// <summary>Jumps.</summary>
    /// <param name="copies">The copies, in the order of the weights.</param>
    /// <param name="start">Where the point is before the first jump.</param>
    /// <param name="places">Gets the places where it lands. There can be fewer than there are lots.</param>
    public void Follow(IReadOnlyList<Copy> copies, Complex start, Span<Complex> places)
    {
        Copy[] all = [.. copies];
        Complex place = start;
        for (int i = 0; i < places.Length; i++)
        {
            place = all[_lots[i]].Of(place);
            places[i] = place;
        }
    }
}

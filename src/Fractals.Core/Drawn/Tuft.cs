using System.Numerics;
using Fractals.Core.Recipes;

namespace Fractals.Core.Drawn;

/// <summary>
/// The copies of a picture, prepared for drawing: a circle that nothing leaves, and the places of the copies in the copies, down to a certain size.
/// </summary>
/// <remarks>
/// Every copy in a picture contains the same places again, only turned, shrunk and moved. So a small one is drawn by putting this list into it, and
/// that is many times faster than making its copies one by one.
/// </remarks>
public sealed class Tuft
{
    /// <summary>So many times smaller than the whole are the copies whose places are in the list.</summary>
    public const double Fineness = 24;

    // So many times smaller than the trunk is a branch when the tone is less by 1. That is after about 18 steps.
    private const double SmallestOfTree = 2300;

    private readonly List<double> _x = [], _y = [], _along = [];

    /// <summary>Prepares the copies of a motif.</summary>
    public Tuft(CopiesMotif motif)
    {
        Piece[] pieces = PiecesOf(motif);
        Complex[] shape = motif.Outline();

        // The middle of all copies. A circle around it that contains all its copies contains the copies of the copies, too.
        Complex middle = 0;
        for (int i = 0; i < 60; i++)
        {
            middle = pieces.Aggregate(Complex.Zero, (sum, piece) => sum + piece.Of(middle)) / pieces.Length;
        }

        double safe = Math.Max(shape.Max(place => (place - middle).Magnitude), pieces.Max(piece => (piece.Of(middle) - middle).Magnitude / (1 - piece.Size)));

        // This circle is much too large, so it is laid around the small copies instead, and around everything that is drawn on the way to them.
        List<Piece> small = [], larger = [];
        List<(Complex From, Complex To, double Tone, double Range)> lines = [];
        List<Complex> places = [];
        Stack<Piece> open = new([Piece.Whole]);
        while (open.TryPop(out Piece piece))
        {
            places.AddRange(shape.Select(piece.Of));
            if (piece.Size * Fineness <= 1)
            {
                small.Add(piece);
                Depth = Math.Max(Depth, piece.Depth);
                continue;
            }

            larger.Add(piece);
            foreach (Piece copy in pieces)
            {
                Piece inner = piece.With(copy);
                if (copy.IsFlat)
                {
                    lines.Add((piece.Of(0), piece.Of(Patterns.Shoot), inner.Tone, inner.Range));
                }
                else
                {
                    open.Push(inner);
                }
            }
        }

        (double Left, double Right) x = (small.Min(piece => Reach(piece).Left), small.Max(piece => Reach(piece).Right));
        (double Bottom, double Top) y = (small.Min(piece => Reach(piece).Bottom), small.Max(piece => Reach(piece).Top));
        Middle = new Complex((x.Left + x.Right) / 2, (y.Bottom + y.Top) / 2);
        places.AddRange(lines.SelectMany(line => new[] { line.From, line.To }));
        Radius = Math.Max(places.Max(place => (place - Middle).Magnitude), small.Max(piece => (piece.Of(middle) - Middle).Magnitude + piece.Size * safe));
        Pieces = pieces;
        if (motif.Pattern == Pattern.Tree)
        {
            lines.AddRange(larger.Select(piece => (piece.Of(0), piece.Of(CopiesMotif.Trunk), piece.Tone, 0.0)));
        }

        foreach (Piece piece in small)
        {
            Add(piece.Of(Middle), piece.Tone + (motif.Pattern == Pattern.Tree ? 0 : piece.Range / 2));
        }

        // Dots so close together that they become lines.
        foreach ((Complex from, Complex to, double tone, double range) in lines)
        {
            int dots = (int)Math.Ceiling((to - from).Magnitude * Fineness / Radius) + 1;
            for (int i = 0; i < dots; i++)
            {
                Add(from + (double)i / dots * (to - from), tone + range * i / dots);
            }
        }

        void Add(Complex place, double tone)
        {
            _x.Add(place.Real);
            _y.Add(place.Imaginary);
            _along.Add(tone);
        }

        (double Left, double Right, double Bottom, double Top) Reach(Piece piece)
        {
            (Complex place, double far) = (piece.Of(middle), piece.Size * safe);
            return (place.Real - far, place.Real + far, place.Imaginary - far, place.Imaginary + far);
        }
    }

    /// <summary>What takes the place of every copy.</summary>
    public IReadOnlyList<Piece> Pieces { get; }

    /// <summary>The middle of the circle around the picture after any number of steps.</summary>
    public Complex Middle { get; }

    /// <summary>The radius of this circle.</summary>
    public double Radius { get; }

    /// <summary>After so many steps at most, copies are as small as those in the list.</summary>
    public int Depth { get; }

    /// <summary>Where the small copies are, to the right.</summary>
    public double[] X => field ??= [.. _x];

    /// <summary>Where the small copies are, upwards.</summary>
    public double[] Y => field ??= [.. _y];

    /// <summary>Their tones, if that of the whole is 0 at the beginning of the way through it and 1 at the end.</summary>
    public double[] Along => field ??= [.. _along];

    private static Piece[] PiecesOf(CopiesMotif motif)
    {
        IReadOnlyList<Copy> copies = motif.Copies();
        if (motif.Pattern == Pattern.Tree)
        {
            // There is no way through a tree. Its tone gets less with every step from the trunk to the tips.
            return [.. copies.Select(copy => new Piece(copy.Turn, copy.Mirrored, copy.Shift, Math.Log(copy.Turn.Magnitude) / Math.Log(SmallestOfTree), 1, 1))];
        }

        double share = 1.0 / copies.Count;
        return
        [
            .. copies.Select((copy, i) => motif.IsBackwards(i)
                ? new Piece(copy.Turn, copy.Mirrored, copy.Shift, (i + 1) * share, -share, 1)
                : new Piece(copy.Turn, copy.Mirrored, copy.Shift, i * share, share, 1)),
        ];
    }
}

/// <summary>A copy somewhere in the picture.</summary>
/// <param name="Turn">See <see cref="Copy"/>.</param>
/// <param name="Mirrored">See <see cref="Copy"/>.</param>
/// <param name="Shift">See <see cref="Copy"/>.</param>
/// <param name="Tone">What decides about its colour, where the way through the picture enters it. For the whole picture, this is 0.</param>
/// <param name="Range">By so much the tone changes until the way leaves it. For the whole picture, this is 1.</param>
/// <param name="Depth">After so many steps it has been made.</param>
public readonly record struct Piece(Complex Turn, Complex Mirrored, Complex Shift, double Tone, double Range, int Depth)
{
    /// <summary>The whole picture.</summary>
    public static Piece Whole { get; } = new(1, 0, 0, 0, 1, 0);

    /// <summary>At most so much of a length is left in the copy.</summary>
    public double Size => Turn.Magnitude + Mirrored.Magnitude;

    /// <summary>
    /// True if everything has been squashed to a line. Only the fern has such a copy, the lowest piece of its stem. Countless copies of the copies in it
    /// would lie on top of each other.
    /// </summary>
    public bool IsFlat => Mirrored != 0 && Math.Abs(Turn.Magnitude - Mirrored.Magnitude) < 1e-12;

    /// <summary>Where a place of the picture lies in the copy.</summary>
    public Complex Of(Complex place) => Turn * place + Mirrored * Complex.Conjugate(place) + Shift;

    /// <summary>A copy in this copy.</summary>
    public Piece With(Piece copy) => new(
        Turn * copy.Turn + Mirrored * Complex.Conjugate(copy.Mirrored),
        Turn * copy.Mirrored + Mirrored * Complex.Conjugate(copy.Turn),
        Of(copy.Shift), Tone + Range * copy.Tone, Range * copy.Range, Depth + copy.Depth);
}

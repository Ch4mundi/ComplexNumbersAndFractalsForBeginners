using System.Numerics;
using Fractals.Web.Client.Interop;

namespace Fractals.Web.Client.Demos;

/// <summary>What the visitor has found while dragging c: loops with 1 to 8 stops, and all places that stay.</summary>
public sealed class Finds
{
    /// <summary>The loops to collect have 1 to this many stops. Each of them belongs to at least 45 places that the ring can reach.</summary>
    public const int Most = 8;

    /// <summary>The colours of the dots: for one stop, two stops, three stops, and more.</summary>
    public static readonly IReadOnlyList<Colour> Colours = [Colour.Arrow1, Colour.Arrow2, Colour.Arrow3, Colour.Chalk];

    /// <summary>A place for each number of stops, for visitors who would like to be shown one.</summary>
    public static readonly IReadOnlyList<Complex> Examples =
        [0, -1, new(-0.12, 0.74), new(0.28, 0.53), new(-0.5, 0.56), new(-0.11, 0.86), new(0.12, 0.61), new(-0.36, 0.62)];

    private readonly Dictionary<int, Complex> _first = [];
    private readonly HashSet<Complex> _tried = [];
    private readonly List<Complex> _places = [];
    private readonly List<byte> _kinds = [];

    /// <summary>All values of c so far whose path ends in a loop or at rest.</summary>
    public Complex[] Places => [.. _places];

    /// <summary>For each of them the number of its colour.</summary>
    public byte[] Kinds => [.. _kinds];

    /// <summary>Where the number of stops was found first. Null if it has not been found yet.</summary>
    public Complex? FirstWith(int stops) => _first.TryGetValue(stops, out Complex c) ? c : null;

    /// <summary>The smallest number of stops that is still missing. Null if all have been found.</summary>
    public int? Missing => Enumerable.Range(1, Most).Cast<int?>().FirstOrDefault(stops => FirstWith(stops!.Value) is null);

    /// <summary>The number of the colour for so many stops.</summary>
    public static byte KindOf(int stops) => (byte)(Math.Min(stops, Colours.Count) - 1);

    /// <summary>Remembers a place, if its path stays in a loop.</summary>
    public void Add(Journey journey)
    {
        int stops = journey.Loop.Length;
        if (stops > 0 && _tried.Add(journey.C))
        {
            _places.Add(journey.C);
            _kinds.Add(KindOf(stops));
            _first.TryAdd(stops, journey.C);
        }
    }
}

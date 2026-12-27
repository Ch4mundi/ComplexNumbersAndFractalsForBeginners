using System.Numerics;
using Fractals.Core;
using Fractals.Web.Client.Interop;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Client.Demos;

/// <summary>Two points that begin side by side and follow the same rule (<see cref="TwinsDemo"/>).</summary>
public sealed class Twins
{
    /// <summary>After so many jumps of each, the picture can be recognised.</summary>
    public const int Most = 20_000;

    /// <summary>So far they are apart at the beginning.</summary>
    public const double Apart = 0.001;

    private readonly Complex[] _places = new Complex[2 * (Most + 1)];
    private readonly byte[] _kinds = new byte[2 * (Most + 1)];

    /// <summary>Lets both jump.</summary>
    /// <param name="start">Where the first one begins. The second one begins a thousandth further to the right.</param>
    public Twins(Complex start)
    {
        Complex[] first = Rule.Places(start, Most + 1), second = Rule.Places(start + Apart, Most + 1);
        for (int i = 0; i <= Most; i++)
        {
            (_places[2 * i], _places[2 * i + 1], _kinds[2 * i + 1]) = (first[i], second[i], 1);
        }
    }

    /// <summary>The rule that both follow.</summary>
    public static Attractor Rule { get; } = Clouds.Examples[1].Attractor;

    /// <summary>The part of the plane that is shown.</summary>
    public static Area Frame { get; } = new(-3.1, -1.7, 3.1, 1.7);

    /// <summary>Where the ring may go.</summary>
    public static Track TrackOfTheStart { get; } = Track.Free(0.01, new Area(-2.9, -1.4, 2.9, 1.4));

    /// <summary>Where the first point is after so many jumps.</summary>
    public Complex First(int jumps) => _places[2 * jumps];

    /// <summary>Where the second point is.</summary>
    public Complex Second(int jumps) => _places[2 * jumps + 1];

    /// <summary>How far they are apart.</summary>
    public double Distance(int jumps) => (Second(jumps) - First(jumps)).Magnitude;

    /// <summary>All places up to a jump, by turns of the first and of the second point.</summary>
    public Span<Complex> PlacesUntil(int jumps) => _places.AsSpan(0, 2 * (jumps + 1));

    /// <summary>For each of these places 0 for the first and 1 for the second point.</summary>
    public Span<byte> KindsUntil(int jumps) => _kinds.AsSpan(0, 2 * (jumps + 1));

    /// <summary>What the visitor sees.</summary>
    public string Sentence(Lang lang, int jumps) => jumps switch
    {
        0 => lang.Pick("The yellow and the blue point are only a thousandth apart. One hides the other.",
            "Der gelbe und der blaue Punkt liegen nur ein Tausendstel auseinander. Einer verdeckt den anderen."),
        1 => lang.Pick($"After one jump, they are {lang.Rough(Distance(jumps))} apart.", $"Nach einem Sprung liegen sie {lang.Rough(Distance(jumps))} auseinander."),
        Most => lang.Pick("Each has jumped 20,000 times, and both have painted the same picture.",
            "Jeder ist 20.000-mal gesprungen, und beide haben dasselbe Bild gemalt."),
        _ => lang.Pick($"After {lang.Count(jumps)} jumps, they are {lang.Rough(Distance(jumps))} apart.",
            $"Nach {lang.Count(jumps)} Sprüngen liegen sie {lang.Rough(Distance(jumps))} auseinander."),
    };
}

using System.Numerics;
using Fractals.Core;
using Fractals.Web.Client.Interop;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Client.Demos;

/// <summary>The three corners of the experiment "A point that jumps", and what it says.</summary>
public static class Corners
{
    /// <summary>After so many jumps, there is a dot nearly everywhere in the triangle.</summary>
    public const int Most = 20_000;

    /// <summary>A on the left, B at the top, C on the right. All sides have the length 2.</summary>
    public static IReadOnlyList<Complex> All { get; } = [-1, new(0, Math.Sqrt(3)), 1];

    /// <summary>Halfway to each corner: the whole triangle, half as large, in that corner.</summary>
    public static IReadOnlyList<Copy> Copies { get; } = [.. All.Select(corner => new Copy(0.5, corner / 2))];

    /// <summary>Inside the triangle, but not in its middle.</summary>
    public static Complex Start { get; } = new(0.35, 0.6);

    public static Track TrackOfTheStart { get; } = Track.Free(snap: 0.01, new Area(-1.2, -0.1, 1.2, 1.85));

    public static string Name(int corner) => ((char)('A' + corner)).ToString();

    /// <summary>Other lots every time.</summary>
    public static Jumps DrawLots() => new(Most, [1, 1, 1], Random.Shared);

    /// <param name="lang">The language of the page.</param>
    /// <param name="count">How many jumps there have been.</param>
    /// <param name="corner">The number of the corner that has been drawn for the last one.</param>
    /// <param name="isLast">Whether the last jump is shown alone.</param>
    public static string Sentence(Lang lang, int count, int corner, bool isLast) => (count, isLast) switch
    {
        (0, _) => lang.Pick("The point waits at its start.", "Der Punkt wartet an seinem Start."),
        (_, true) => lang.Pick($"Jump {lang.Count(count)}: halfway to {Name(corner)}.", $"Sprung {lang.Count(count)}: den halben Weg zu {Name(corner)}."),
        _ => lang.Pick("The colour of a dot shows to which corner its jump led.", "Die Farbe eines Tupfers zeigt, zu welcher Ecke sein Sprung führte."),
    };
}

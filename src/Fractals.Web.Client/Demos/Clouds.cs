using System.Numerics;
using Fractals.Core;
using Fractals.Web.Client.Interop;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Client.Demos;

/// <summary>The examples and the words of "One point, a whole picture" (<see cref="CloudDemo"/>).</summary>
public static class Clouds
{
    /// <summary>After so many jumps, the picture is as smooth as it gets.</summary>
    public const int Most = 100_000_000;

    /// <summary>A loop needs no more to be seen.</summary>
    public const int MostInALoop = 1_000_000;

    /// <summary>Takes about a millisecond.</summary>
    public const int JumpsAtOnce = 10_000;

    /// <summary>The settings lie between this and its negative.</summary>
    public const double Largest = 3;

    /// <summary>Where the point begins. It does not matter.</summary>
    public static Complex Start { get; } = new(0.1, 0.1);

    /// <summary>Settings with a name.</summary>
    public sealed record Example(string NameEn, string NameDe, Attractor Attractor, Palette Shades);

    /// <summary>The first three follow the rule of Clifford Pickover, the other two that of Peter de Jong.</summary>
    public static IReadOnlyList<Example> Examples { get; } =
    [
        new("Shell", "Muschel", new(AttractorRule.Clifford, 1.7, 1.7, 0.6, 1.2), Palette.ForClouds[0]),
        new("Rings", "Ringe", new(AttractorRule.Clifford, -1.7, 1.8, -1.9, -0.4), Palette.ForClouds[1]),
        new("Basket", "Korb", new(AttractorRule.Clifford, -1.7, 1.3, -0.1, -1.2), Palette.ForClouds[3]),
        new("Veil", "Schleier", new(AttractorRule.DeJong, -2, -2, -1.2, 2), Palette.ForClouds[2]),
        new("Scarf", "Schal", new(AttractorRule.DeJong, 0.97, -1.9, 1.38, -1.5), Palette.ForClouds[4]),
    ];

    /// <summary>The part of the plane that holds every stop, with a little space around it.</summary>
    public static Area Frame(Attractor attractor)
    {
        const double Space = 1.04;
        (double right, double up) = attractor.Reach;
        return new Area(-Space * right, -Space * up, Space * right, Space * up);
    }

    /// <summary>What a view of this size has to show, so that everything in the area can be seen.</summary>
    public static View ViewOf(Area area, PictureSize size) => View.Around(area.XMin, area.YMin, area.XMax, area.YMax, size);

    /// <summary>The name of the person who thought of the rule.</summary>
    public static string Author(AttractorRule rule) => rule == AttractorRule.Clifford ? "Clifford Pickover" : "Peter de Jong";

    /// <summary>What the visitor sees.</summary>
    /// <param name="lang">The language of the page.</param>
    /// <param name="stops">The length of the loop in which the point ends, or null.</param>
    /// <param name="isGrowing">True until the picture is finished.</param>
    public static string Sentence(Lang lang, int? stops, bool isGrowing) => (stops, isGrowing) switch
    {
        (1, _) => lang.Pick("The point comes to rest. Nothing is left but a single dot.", "Der Punkt kommt zur Ruhe. Übrig bleibt nur ein einziger Tupfer."),
        ({ } count, _) => lang.Pick($"The point ends in a loop. Nothing is left but {count} dots.", $"Der Punkt endet in einer Schleife. Übrig bleiben nur {count} Tupfer."),
        (_, true) => lang.Pick("The picture is growing.", "Das Bild wächst."),
        _ => lang.Pick("The picture is finished. More jumps would hardly change it.", "Das Bild ist fertig. Mehr Sprünge würden es kaum noch ändern."),
    };
}

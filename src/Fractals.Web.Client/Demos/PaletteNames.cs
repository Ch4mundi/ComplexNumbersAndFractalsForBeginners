using Fractals.Core;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Client.Demos;

/// <summary>What the palettes are called, and how they look on a button.</summary>
public static class PaletteNames
{
    public static string Name(this Palette palette, Lang lang) => palette.Key switch
    {
        "classic" => lang.Pick("Classic", "Klassisch"),
        "embers" => lang.Pick("Embers", "Glut"),
        "lagoon" => lang.Pick("Lagoon", "Lagune"),
        "blossom" => lang.Pick("Blossom", "Blüte"),
        "chalk" => lang.Pick("Chalk", "Kreide"),
        _ => throw new ArgumentOutOfRangeException(nameof(palette), palette.Key, "This palette has no name yet."),
    };

    /// <summary>The colour of a solution, one of <see cref="Palette.ForSolutions"/>: for its ring and its letter.</summary>
    public static string Ring(this Palette solution) => Css(solution.At(0.18));

    /// <summary>The colours side by side, for CSS.</summary>
    /// <param name="palette">The palette.</param>
    /// <param name="end">The last place on its circle that is shown.</param>
    public static string Ribbon(this Palette palette, double end = 1)
    {
        const int Parts = 12;
        IEnumerable<string> colours = Enumerable.Range(0, Parts + 1).Select(i => Css(palette.At(end * i / Parts)));
        return $"linear-gradient(90deg, {string.Join(", ", colours)})";
    }

    /// <summary>One field beside the other, for CSS.</summary>
    public static string Fields(IReadOnlyList<string> colours) =>
        $"linear-gradient(90deg, {string.Join(", ", colours.Select((colour, i) => $"{colour} {100 * i / colours.Count}% {100 * (i + 1) / colours.Count}%"))})";

    /// <summary>A colour as CSS writes it: "#2b74cf".</summary>
    public static string Css((byte Red, byte Green, byte Blue) colour) => $"#{colour.Red:x2}{colour.Green:x2}{colour.Blue:x2}";
}

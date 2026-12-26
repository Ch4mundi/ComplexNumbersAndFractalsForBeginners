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

    /// <summary>The colours side by side, for CSS.</summary>
    public static string Ribbon(this Palette palette)
    {
        const int Parts = 12;
        IEnumerable<string> colours = Enumerable.Range(0, Parts + 1).Select(i =>
        {
            (byte red, byte green, byte blue) = palette.At((double)i / Parts);
            return $"#{red:x2}{green:x2}{blue:x2}";
        });
        return $"linear-gradient(90deg, {string.Join(", ", colours)})";
    }
}

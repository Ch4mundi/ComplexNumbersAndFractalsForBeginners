using System.Numerics;
using Fractals.Core;
using Fractals.Web.Client.Interop;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Client.Demos;

/// <summary>The words and numbers of "All paths at once" (<see cref="BuddhaDemo"/>).</summary>
public static class Buddha
{
    /// <summary>After so many numbers c, the picture is as smooth as it gets.</summary>
    public const long Most = 40_000_000;

    /// <summary>Takes about a millisecond.</summary>
    public const int LotsAtOnce = 2_000;

    /// <summary>In the choice, the one after the three limits: all of them, each with a colour.</summary>
    public const int InColours = 3;

    /// <summary>What the picture of all stops shows. It is a square, so that it can be turned.</summary>
    public static Area Frame { get; } = new(-2.15, -1.7, 1.25, 1.7);

    /// <summary>A c that is drawn alone, from everywhere on the map, in steps of a thousandth.</summary>
    public static Complex Lot(Random random)
    {
        Area map = Controls.MapPicture.Whole.Area;
        return new(Math.Round(map.XMin + random.NextDouble() * (map.XMax - map.XMin), 3), Math.Round(map.YMin + random.NextDouble() * (map.YMax - map.YMin), 3));
    }

    /// <summary>So many steps a path may take at most to belong to the chosen picture.</summary>
    public static int LimitOf(int choice) => Buddhabrot.Limits[Math.Min(choice, Buddhabrot.Limits.Count - 1)];

    /// <summary>True if the stops of this path are in the chosen picture.</summary>
    public static bool Counts(BuddhaPath path, int choice) => path.Steps <= LimitOf(choice);

    /// <summary>How many numbers c have been drawn: exactly, as long as the visitor can count them.</summary>
    public static string Number(Lang lang, long drawn) => drawn < 1000 ? lang.Count(drawn) : lang.Large(drawn);

    /// <summary>What the visitor sees.</summary>
    /// <param name="lang">The language of the page.</param>
    /// <param name="path">The path that was drawn last, or null.</param>
    /// <param name="choice">Which picture is chosen.</param>
    /// <param name="isGrowing">Null before the picture has begun to grow, false when it is finished.</param>
    public static string Sentence(Lang lang, BuddhaPath? path, int choice, bool? isGrowing) => (path, isGrowing) switch
    {
        (null, null) => lang.Pick("Try a random c. On the map, you will see its path from 0.", "Lass ein c auslosen. Auf der Karte siehst du seinen Weg ab der 0."),
        (null, true) => lang.Pick("The picture is growing.", "Das Bild wächst."),
        (null, false) => lang.Pick("The picture is finished. More paths would hardly change it.", "Das Bild ist fertig. Mehr Wege würden es kaum noch ändern."),
        ({ Steps: null }, _) => lang.Pick("This path stays. It does not count.", "Dieser Weg bleibt da. Er zählt nicht."),
        ({ Steps: { } steps } one, _) when !Counts(one, choice) => lang.Pick(
            $"This path flees only after {lang.Count(steps)} steps. That is too late for this picture.",
            $"Dieser Weg flieht erst nach {lang.Count(steps)} Schritten. Das ist zu spät für dieses Bild."),
        ({ Steps: 1 }, _) => lang.Pick("This path flees after one step. Its only stop counts.", "Dieser Weg flieht nach einem Schritt. Sein einziger Stopp zählt."),
        ({ Steps: { } steps }, _) => lang.Pick($"This path flees after {lang.Count(steps)} steps. All its stops count.",
            $"Dieser Weg flieht nach {lang.Count(steps)} Schritten. Alle seine Stopps zählen."),
    };
}

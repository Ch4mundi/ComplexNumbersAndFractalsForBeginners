using Fractals.Web.Client.Localization;

namespace Fractals.Web.Content;

/// <summary>The four parts of the course.</summary>
public enum Part
{
    ComplexNumbers,
    Repetition,
    MoreFractals,
    OwnImages,
}

/// <summary>One chapter, as shown in the menu and on the start page.</summary>
/// <param name="Slug">Its place in the address, the same in both languages: "/en/plane", "/de/plane".</param>
/// <param name="Part">The part of the course it belongs to.</param>
/// <param name="TitleEn">English title.</param>
/// <param name="TitleDe">German title.</param>
/// <param name="SummaryEn">One English sentence about what the reader will do.</param>
/// <param name="SummaryDe">The same in German.</param>
/// <param name="IsPublished">False: announced as "coming soon" and not linked.</param>
public sealed record Chapter(
    string Slug,
    Part Part,
    string TitleEn,
    string TitleDe,
    string SummaryEn,
    string SummaryDe,
    bool IsPublished = false)
{
    public string Title(Lang lang) => lang.Pick(TitleEn, TitleDe);

    public string Summary(Lang lang) => lang.Pick(SummaryEn, SummaryDe);

    /// <summary>The address relative to the base address, for example "en/plane".</summary>
    public string Href(Lang lang) => $"{lang.Code()}/{Slug}";
}

/// <summary>
/// The only list of chapters. The menu, the start page and the links to the previous and next chapter
/// all read it, so a chapter goes online by adding <c>IsPublished: true</c> here.
/// </summary>
public static class Chapters
{
    /// <summary>All chapters in reading order.</summary>
    public static IReadOnlyList<Chapter> All { get; } =
    [
        new("turning-numbers", Part.ComplexNumbers,
            TitleEn: "Numbers that turn",
            TitleDe: "Zahlen, die sich drehen",
            SummaryEn: "Multiplying by −1 turns a number around. Look for the step that turns it only half as far, and you find the number\u00A0i.",
            SummaryDe: "Mal −1 dreht eine Zahl um. Such den Schritt, der sie nur halb so weit dreht, und du findest die Zahl\u00A0i.",
            IsPublished: true),
        new("plane", Part.ComplexNumbers,
            TitleEn: "The plane of numbers",
            TitleDe: "Die Ebene der Zahlen",
            SummaryEn: "Leave the number line, drag numbers around as arrows, and add them by walking along one after the other.",
            SummaryDe: "Verlass die Zahlengerade, zieh Zahlen als Pfeile umher und addiere sie, indem du einen nach dem anderen entlangläufst.",
            IsPublished: true),
        new("multiplying", Part.ComplexNumbers,
            TitleEn: "Turning and stretching",
            TitleDe: "Drehen und strecken",
            SummaryEn: "Multiply two arrows: their angles add up, their lengths multiply, and if you keep going you draw a spiral.",
            SummaryDe: "Multipliziere zwei Pfeile: Die Winkel addieren sich, die Längen multiplizieren sich, und wenn du weitermachst, entsteht eine Spirale.",
            IsPublished: true),
        new("copies", Part.Repetition,
            TitleEn: "Copies of copies",
            TitleDe: "Kopien von Kopien",
            SummaryEn: "Build a snowflake, a dragon and a fern, each out of a few smaller copies of itself.",
            SummaryDe: "Bau eine Schneeflocke, einen Drachen und einen Farn, jeweils aus ein paar kleineren Kopien ihrer selbst.",
            IsPublished: true),
        new("again", Part.Repetition,
            TitleEn: "Again and again",
            TitleDe: "Immer wieder",
            SummaryEn: "Square a number over and over, and watch whether it shrinks to nothing, flees, or runs in circles.",
            SummaryDe: "Quadriere eine Zahl immer wieder und sieh zu, ob sie verschwindet, flieht oder im Kreis läuft.",
            IsPublished: true),
        new("julia", Part.Repetition,
            TitleEn: "Julia sets",
            TitleDe: "Julia-Mengen",
            SummaryEn: "Colour every starting point by how fast it flees, then drag a single number and change the whole picture.",
            SummaryDe: "Färbe jeden Startpunkt danach, wie schnell er flieht. Dann verschiebst du eine einzige Zahl, und das ganze Bild ändert sich.",
            IsPublished: true),
        new("mandelbrot", Part.Repetition,
            TitleEn: "The Mandelbrot set",
            TitleDe: "Die Mandelbrot-Menge",
            SummaryEn: "Discover the map of all Julia sets, and zoom into it until everything is 10\u00A0trillion times larger.",
            SummaryDe: "Entdecke die Landkarte aller Julia-Mengen und zoome hinein, bis alles 10\u00A0Billionen Mal so groß ist.",
            IsPublished: true),
        new("newton", Part.MoreFractals,
            TitleEn: "Newton fractals",
            TitleDe: "Newton-Fraktale",
            SummaryEn: "Find the solutions of an equation by guessing better and better, and see three of them fight for every point.",
            SummaryDe: "Finde die Lösungen einer Gleichung, indem du immer besser rätst, und sieh, wie drei von ihnen um jeden Punkt kämpfen.",
            IsPublished: true),
        new("clouds", Part.MoreFractals,
            TitleEn: "Clouds of points",
            TitleDe: "Punktwolken",
            SummaryEn: "Let one point jump millions of times, and watch a picture grow out of the dust.",
            SummaryDe: "Lass einen Punkt millionenfach springen und sieh zu, wie aus dem Staub ein Bild wächst.",
            IsPublished: true),
        new("space", Part.MoreFractals,
            TitleEn: "Fractals in 3D",
            TitleDe: "Fraktale in 3D",
            SummaryEn: "Fly around a Mandelbulb, and find out why numbers with three parts never work as well as those with two.",
            SummaryDe: "Flieg um eine Mandelbulb herum und finde heraus, warum Zahlen mit drei Teilen nie so gut funktionieren wie die mit zweien.",
            IsPublished: true),
        new("generator", Part.OwnImages,
            TitleEn: "Fractal generator",
            TitleDe: "Fraktal-Generator",
            SummaryEn: "Make your own images from five kinds of fractals or from a formula you type in, then save or share them.",
            SummaryDe: "Mach eigene Bilder aus fünf Arten von Fraktalen oder aus einer selbst eingetippten Formel, und speichere oder teile sie.",
            IsPublished: true),
    ];

    /// <summary>The closest published chapter before the given one, or null.</summary>
    public static Chapter? Previous(string slug) => Neighbour(All, slug, -1);

    /// <summary>The closest published chapter after the given one, or null.</summary>
    public static Chapter? Next(string slug) => Neighbour(All, slug, +1);

    /// <summary>Walks through the list in steps of -1 or +1 until it meets a published chapter.</summary>
    public static Chapter? Neighbour(IReadOnlyList<Chapter> chapters, string slug, int step)
    {
        for (int i = IndexOf(chapters, slug) + step; i >= 0 && i < chapters.Count; i += step)
        {
            if (chapters[i].IsPublished)
            {
                return chapters[i];
            }
        }

        return null;
    }

    /// <summary>The number that the text uses for the chapter, from 1 to 11.</summary>
    public static int Number(string slug) => IndexOf(All, slug) + 1;

    private static int IndexOf(IReadOnlyList<Chapter> chapters, string slug) => chapters.Index().Single(chapter => chapter.Item.Slug == slug).Index;
}

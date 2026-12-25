using System.Globalization;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Content;

/// <summary>One word of the glossary.</summary>
/// <param name="Slug">The chapter that explains the word, see <see cref="Chapter.Slug"/>.</param>
/// <param name="Id">The id of its <c>&lt;dfn&gt;</c> there, the same in both languages.</param>
/// <param name="WordEn">The word in English.</param>
/// <param name="WordDe">The word in German.</param>
/// <param name="TextEn">One or two English sentences that can be understood without the chapter, at most 35 words.</param>
/// <param name="TextDe">The same in German.</param>
public sealed record GlossaryEntry(
    string Slug,
    string Id,
    string WordEn,
    string WordDe,
    string TextEn,
    string TextDe)
{
    public string Word(Lang lang) => lang.Pick(WordEn, WordDe);

    public string Text(Lang lang) => lang.Pick(TextEn, TextDe);

    /// <summary>The address of the place in the chapter, for example "en/plane#imaginary-part".</summary>
    public string Href(Lang lang) => $"{lang.Code()}/{Slug}#{Id}";
}

/// <summary>
/// The words that the chapters explain, each written anew for somebody who only wants to look it up. Every <c>&lt;dfn&gt;</c>
/// of a chapter gets its entry here together with the chapter.
/// </summary>
public static class Glossary
{
    /// <summary>The address of the glossary after the language: "en/glossary".</summary>
    public const string Slug = "glossary";

    /// <summary>All entries, in the order in which the chapters explain them. As long as there is none, no page links to the glossary.</summary>
    public static IReadOnlyList<GlossaryEntry> All { get; } =
    [
        new("turning-numbers", "number-line",
            WordEn: "number line",
            WordDe: "Zahlengerade",
            TextEn: "A straight line on which every ordinary number has its place: 0 in the middle, positive numbers on the right, negative ones on the left.",
            TextDe: "Eine gerade Linie, auf der jede gewöhnliche Zahl ihren Platz hat: 0 in der Mitte, positive Zahlen rechts, negative links."),
        new("turning-numbers", "degree",
            WordEn: "degree",
            WordDe: "Grad",
            TextEn: "The unit for turns and angles, written °. Once around is 360°, a half turn 180° and a quarter turn 90°.",
            TextDe: "Die Einheit für Drehungen und Winkel, geschrieben °. Einmal herum sind 360°, eine halbe Drehung 180° und eine Vierteldrehung 90°."),
        new("turning-numbers", "i",
            WordEn: "i",
            WordDe: "i",
            TextEn: "The number one unit above 0. Multiplying by it is a quarter turn to the left. Two of those are a half turn, so i times i is −1.",
            TextDe: "Die Zahl eine Einheit über der 0. Mal i ist eine Vierteldrehung nach links. Zwei davon sind eine halbe Drehung, also ist i mal i gleich −1."),
        new("turning-numbers", "imaginary-number",
            WordEn: "imaginary number",
            WordDe: "imaginäre Zahl",
            TextEn: "A multiple of i, such as 2i or −0.5i. These numbers lie straight above and below 0. In spite of the name, they are as real as negative numbers.",
            TextDe: "Ein Vielfaches von i, zum Beispiel 2i oder −0,5i. Diese Zahlen liegen senkrecht über und unter der 0. Trotz des Namens gibt es sie genauso wie negative Zahlen."),
    ];

    /// <summary>All entries in the alphabetical order of the language.</summary>
    public static IEnumerable<GlossaryEntry> Sorted(Lang lang) => All.OrderBy(entry => entry.Word(lang), Order(lang));

    /// <summary>The alphabet of the language: small and capital letters are the same, and in German "Ü" stands beside "U" and not after "Z".</summary>
    public static StringComparer Order(Lang lang) => StringComparer.Create(lang.Culture(), CompareOptions.IgnoreCase);
}

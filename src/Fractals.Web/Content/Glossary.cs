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
        new("plane", "complex-number",
            WordEn: "complex number",
            WordDe: "komplexe Zahl",
            TextEn: "A number with two parts, such as 3 + 2i. The first one says how far to the right it lies, the second one how far up.",
            TextDe: "Eine Zahl mit zwei Teilen, zum Beispiel 3 + 2i. Der erste sagt, wie weit rechts sie liegt, der zweite, wie weit oben."),
        new("plane", "complex-plane",
            WordEn: "complex plane",
            WordDe: "komplexe Ebene",
            TextEn: "The area in which all complex numbers lie: the number line runs from left to right through it, and the multiples of i lie straight above and below 0.",
            TextDe: "Die Fläche, in der alle komplexen Zahlen liegen: Die Zahlengerade läuft von links nach rechts hindurch, und die Vielfachen von i liegen senkrecht über und unter der 0."),
        new("plane", "real-part",
            WordEn: "real part",
            WordDe: "Realteil",
            TextEn: "The part of a complex number that says how far to the right it lies: 3 for 3 + 2i. If it is negative, the number lies on the left of 0.",
            TextDe: "Der Teil einer komplexen Zahl, der sagt, wie weit rechts sie liegt: bei 3 + 2i die 3. Ist er negativ, liegt die Zahl links von der 0."),
        new("plane", "imaginary-part",
            WordEn: "imaginary part",
            WordDe: "Imaginärteil",
            TextEn: "The part of a complex number that says how far up it lies: 2 for 3 + 2i, without the i. If it is negative, the number lies below the number line.",
            TextDe: "Der Teil einer komplexen Zahl, der sagt, wie weit oben sie liegt: bei 3 + 2i die 2, ohne das i. Ist er negativ, liegt die Zahl unter der Zahlengeraden."),
        new("plane", "real-number",
            WordEn: "real number",
            WordDe: "reelle Zahl",
            TextEn: "A number on the number line, such as 3, −1.5 or 0. It is a complex number with the imaginary part 0.",
            TextDe: "Eine Zahl auf der Zahlengeraden, zum Beispiel 3, −1,5 oder 0. Sie ist eine komplexe Zahl mit dem Imaginärteil 0."),
        new("plane", "absolute-value",
            WordEn: "absolute value",
            WordDe: "Betrag",
            TextEn: "The length of the arrow from 0 to a number. For 4 + 3i it is 5, and for −3 it is 3. It is never negative.",
            TextDe: "Die Länge des Pfeils von 0 zu einer Zahl. Bei 4 + 3i ist er 5 und bei −3 ist er 3. Er ist nie negativ."),
        new("plane", "cosine",
            WordEn: "cosine",
            WordDe: "Kosinus",
            TextEn: "How far to the right the point of an arrow with the length 1 lies when the arrow has turned by an angle. For 0° it is 1, for 90° it is 0.",
            TextDe: "Wie weit rechts die Spitze eines Pfeils der Länge 1 liegt, wenn er sich um einen Winkel gedreht hat. Bei 0° ist er 1, bei 90° ist er 0."),
        new("plane", "sine",
            WordEn: "sine",
            WordDe: "Sinus",
            TextEn: "How far up the point of an arrow with the length 1 lies when the arrow has turned by an angle. For 0° it is 0, for 90° it is 1.",
            TextDe: "Wie weit oben die Spitze eines Pfeils der Länge 1 liegt, wenn er sich um einen Winkel gedreht hat. Bei 0° ist er 0, bei 90° ist er 1."),
        new("multiplying", "unit-circle",
            WordEn: "unit circle",
            WordDe: "Einheitskreis",
            TextEn: "The circle with the radius 1 around 0. All numbers whose arrow has the length 1 lie on it, for example 1, i, −1 and −i.",
            TextDe: "Der Kreis mit dem Radius 1 um die 0. Auf ihm liegen alle Zahlen, deren Pfeil die Länge 1 hat, zum Beispiel 1, i, −1 und −i."),
        new("multiplying", "power",
            WordEn: "power",
            WordDe: "Potenz",
            TextEn: "What you get when you multiply a number by itself several times. The small number says how often it stands there: w³ is w · w · w.",
            TextDe: "Was herauskommt, wenn du eine Zahl mehrmals mit sich selbst multiplizierst. Die kleine Zahl sagt, wie oft sie dasteht: w³ ist w · w · w."),
        new("multiplying", "root-of-unity",
            WordEn: "root of unity",
            WordDe: "Einheitswurzel",
            TextEn: "A number with a power that is exactly 1. One of them is i, because i · i · i · i is 1. All of them lie on the unit circle.",
            TextDe: "Eine Zahl, von der eine Potenz genau 1 ist. Eine davon ist i, denn i · i · i · i ist 1. Sie liegen alle auf dem Einheitskreis."),
        new("copies", "self-similar",
            WordEn: "self-similar",
            WordDe: "selbstähnlich",
            TextEn: "Consisting of smaller copies of itself. In a self-similar picture, a part looks like the whole, only smaller and perhaps turned.",
            TextDe: "Aus kleineren Kopien seiner selbst gemacht. In einem selbstähnlichen Bild sieht ein Teil aus wie das Ganze, nur kleiner und vielleicht gedreht."),
        new("copies", "dimension",
            WordEn: "dimension",
            WordDe: "Dimension",
            TextEn: "Says how much a shape fills: a line has the dimension 1 and an area 2. For fractals it is often a number in between, such as 1.26.",
            TextDe: "Sagt, wie sehr eine Form etwas ausfüllt: Eine Linie hat die Dimension 1 und eine Fläche 2. Bei Fraktalen liegt sie oft dazwischen, zum Beispiel bei 1,26."),
        new("copies", "fractal",
            WordEn: "fractal",
            WordDe: "Fraktal",
            TextEn: "A shape that shows new detail however closely you look. Many fractals arise when the same step is repeated again and again.",
            TextDe: "Eine Form, die immer neue Einzelheiten zeigt, egal wie genau du hinsiehst. Viele Fraktale entstehen, wenn derselbe Schritt immer wieder gemacht wird."),
        new("again", "square",
            WordEn: "squaring",
            WordDe: "quadrieren",
            TextEn: "Multiplying a number by itself: 3 squared is 9, written 3². For a complex number, the length is squared and the direction doubled.",
            TextDe: "Eine Zahl mit sich selbst multiplizieren: 3 quadriert ist 9, geschrieben 3². Bei einer komplexen Zahl wird die Länge quadriert und die Richtung verdoppelt."),
        new("again", "chaos",
            WordEn: "chaos",
            WordDe: "Chaos",
            TextEn: "When a strict rule makes every small difference grow. Then nobody can say for long what will happen, although chance plays no part.",
            TextDe: "Wenn eine strenge Regel jeden kleinen Unterschied wachsen lässt. Dann kann niemand lange vorhersagen, was passiert, obwohl kein Zufall im Spiel ist."),
        new("again", "period",
            WordEn: "period",
            WordDe: "Periode",
            TextEn: "The number of stops in a loop. If a path jumps to and fro between two places, its period is 2. If it comes to rest, it is 1.",
            TextDe: "Die Zahl der Stopps in einer Schleife. Springt ein Weg zwischen zwei Orten hin und her, ist seine Periode 2. Kommt er zur Ruhe, ist sie 1."),
        new("julia", "pixel",
            WordEn: "pixel",
            WordDe: "Pixel",
            TextEn: "The smallest dot of a screen. Each one has a single colour at any time, and all of them together make the picture.",
            TextDe: "Der kleinste Punkt eines Bildschirms. Jedes Pixel hat immer nur eine Farbe, und alle zusammen ergeben das Bild."),
        new("julia", "graphics-card",
            WordEn: "graphics card",
            WordDe: "Grafikkarte",
            TextEn: "The part of a computer or phone that calculates pictures. It does many small calculations at the same time, for example for many pixels.",
            TextDe: "Der Teil eines Computers oder Handys, der Bilder berechnet. Er macht viele kleine Rechnungen gleichzeitig, zum Beispiel für viele Pixel."),
        new("julia", "julia",
            WordEn: "Julia set",
            WordDe: "Julia-Menge",
            TextEn: "The border between the starts whose path stays and those whose path flees, if you square and add c again and again. Every c has its own.",
            TextDe: "Die Grenze zwischen den Starts, deren Weg bleibt, und denen, deren Weg flieht, wenn man immer wieder quadriert und c addiert. Jedes c hat eine eigene."),
        new("julia", "set",
            WordEn: "set",
            WordDe: "Menge",
            TextEn: "In mathematics, a collection of things, for example of numbers. For everything you can say whether it belongs to the set or not.",
            TextDe: "In der Mathematik eine Sammlung von Dingen, zum Beispiel von Zahlen. Von allem kann man sagen, ob es zur Menge gehört oder nicht."),
        new("julia", "dust",
            WordEn: "dust",
            WordDe: "Staub",
            TextEn: "Infinitely many single points, and no two of them hang together. A Julia set is dust if the path from 0 flees.",
            TextDe: "Unendlich viele einzelne Punkte, von denen keine zwei zusammenhängen. Eine Julia-Menge ist Staub, wenn der Weg ab der 0 flieht."),
        new("mandelbrot", "mandelbrot",
            WordEn: "Mandelbrot set",
            WordDe: "Mandelbrot-Menge",
            TextEn: "All numbers c for which the path from 0 stays, if you square and add c again and again. It is the map of all Julia sets.",
            TextDe: "Alle Zahlen c, bei denen der Weg ab der 0 bleibt, wenn man immer wieder quadriert und c addiert. Sie ist die Landkarte aller Julia-Mengen."),
        new("mandelbrot", "pi",
            WordEn: "π (pi)",
            WordDe: "π (Pi)",
            TextEn: "The length of a half circle with the radius 1, about 3.14159. Its digits go on forever and never repeat in a fixed pattern.",
            TextDe: "Die Länge eines Halbkreises mit dem Radius 1, ungefähr 3,14159. Die Ziffern gehen immer weiter, ohne sich je in einem festen Muster zu wiederholen."),
        new("newton", "equation",
            WordEn: "equation",
            WordDe: "Gleichung",
            TextEn: "A task in which two sides have to be equal, for example z² = 1. You are looking for the numbers for which this is true.",
            TextDe: "Eine Aufgabe, bei der zwei Seiten gleich sein sollen, zum Beispiel z² = 1. Gesucht sind die Zahlen, für die das stimmt."),
        new("newton", "solution",
            WordEn: "solution",
            WordDe: "Lösung",
            TextEn: "A number that fits an equation. For z² = 1 there are two of them, 1 and −1, and for z³ = 1 there are three.",
            TextDe: "Eine Zahl, die zu einer Gleichung passt. Bei z² = 1 gibt es zwei davon, 1 und −1, und bei z³ = 1 sind es drei."),
        new("newton", "newton-method",
            WordEn: "Newton’s method",
            WordDe: "Newton-Verfahren",
            TextEn: "A rule that turns a guess for the solution of an equation into a better one. Repeated again and again, it leads from most starts to a solution.",
            TextDe: "Eine Regel, die aus einer Schätzung für die Lösung einer Gleichung eine bessere macht. Immer wieder angewendet, führt sie von den meisten Starts zu einer Lösung."),
        new("clouds", "attractor",
            WordEn: "attractor",
            WordDe: "Attraktor",
            TextEn: "The places to which a rule leads almost every start in the long run. It can be a single point, a loop, or a whole cloud of points.",
            TextDe: "Die Orte, zu denen eine Regel auf Dauer fast jeden Start führt. Das kann ein einzelner Punkt sein, eine Schleife oder eine ganze Punktwolke."),
        new("clouds", "buddhabrot",
            WordEn: "Buddhabrot",
            WordDe: "Buddhabrot",
            TextEn: "A picture of all fleeing paths that belong to the Mandelbrot set. The more often they come by a place, the brighter it is there.",
            TextDe: "Ein Bild aller fliehenden Wege, die zur Mandelbrot-Menge gehören. Je öfter sie irgendwo vorbeikommen, desto heller ist es dort."),
    ];

    /// <summary>All entries in the alphabetical order of the language.</summary>
    public static IEnumerable<GlossaryEntry> Sorted(Lang lang) => All.OrderBy(entry => entry.Word(lang), Order(lang));

    /// <summary>The alphabet of the language: small and capital letters are the same, and in German "Ü" stands beside "U" and not after "Z".</summary>
    public static StringComparer Order(Lang lang) => StringComparer.Create(lang.Culture(), CompareOptions.IgnoreCase);
}

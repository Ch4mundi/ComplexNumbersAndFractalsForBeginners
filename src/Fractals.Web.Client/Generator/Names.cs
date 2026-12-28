using Fractals.Core;
using Fractals.Core.Recipes;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Client.Generator;

/// <summary>What the kinds, the rules and the ready-made pictures are called.</summary>
public static class Names
{
    public static string Name(this Kind kind, Lang lang) => kind switch
    {
        Kind.Mandelbrot => lang.Pick("Mandelbrot family", "Mandelbrot-Familie"),
        Kind.Newton => "Newton",
        Kind.Copies => lang.Pick("Copies", "Kopien"),
        Kind.Clouds => lang.Pick("Clouds", "Punktwolken"),
        Kind.Space => "3D",
        Kind.Own => lang.Pick("Own formula", "Eigene Formel"),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "This kind has no name yet."),
    };

    /// <summary>All rules of the Mandelbrot family, in the order in which they are offered.</summary>
    public static IReadOnlyList<Family> Families { get; } =
        [.. Enumerable.Range(2, Family.HighestPower - 1).Select(Family.WithPower), Family.BurningShip, Family.Tricorn];

    public static string Name(this Family family, Lang lang) => family.Fold switch
    {
        Fold.MakePositive => lang.Pick("Burning Ship", "Brennendes Schiff"),
        Fold.Mirror => "Tricorn",
        _ => $"z{Raised(family.Power)} + c",
    };

    /// <summary>The name of a <see cref="ReadyMade"/> picture.</summary>
    public static string Name(this ReadyMade picture, Lang lang) => picture.Key switch
    {
        "seahorses" => lang.Pick("Seahorse valley", "Tal der Seepferdchen"),
        "mandelbrot" => lang.Pick("The whole set", "Die ganze Menge"),
        "ship" => lang.Pick("Burning Ship", "Brennendes Schiff"),
        "dust" => lang.Pick("Dragon dust", "Drachenstaub"),
        "four" => lang.Pick("Power four", "Hoch vier"),
        "newton-three" => lang.Pick("Three solutions", "Drei Lösungen"),
        "newton-five" => lang.Pick("Five solutions", "Fünf Lösungen"),
        "newton-four" => lang.Pick("Four solutions", "Vier Lösungen"),
        "newton-long-steps" => lang.Pick("Steps too long", "Zu große Schritte"),
        "newton-moved" => lang.Pick("Moved", "Verschoben"),
        "dragon" => lang.Pick("Dragon curve", "Drachenkurve"),
        "snowflake" => lang.Pick("Snowflake", "Schneeflocke"),
        "fern" => lang.Pick("Fern", "Farn"),
        "triangle" => lang.Pick("Triangle", "Dreieck"),
        "tree" => lang.Pick("Tree", "Baum"),
        "cloud-rose" => lang.Pick("Clifford, wave", "Clifford, Welle"),
        "cloud-veil" => lang.Pick("de Jong, shell", "de Jong, Muschel"),
        "cloud-ribbon" => lang.Pick("de Jong, heart", "de Jong, Herz"),
        "cloud-shell" => lang.Pick("Clifford, mask", "Clifford, Maske"),
        "buddhabrot" => "Buddhabrot",
        "bulb" => "Mandelbulb",
        "bulb-three" => lang.Pick("Power three", "Potenz drei"),
        "bulb-open" => lang.Pick("Cut open", "Aufgeschnitten"),
        "julia-body" => lang.Pick("Julia body", "Julia-Körper"),
        "julia-body-open" => lang.Pick("Basilica, cut", "Basilika im Schnitt"),
        "own-sine" => lang.Pick("Sine", "Sinus"),
        "own-cosine" => lang.Pick("Cosine", "Kosinus"),
        "own-cube" => lang.Pick("Cactus", "Kaktus"),
        "own-sine-of-square" => lang.Pick("Feathers", "Federn"),
        "own-holes" => lang.Pick("Lace", "Spitzendecke"),
        _ => throw new ArgumentOutOfRangeException(nameof(picture), picture.Key, "This picture has no name yet."),
    };

    /// <summary>The letters of the solutions in the equation, and beside their rings.</summary>
    public static string Letter(int solution) => "abcde"[solution].ToString();

    private static string Raised(int power) => "⁰¹²³⁴⁵⁶⁷⁸⁹"[power].ToString();
}

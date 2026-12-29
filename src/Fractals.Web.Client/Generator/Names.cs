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

    public static string Name(this Pattern pattern, Lang lang) => pattern switch
    {
        Pattern.Dragon => lang.Pick("Dragon curve", "Drachenkurve"),
        Pattern.Snowflake => lang.Pick("Snowflake", "Schneeflocke"),
        Pattern.Triangle => lang.Pick("Triangle", "Dreieck"),
        Pattern.Fern => lang.Pick("Fern", "Farn"),
        Pattern.Tree => lang.Pick("Tree", "Baum"),
        _ => throw new ArgumentOutOfRangeException(nameof(pattern), pattern, "This pattern has no name yet."),
    };

    /// <summary>All rules for clouds, in the order in which they are offered. Null means the Buddhabrot.</summary>
    public static IReadOnlyList<AttractorRule?> Clouds { get; } = [AttractorRule.Clifford, AttractorRule.DeJong, null];

    public static string Name(this AttractorRule? rule) => rule switch
    {
        AttractorRule.Clifford => "Clifford",
        AttractorRule.DeJong => "de Jong",
        _ => "Buddhabrot",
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

    /// <summary>What stands above the small picture beside this one, see <see cref="Drawing.SmallOf"/>.</summary>
    public static string SmallPicture(Recipe recipe, Lang lang) =>
        recipe.Motif is FamilyMotif { IsJulia: true } or OwnMotif { IsJulia: true } ? lang.Pick("Map: where is c?", "Karte: Wo liegt c?")
        : Drawing.HasRingForC(recipe) ? lang.Pick("Julia picture of the ring", "Julia-Bild zum Ring")
        : lang.Pick("Julia picture of the middle", "Julia-Bild zur Mitte");

    /// <summary>The letters of the solutions in the equation, and beside their rings.</summary>
    public static string Letter(int solution) => "abcde"[solution].ToString();

    /// <summary>The letters of the rings on a picture of copies, as they stand in its rule.</summary>
    public static IReadOnlyList<string> Letters(Pattern pattern) => pattern switch
    {
        Pattern.Triangle => ["a", "b", "c"],
        Pattern.Tree => ["v", "w"],
        _ => ["w"],
    };

    /// <summary>The size of a picture as people write it: 3840 × 2304.</summary>
    public static string Size(PictureSize size) => $"{size.Width}\u00A0×\u00A0{size.Height}";

    /// <summary>The name of a file with this picture: what it is, and its size. Every system can store it, also with German words.</summary>
    public static string File(Recipe recipe, PictureSize size, Lang lang)
    {
        string what = recipe.Motif switch
        {
            FamilyMotif { IsJulia: true } => "Julia",
            FamilyMotif { Family.Fold: not Fold.None, Family: var family } => family.Name(lang),
            FamilyMotif => "Mandelbrot",
            NewtonMotif => "Newton",
            CopiesMotif copies => copies.Pattern.Name(lang),
            CloudMotif cloud => (cloud.Attractor?.Rule).Name(),
            BodyMotif { Body: JuliaBody } => lang.Pick("Julia body", "Julia-Körper"),
            BodyMotif => "Mandelbulb",
            _ => lang.Pick("Own formula", "Eigene Formel"),
        };
        string plain = what.ToLowerInvariant().Replace(' ', '-').Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue").Replace("ß", "ss");
        return $"{lang.Pick("fractal", "fraktal")}-{plain}-{size.Width}x{size.Height}.png";
    }

    /// <summary>The complete link to a picture.</summary>
    /// <param name="address">The address of the generator, with or without the recipe of another picture.</param>
    /// <param name="recipe">The picture.</param>
    public static string Link(string address, Recipe recipe) => $"{address.Split('#')[0]}#{RecipeLink.Write(recipe)}";

    /// <summary>What the visitor reads who wants to go deeper than possible into a picture that C# draws.</summary>
    public static string Deepest(Motif motif, Lang lang) => motif switch
    {
        CloudMotif { Attractor: null } => lang.Pick(
            "Deeper is not possible here. Too few paths would pass by, and the picture would only be sand.",
            "Tiefer geht es hier nicht. Es kämen zu wenige Wege vorbei, und das Bild wäre nur Sand."),
        CloudMotif => lang.Pick(
            "Deeper is not possible here. The point would land in the picture too rarely, and it would only be sand.",
            "Tiefer geht es hier nicht. Der Punkt würde zu selten im Bild landen, und es wäre nur Sand."),
        CopiesMotif { Pattern: Pattern.Tree } => lang.Pick("100 times: deeper is not possible here.", "Hundertfach: Tiefer geht es hier nicht."),
        _ => lang.Pick("1 billion times: deeper is not possible here.", "Milliardenfach: Tiefer geht es hier nicht."),
    };

    private static string Raised(int power) => "⁰¹²³⁴⁵⁶⁷⁸⁹"[power].ToString();
}

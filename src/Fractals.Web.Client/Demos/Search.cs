using System.Numerics;
using Fractals.Core;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Client.Demos;

/// <summary>A path that looks for one of the solutions of an equation, and what becomes of it.</summary>
public sealed class Search
{
    // A black area is found much earlier, but close to its edge a path needs long to settle in a loop.
    private const int PatienceForLoops = 10_000;

    // After so many stops, a path that finds nothing shows nothing new.
    private const int Visible = 60;

    private Search(Complex[] path, Found? found, int? stops, bool isStuck) => (Path, Found, Stops, IsStuck) = (path, found, stops, isStuck);

    /// <summary>The colours of the solutions, and black for a start that finds none.</summary>
    public static readonly string[] Colours = ["#ffc043", "#58a9f8", "#f2709c", "#000000"];

    /// <summary>The number of the colour for a start that finds nothing.</summary>
    public const byte Black = 3;

    /// <summary>For pictures from the graphics card: bright beside a solution, and dark after about forty steps.</summary>
    public static readonly Colouring Colouring = new(Palette.Classic, Density: 0.1, Shift: -0.1);

    /// <summary>The solutions of z² = 1.</summary>
    public static IReadOnlyList<Complex> OfSquare { get; } = [1, -1];

    /// <summary>The solutions of z³ = 1.</summary>
    public static IReadOnlyList<Complex> OfCube { get; } = [1, Polar.At(120), Polar.At(240)];

    /// <summary>The start and the stops after it. If a solution is found, the path ends there.</summary>
    public Complex[] Path { get; }

    /// <summary>The solution, or null if the path finds none.</summary>
    public Found? Found { get; }

    /// <summary>If the path ends in a loop, how many stops this loop has.</summary>
    public int? Stops { get; }

    /// <summary>True if the path comes to a place from which no step leads on, because the rule would have to divide by 0.</summary>
    public bool IsStuck { get; }

    /// <summary>Follows a path until it is known what becomes of it.</summary>
    public static Search From(Complex start, IReadOnlyList<Complex> solutions)
    {
        Complex[] all = [.. solutions];
        Found? found = Newton.Find(start, Newton.Patience, all);
        List<Complex> path = [start];
        bool isStuck = false;
        while (!isStuck && path.Count <= (found?.Steps ?? Visible))
        {
            if (Newton.Next(path[^1], all) is { } next)
            {
                path.Add(next);
            }
            else
            {
                isStuck = true;
            }
        }

        int? stops = found is null && !isStuck ? Newton.LoopLength(start, PatienceForLoops, all) : null;
        return new Search([.. path], found, stops, isStuck);
    }

    /// <summary>The number of the colour of a start: that of the solution which its path finds, or black.</summary>
    public static byte Kind(Complex start, IReadOnlyList<Complex> solutions) =>
        Newton.Find(start, Newton.Patience, [.. solutions]) is { } found ? (byte)found.Solution : Black;

    /// <summary>What has become of the path.</summary>
    /// <param name="lang">The language of the page.</param>
    /// <param name="isFromTheMiddle">True for a path that begins in the middle of the three solutions.</param>
    public string Sentence(Lang lang, bool isFromTheMiddle = false)
    {
        string path = isFromTheMiddle ? lang.Pick("the path from the middle", "der Weg ab der Mitte") : lang.Pick("the path", "der Weg");
        if (Found is { } found)
        {
            string solution = lang.Pick(new[] { "yellow", "blue", "pink" }, ["gelbe", "blaue", "rosa"])[found.Solution];
            return found.Steps switch
            {
                0 => lang.Pick($"The start already lies on the {solution} solution.", $"Der Start liegt schon auf der {With(solution)} Lösung."),
                1 => lang.Pick($"After one step, {path} has found the {solution} solution.", $"Nach einem Schritt hat {path} die {solution} Lösung gefunden."),
                _ => lang.Pick($"After {found.Steps} steps, {path} has found the {solution} solution.", $"Nach {found.Steps} Schritten hat {path} die {solution} Lösung gefunden."),
            };
        }

        return (IsStuck, Stops) switch
        {
            (true, _) => lang.Pick($"At one place, {path} cannot go on. There is no next step.", $"An einer Stelle kommt {path} nicht weiter. Es gibt keinen nächsten Schritt."),
            (_, { } stops) => lang.Pick($"In the end, {path} runs in a loop of {stops} stops.", $"Am Ende läuft {path} in einer Schleife mit {stops} Stopps."),
            _ => lang.Pick($"Even after {Newton.Patience} steps, {path} has found nothing.", $"Auch nach {Newton.Patience} Schritten hat {path} nichts gefunden."),
        };
    }

    // "die gelbe", but "auf der gelben". "Rosa" never changes.
    private static string With(string german) => german == "rosa" ? german : german + "n";
}

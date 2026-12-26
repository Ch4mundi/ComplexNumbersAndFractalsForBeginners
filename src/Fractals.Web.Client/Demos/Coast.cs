using System.Numerics;
using Fractals.Core;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Client.Demos;

/// <summary>A coast that has been measured by going around the island with a ruler.</summary>
/// <param name="Ruler">The length of the ruler in kilometres.</param>
/// <param name="Places">Where the ruler was put down. The last place is the first one again.</param>
/// <param name="WholeSteps">How often it has fitted completely.</param>
/// <param name="Rest">What was missing to the start then, in kilometres. 0 if nothing was missing.</param>
public sealed record CoastLength(int Ruler, Complex[] Places, int WholeSteps, double Rest)
{
    public double Length => WholeSteps * Ruler + Rest;

    /// <summary>How often the ruler fits, with a share for the rest.</summary>
    public double Steps => Length / Ruler;
}

/// <summary>Two islands for the experiment "How long is a coast?". Both go through the same three corners, 81 km from each other.</summary>
public static class Coast
{
    private const int Width = 81; // km. It can be divided by 3 four times, so every number of the snowflake is exact
    private const int FinestSteps = 6;

    private static readonly double s_radius = Width / Math.Sqrt(3);

    // With the clock: the teeth of LineRule lie on the left of its line, and that is outside then.
    private static readonly Complex[] s_corners = [Polar.At(90, s_radius), Polar.At(-30, s_radius), Polar.At(210, s_radius)];

    private static readonly Complex[] s_snowflake = Around(FinestSteps);
    private static readonly Complex[] s_circle = [.. Enumerable.Range(0, 361).Select(degree => Polar.At(90 - degree, s_radius))];

    /// <summary>The rulers in kilometres, each a third of the one before.</summary>
    public static IReadOnlyList<int> Rulers { get; } = [81, 27, 9, 3, 1];

    /// <summary>The coast in all its detail, or as much of it as a screen can show.</summary>
    public static Complex[] Outline(bool isRound) => isRound ? s_circle : s_snowflake;

    /// <summary>Goes around an island with a ruler, from the corner at the top with the clock, and always from coast to coast.</summary>
    public static CoastLength Measure(bool isRound, int ruler)
    {
        if (!isRound)
        {
            // The points at which such a ruler touches this coast are the corners after so many steps.
            Complex[] places = Around(Rulers.Index().Single(item => item.Item == ruler).Index);
            return new CoastLength(ruler, places, places.Length - 1, 0);
        }

        double angle = 2 * Math.Asin(ruler / (2 * s_radius));
        int whole = (int)Math.Floor(Math.Tau / angle + 1e-9);
        double rest = 2 * s_radius * Math.Sin((Math.Tau - whole * angle) / 2);
        List<Complex> round = [.. Enumerable.Range(0, whole + 1).Select(step => Polar.At(90 - double.RadiansToDegrees(step * angle), s_radius))];
        bool hasRest = rest > 1e-6;
        if (hasRest)
        {
            round.Add(round[0]);
        }

        return new CoastLength(ruler, [.. round], whole, hasRest ? rest : 0);
    }

    /// <summary>"12 times 27 km make 324 km." or "10 times 27 km and another 19.8 km make 289.8 km."</summary>
    public static string Sentence(Lang lang, CoastLength coast)
    {
        string times = lang.Times(coast.WholeSteps);
        (string ruler, string rest, string length) = (Kilometres(lang, coast.Ruler), Kilometres(lang, coast.Rest), Kilometres(lang, coast.Length));
        return coast.Rest == 0
            ? lang.Pick($"{times} {ruler} make {length}.", $"{times} {ruler} ergeben {length}.")
            : lang.Pick($"{times} {ruler} and another {rest} make {length}.", $"{times} {ruler} und ein Rest von {rest} ergeben {length}.");
    }

    /// <summary>A length with one decimal at most.</summary>
    public static string Kilometres(Lang lang, double length) => $"{lang.Format(length, "0.#")}\u00A0km";

    // Three lines of the snowflake around the triangle.
    private static Complex[] Around(int steps)
    {
        Complex[] line = LineRule.Snowflake(LineRule.SnowflakeTip).Draw(steps);
        return
        [
            .. Enumerable.Range(0, 3).SelectMany(side =>
            {
                Copy copy = Copy.OfLine(s_corners[side], s_corners[(side + 1) % 3]);
                return line.SkipLast(1).Select(copy.Of);
            }),
            s_corners[0],
        ];
    }
}

using System.Numerics;
using Fractals.Core;
using Fractals.Web.Client.Interop;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Client.Demos;

/// <summary>What the experiment "Line by line" says, and where its tip may go.</summary>
public static class Growth
{
    public const int MostForSnowflake = 6;
    public const int MostForDragon = 14;

    /// <summary>One colour for each copy, in the order of the lines. The experiments with jumps use the same.</summary>
    public static IReadOnlyList<Colour> Colours { get; } = [Colour.Arrow1, Colour.Arrow2, Colour.Arrow3, Colour.Chalk];

    private const double Visible = 0.01; // of the first line. Shorter lines are only a few pixels long

    /// <summary>
    /// In small steps, but the tip of the snowflake can be found again. The circle goes through both ends of the line. On it, the two
    /// lines of the dragon meet in a right angle and it fills an area. Further out, everything would lie on top of each other. Below the
    /// line, there would only be mirror images.
    /// </summary>
    public static Track TrackOfTheTip { get; } =
        Track.Disc(radius: 0.5, snap: 0.01, centre: 0.5, keySteps: 2, magnet: LineRule.SnowflakeTip, within: new Area(0, 0, 1, 0.5));

    /// <summary>The part of the plane that the picture needs.</summary>
    public static Area AreaOf(bool isDragon) => isDragon ? new(-0.45, -0.42, 1.3, 0.76) : new(-0.12, -0.12, 1.12, 0.64);

    /// <summary>What has happened in the last step: "Each line has become 4 smaller ones: 4 · 16 = 64."</summary>
    public static string Sentence(Lang lang, LineRule rule, int steps, int most)
    {
        if (steps == 0)
        {
            return lang.Pick("This is the start: one line from 0 to 1.", "Das ist der Start: ein Strich von 0 nach 1.");
        }

        if (steps == 1)
        {
            return lang.Pick($"The line has become {rule.Pieces} smaller ones.", $"Aus dem Strich sind {rule.Pieces} kleinere geworden.");
        }

        string calculation = $"{rule.Pieces}\u00A0·\u00A0{lang.Count(rule.Count(steps - 1))} =\u00A0{lang.Count(rule.Count(steps))}";
        if (steps < most)
        {
            return lang.Pick(
                $"Each line has become {rule.Pieces} smaller ones: {calculation}.",
                $"Aus jedem Strich sind {rule.Pieces} kleinere geworden: {calculation}.");
        }

        return rule.Longest(steps) < Visible
            ? lang.Pick($"{calculation} lines. You would hardly see any more.", $"{calculation} Striche. Mehr würdest du kaum sehen.")
            : lang.Pick($"{calculation} lines. This is the last step here.", $"{calculation} Striche. Das ist hier der letzte Schritt.");
    }
}

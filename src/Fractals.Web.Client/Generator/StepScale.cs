using Fractals.Web.Client.Localization;

namespace Fractals.Web.Client.Generator;

/// <summary>
/// The slider for the steps of the Mandelbrot family and of own formulas. On its left end, the number of steps grows with the zoom. Everywhere else, each notch makes it about
/// an eighth larger, because the way from 10 to 20 changes a picture as much as the way from 1000 to 2000.
/// </summary>
public static class StepScale
{
    // So many notches for ten times as many steps.
    private const double PerDecade = 20;

    private const int Fewest = Core.Recipes.FamilyMotif.FewestSteps, Most = Core.Recipes.FamilyMotif.MostSteps;

    /// <summary>The right end of the slider. The left end is 0.</summary>
    public static int Last { get; } = NotchOf(Most);

    /// <summary>The number of steps at a notch, or null at the left end.</summary>
    public static int? StepsAt(int notch)
    {
        if (notch <= 0)
        {
            return null;
        }

        // Two digits: 1300 instead of 1259.
        double steps = Fewest * Math.Pow(10, (notch - 1) / PerDecade), unit = Math.Pow(10, Math.Floor(Math.Log10(steps) + 1e-9) - 1);
        return (int)Math.Clamp(Math.Round(steps / unit) * unit, Fewest, Most);
    }

    /// <summary>What stands beside the slider.</summary>
    /// <param name="steps">What the visitor has chosen.</param>
    /// <param name="limit">After so many steps the picture gives up now.</param>
    /// <param name="lang">The language.</param>
    public static string Text(int? steps, int limit, Lang lang) =>
        steps is { } number ? lang.Count(number) : lang.Pick($"automatic: {lang.Count(limit)}", $"automatisch: {lang.Count(limit)}");

    /// <summary>The notch that is closest to a number of steps.</summary>
    public static int NotchOf(int? steps) => steps is { } number ? 1 + (int)Math.Round(PerDecade * Math.Log10((double)number / Fewest)) : 0;
}

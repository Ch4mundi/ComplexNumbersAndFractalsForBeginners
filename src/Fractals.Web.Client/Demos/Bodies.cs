using System.Numerics;
using Fractals.Core;
using Fractals.Web.Client.Interop;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Client.Demos;

/// <summary>What the experiments with the bodies of chapter 10 show and say.</summary>
public static class Bodies
{
    /// <summary>The highest and the lowest place of the knife. Above, it does not touch a body.</summary>
    public const double Highest = 1.3, Lowest = -1.3;

    /// <summary>After so many steps, a path counts as staying in a Julia body.</summary>
    public const int JuliaSteps = 40;

    /// <summary>Gold where a path comes close to 0, then white, and blue where it stays far away.</summary>
    public static Colouring BulbColours { get; } = new(Palette.Classic, Density: -0.45, Shift: 0.72);

    /// <summary>The same for Julia bodies. With the numbers of this chapter, their paths come close to 0 more often.</summary>
    public static Colouring JuliaColours { get; } = new(Palette.Classic, Density: -0.42, Shift: 0.66);

    /// <summary>From here on, the Mandelbrot set can be recognised at the cut.</summary>
    private const int StepsForMandelbrot = 12;

    /// <summary>The numbers c for the Julia body: round, a chain of pearls on the number line, the rabbit with ears, and a tree of spirals.</summary>
    public static readonly IReadOnlyList<Complex> Numbers = [0, -1, new(-0.12, 0.75), new(0.28, 0.53)];

    /// <summary>What there is to see of the Mandelbulb.</summary>
    public static string Bulb(Lang lang, int power, int steps, double knife) => (power, steps, knife) switch
    {
        (2, >= StepsForMandelbrot, 0) => lang.Pick(
            "The knife cuts at height 0. The cut face is the Mandelbrot set.",
            "Das Messer schneidet auf der Höhe 0. Die Schnittfläche ist die Mandelbrot-Menge."),
        (2, _, 0) => lang.Pick(
            "The knife cuts at height 0. With more steps, the cut face becomes the Mandelbrot set.",
            "Das Messer schneidet auf der Höhe 0. Mit mehr Schritten wird die Schnittfläche zur Mandelbrot-Menge."),
        (_, _, 0) => lang.Pick(
            $"The knife cuts at height 0. The cut face shows the flat picture for z{Raised(power)} + c.",
            $"Das Messer schneidet auf der Höhe 0. Die Schnittfläche zeigt das flache Bild zu z{Raised(power)} + c."),
        (2, _, _) => lang.Pick(
            "With the power 2, the body looks smeared, as if someone had wiped over it.",
            "Mit der Potenz 2 sieht der Körper verwischt aus, als hätte jemand darübergestrichen."),
        (3, _, _) => lang.Pick(
            "With the power 3, the same pattern comes twice around the upright axis.",
            "Mit der Potenz 3 kommt dasselbe Muster rings um die senkrechte Achse zweimal."),
        _ => lang.Pick(
            $"With the power {power}, the same pattern comes {lang.Times(power - 1)} around the upright axis.",
            $"Mit der Potenz {power} kommt dasselbe Muster rings um die senkrechte Achse {lang.Times(power - 1)}."),
    };

    /// <summary>What there is to see of the Julia body.</summary>
    public static string Julia(Lang lang, Complex c, double knife)
    {
        string cut = knife switch
        {
            Highest => lang.Pick("This is the whole body for this c.", "Das ist der ganze Körper zu diesem c."),
            0 => lang.Pick("The cut face is the Julia set for this c.", "Die Schnittfläche ist die Julia-Menge zu diesem c."),
            _ => lang.Pick("The knife does not cut at height 0, so this is not the Julia set.", "Das Messer schneidet nicht auf der Höhe 0, deshalb ist das nicht die Julia-Menge."),
        };
        return JuliaSet.StepsUntilZeroFlees(Family.Mandelbrot, c) is null
            ? cut
            : lang.Pick(
                $"This c lies outside of the black. You see what is left after {JuliaSteps} steps, and every further step takes some of it away.",
                $"Dieses c liegt außerhalb der schwarzen Fläche. Du siehst, was nach {JuliaSteps} Schritten übrig ist, und jeder weitere nimmt etwas davon weg.");
    }

    /// <summary>What stands beside the slider for the knife.</summary>
    public static string Height(Lang lang, double knife) =>
        knife == Highest ? lang.Pick("cuts nothing", "schneidet nichts ab") : lang.Pick($"height {lang.Format(knife, "0.00")}", $"Höhe {lang.Format(knife, "0.00")}");

    /// <summary>The height for <see cref="BodyRule.Knife"/>. At its highest place, the knife lies beside the body.</summary>
    public static double Cut(double knife) => knife == Highest ? BodyRule.NoKnife : knife;

    /// <summary>The height without the rounding errors of a slider, so that 0 is really 0.</summary>
    public static double Snapped(double knife) => Math.Round(knife, 2) + 0.0;

    // z⁸
    private static string Raised(int power) => string.Concat(power.ToString(System.Globalization.CultureInfo.InvariantCulture).Select(digit => "⁰¹²³⁴⁵⁶⁷⁸⁹"[digit - '0']));
}

using System.Numerics;
using Fractals.Web.Client.Interop;

namespace Fractals.Web.Client.Demos;

/// <summary>An arrow from 0 to a number, with a name at its point such as "z" or "z + w".</summary>
public readonly record struct NamedArrow(string Label, Complex Place, Colour Colour)
{
    private const double SameDirection = 10 * Math.PI / 180;
    private const double Beside = 0.65; // of a square, from the point of the arrow to the middle of its name

    /// <summary>
    /// Draws a few arrows that may lie on top of each other, and replaces those of the last time. The longest one lies at the bottom,
    /// so that a shorter one in the same direction can be seen. Arrows that end at the same place share one name. If a longer arrow
    /// goes on in the same direction, the name stands beside the point, and not on the longer arrow.
    /// </summary>
    public static void Draw(Interop.Plane plane, params ReadOnlySpan<NamedArrow> arrows)
    {
        // They have to go first: what is replaced keeps its layer.
        for (int i = 0; i < arrows.Length; i++)
        {
            plane.Remove($"arrow {i}");
            plane.Remove($"name {i}");
        }

        int count = 0;
        foreach ((string label, bool isBeside, NamedArrow arrow) in Arrange(arrows))
        {
            plane.DrawArrow($"arrow {count}", 0, arrow.Place, arrow.Colour, isBeside ? "" : label);
            if (isBeside && label != "")
            {
                Complex left = Complex.ImaginaryOne * arrow.Place / arrow.Place.Magnitude;
                plane.DrawLabel($"name {count}", arrow.Place + Beside * left, label, arrow.Colour, hasDot: false);
            }

            count++;
        }
    }

    /// <summary>The arrows from the bottom to the top, and what is written at each of them, for example "z = w" at the upper one of two.</summary>
    public static IReadOnlyList<(string Label, bool IsBeside, NamedArrow Arrow)> Arrange(params ReadOnlySpan<NamedArrow> arrows)
    {
        NamedArrow[] all = arrows.ToArray();
        return
        [
            .. all.GroupBy(arrow => (Math.Round(arrow.Place.Real, 9), Math.Round(arrow.Place.Imaginary, 9)))
                .OrderByDescending(same => Math.Round(same.First().Place.Magnitude, 9))
                .SelectMany(same => same.Select((arrow, i) => (
                    i == same.Count() - 1 ? string.Join(" = ", same.Select(other => other.Label).Where(label => label != "")) : "",
                    all.Any(other => GoesOn(arrow.Place, other.Place)),
                    arrow))),
        ];
    }

    // True if the other arrow leads further in the same direction, or almost.
    private static bool GoesOn(Complex place, Complex other) =>
        place != Complex.Zero && other.Magnitude > place.Magnitude + 1e-9 && Math.Abs((other / place).Phase) < SameDirection;
}

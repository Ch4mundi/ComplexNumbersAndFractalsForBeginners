using System.Numerics;
using Fractals.Core;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Client.Demos;

/// <summary>
/// The path from 0 for a c that is a little larger than 0.25. It has to pass the gap at 0.5, where its steps become tiny, and somebody
/// watches it from the side.
/// </summary>
/// <remarks>
/// With w for the distance from 0.5 and e for c - 0.25, one step is w² + e. Somebody at the distance r = √e, who looks at the path at the
/// angle a, sees w = r · tan a, and there a movement by r² + w² turns the look by r. So all steps in the gap turn it by the same angle r. From
/// far on one side to far on the other it is half a turn, which is π, and the path takes about π / r steps.
/// </remarks>
public sealed class Gap
{
    private readonly double[] _places; // of each stop, with 0.5 as the middle and the distance of the watcher as the unit

    private Gap(double c, double distance)
    {
        (C, Distance) = (c, distance);
        List<double> places = [-0.5 / distance];
        double excess = distance * distance;
        for (double w = -0.5; 0.5 + w <= Escape.Radius;)
        {
            w += w * w + excess;
            places.Add(w / distance);
        }

        _places = [.. places];
    }

    /// <summary>Each is a hundred times closer to 0.25 than the one before.</summary>
    public static IReadOnlyList<Gap> All { get; } = [new(0.26, 0.1), new(0.2501, 0.01), new(0.250001, 0.001)];

    /// <summary>Where the watcher stands in the drawing.</summary>
    public static Complex Watcher { get; } = new(0, -1);

    /// <summary>The radius of the half circle around the watcher in the drawing. Its size does not matter, but it must not touch the path.</summary>
    public const double Radius = 0.85;

    /// <summary>The number that is added in every step.</summary>
    public double C { get; }

    /// <summary>How far the watcher stands beside the path: the root of what c has more than 0.25.</summary>
    public double Distance { get; }

    /// <summary>After so many steps the path is further away than 2.</summary>
    public int Steps => _places.Length - 1;

    /// <summary>Where a stop lies in the drawing. For each c it shows the gap ten times larger than for the one before.</summary>
    public Complex Stop(int step) => _places[step];

    /// <summary>Where the look to this stop meets the half circle around the watcher.</summary>
    public Complex Look(int step) => Watcher + Radius / (Stop(step) - Watcher).Magnitude * (Stop(step) - Watcher);

    /// <summary>The number in the plane that belongs to a place in the drawing.</summary>
    public double NumberAt(double place) => Math.Round(0.5 + place * Distance, 6);

    public string Number(Lang lang) => lang.Format(C, "0.######");

    public string Sentence(Lang lang) => lang.Pick(
        $"After {lang.Count(Steps)} steps, the path is further away than 2.",
        $"Nach {lang.Count(Steps)} Schritten ist der Weg weiter weg als 2.");
}

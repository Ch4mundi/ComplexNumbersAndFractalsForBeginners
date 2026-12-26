using Fractals.Core;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Client.Demos;

/// <summary>The way down into the Mandelbrot set, to a place where the whole shape can be seen again after 10 trillion times.</summary>
public static class Dive
{
    private const double SecondsPerDoubling = 0.45;
    private const double Shortest = 1;

    // The thickness of a hair in metres.
    private const double Hair = 0.00007;

    /// <summary>
    /// The middle of a tiny copy of the set in the valley between heart and circle. There, the path from 0 is a loop of 288 stops.
    /// Of 480 such places, this one has the most beautiful way down.
    /// </summary>
    public static (TwoDoubles X, TwoDoubles Y) Bottom { get; } =
        (new TwoDoubles(-0.743440052738626, 5.031054997452536E-18), new TwoDoubles(0.13111978957418205, 8.094756828764373E-18));

    /// <summary>How often everything is enlarged at the places where the visitor can stop.</summary>
    public static IReadOnlyList<double> Zooms { get; } = [40, 1_000, 200_000, 1.5e9, 1.2e12, View.DeepestZoom];

    /// <summary>What can be seen at each of these places.</summary>
    public static IReadOnlyList<string> Names(Lang lang) => lang.Pick<IReadOnlyList<string>>(
        ["Valley", "Seahorse tail", "Spiral", "Two eyes", "Wreath", "Bottom"],
        ["Tal", "Seepferdchenschwanz", "Spirale", "Zwei Augen", "Kranz", "Grund"]);

    /// <summary>Where a flight begins: here, or at the beginning if the way down cannot be seen from here.</summary>
    /// <param name="view">What is seen now.</param>
    /// <param name="home">The view at the beginning.</param>
    public static View Start(View view, View home)
    {
        (double right, double up) = Offset(view);
        return Math.Max(Math.Abs(right), Math.Abs(up)) < 0.5 ? view : home;
    }

    /// <summary>What is seen on the way.</summary>
    /// <param name="start">Where the flight begins.</param>
    /// <param name="width">The width of the view at its end.</param>
    /// <param name="share">How much of the way is done, from 0 to 1.</param>
    /// <remarks>Every second enlarges by the same factor, and the destination moves evenly to the middle of the picture.</remarks>
    public static View On(View start, double width, double share)
    {
        (double right, double up) = Offset(start);
        double now = share >= 1 ? width : start.Width * Math.Pow(width / start.Width, share);
        double rest = (1 - share) * now;
        return new View(Bottom.X + right * rest, Bottom.Y + up * rest, now);
    }

    /// <summary>How long the flight takes.</summary>
    public static double Seconds(View start, double width) =>
        Math.Max(Shortest, SecondsPerDoubling * Math.Abs(Math.Log2(width / start.Width)));

    /// <summary>What the zoom means: how thick a hair would be.</summary>
    /// <param name="lang">The language of the page.</param>
    /// <param name="zoom">How often everything is enlarged.</param>
    public static string Sentence(Lang lang, double zoom)
    {
        double thickness = Hair * zoom;
        string length = thickness switch
        {
            < 0.01 => $"{TwoDigits(lang, 1000 * thickness)}\u00A0mm",
            < 1 => $"{TwoDigits(lang, 100 * thickness)}\u00A0cm",
            < 1000 => $"{TwoDigits(lang, thickness)}\u00A0m",
            _ => $"{TwoDigits(lang, thickness / 1000)}\u00A0km",
        };
        return lang.Pick($"Enlarged like this, a hair would be about {length} thick.", $"So stark vergrößert wäre ein Haar etwa {length} dick.");
    }

    // 7 cm and not 7.0 cm: nobody measures hairs so exactly.
    private static string TwoDigits(Lang lang, double value)
    {
        double unit = Math.Pow(10, Math.Floor(Math.Log10(value)) - 1);
        double rounded = Math.Round(value / unit) * unit;
        return rounded < 100 ? lang.Format(rounded, "0.####") : lang.Count((long)Math.Round(rounded));
    }

    // How far the middle of the view is away from the way down, in widths of the view.
    private static (double Right, double Up) Offset(View view) => ((view.X - Bottom.X).High / view.Width, (view.Y - Bottom.Y).High / view.Width);
}

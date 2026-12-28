using System.Globalization;

namespace Fractals.Core;

/// <summary>A circle of colours. Its end goes over into its beginning, so that it can be repeated without an edge.</summary>
/// <remarks>
/// Between two colours, brightness changes evenly as the eye sees it, in the colour space OKLab by Björn Ottosson. In plain
/// RGB, the middle between blue and yellow would be a dull grey. All palettes also work for people who confuse red and green.
/// </remarks>
public sealed class Palette : IEquatable<Palette>
{
    /// <summary>With fewer colours there would be nothing to repeat.</summary>
    public const int FewestColours = 2;

    /// <summary>With more colours nobody could tell any more where one ends.</summary>
    public const int MostColours = 6;

    private readonly (double Position, Lab Colour)[] _stops;
    private IReadOnlyList<Palette>? _forSolutions;
    private Palette? _forACloud;

    private Palette(string key, params (double Position, string Colour)[] stops)
        : this(key, [.. stops.Select(stop => (stop.Position, Lab.Parse(stop.Colour)))])
    {
    }

    private Palette(string key, (double Position, Lab Colour)[] stops) => (Key, _stops) = (key, stops);

    /// <summary>Night blue, white and amber, similar to the first famous pictures.</summary>
    public static Palette Classic { get; } = new("classic", (0, "#0a1445"), (0.2, "#2b74cf"), (0.42, "#f1f6ee"), (0.62, "#f3a01f"), (0.82, "#4a1a0c"));

    /// <summary>From glowing coals to a bright flame.</summary>
    public static Palette Embers { get; } = new("embers", (0, "#1c0a12"), (0.25, "#8c1722"), (0.45, "#ea5a1c"), (0.65, "#ffd569"), (0.78, "#fff6dd"), (0.9, "#9a4a33"));

    /// <summary>Deep water, shallow water and sand.</summary>
    public static Palette Lagoon { get; } = new("lagoon", (0, "#05212d"), (0.25, "#0d7379"), (0.45, "#74d4b4"), (0.6, "#f4f5d6"), (0.8, "#2f86a8"));

    /// <summary>Violet, pink and pale rose.</summary>
    public static Palette Blossom { get; } = new("blossom", (0, "#1b1038"), (0.25, "#6e2c95"), (0.45, "#e55c9c"), (0.62, "#ffdccf"), (0.82, "#7f77dd"));

    /// <summary>Only brightness, no colour, so it works for everybody.</summary>
    public static Palette Chalk { get; } = new("chalk", (0, "#15171b"), (0.5, "#f7f7f3"));

    /// <summary>All palettes, in the order in which they are offered.</summary>
    public static IReadOnlyList<Palette> All { get; } = [Classic, Embers, Lagoon, Blossom, Chalk];

    /// <summary>So many solutions of a Newton picture have a colour of their own.</summary>
    public const int MostSolutions = 5;

    // Yellow, blue and pink are the rings of chapter 8. The generator goes on with green and white. This green differs from the pink also for
    // people who cannot tell red from green.
    private static readonly Palette[] s_rings =
    [
        new("solution-1", (0, "#ffe2a3"), (0.18, "#ffc043"), (0.45, "#9c6410"), (0.75, "#1d1404"), (0.96, "#1d1404")),
        new("solution-2", (0, "#b4d8ff"), (0.18, "#58a9f8"), (0.45, "#1f5a9e"), (0.75, "#071526"), (0.96, "#071526")),
        new("solution-3", (0, "#ffbad1"), (0.18, "#f2709c"), (0.45, "#96305a"), (0.75, "#220a14"), (0.96, "#220a14")),
        new("solution-4", (0, "#a9e6b6"), (0.18, "#3aa655"), (0.45, "#175c2c"), (0.75, "#05190b"), (0.96, "#05190b")),
        new("solution-5", (0, "#ffffff"), (0.18, "#e4e4de"), (0.45, "#82827d"), (0.75, "#181817"), (0.96, "#181817")),
    ];

    /// <summary>
    /// One for each solution in a Newton picture, bright beside the solution and darker with every step. For <see cref="Classic"/> they are
    /// yellow, blue and pink like the rings in chapter 8. The other palettes take five of their own colours that differ as much as possible. If the
    /// visitor has chosen the colours, the first one belongs to the first solution, and so on.
    /// </summary>
    public IReadOnlyList<Palette> ForSolutions => _forSolutions ??= this == Classic ? s_rings : [.. Different(MostSolutions).Select(FromBrightToDark)];

    /// <summary>For pictures that count hits: black where nothing is hit, and the brighter, the more hits there are.</summary>
    public static IReadOnlyList<Palette> ForClouds { get; } =
    [
        new("cloud-1", (0, "#000000"), (0.08, "#1d0f08"), (0.4, "#8f4310"), (0.68, "#f3a01f"), (Brightest, "#fff6dc")),
        new("cloud-2", (0, "#000000"), (0.08, "#081426"), (0.4, "#1c5095"), (0.68, "#58a9f8"), (Brightest, "#f0f8ff")),
        new("cloud-3", (0, "#000000"), (0.08, "#210a17"), (0.4, "#8a2a5b"), (0.68, "#f2709c"), (Brightest, "#fff0f4")),
        new("cloud-4", (0, "#000000"), (0.08, "#061a1b"), (0.4, "#0d6a6c"), (0.68, "#57cbb0"), (Brightest, "#f4fbe9")),
        new("cloud-5", (0, "#000000"), (0.08, "#15171b"), (Brightest, "#f7f7f3")),
    ];

    /// <summary>
    /// This palette for a picture that counts hits. Each of the known ones has its own in <see cref="ForClouds"/>. If the visitor has chosen the
    /// colours, they follow each other from the darkest to the brightest one, after black.
    /// </summary>
    public Palette ForACloud => _forACloud ??= Key switch
    {
        "classic" => ForClouds[0],
        "embers" => new("cloud-6", (0, "#000000"), (0.08, "#1c0a12"), (0.4, "#8c1722"), (0.68, "#ea5a1c"), (Brightest, "#ffe9a8")),
        "lagoon" => ForClouds[3],
        "blossom" => ForClouds[2],
        "chalk" => ForClouds[4],
        _ => new("cloud-own",
        [
            (0, new Lab(0, 0, 0)),
            .. _stops.OrderBy(stop => stop.Colour.Brightness).Select((stop, i) => (Brightest * (i + 1) / _stops.Length, stop.Colour)),
        ]),
    };

    /// <summary>True if the visitor has chosen the colours.</summary>
    public bool IsOwn => !All.Contains(this);

    /// <summary>The colours that are given, without those between them.</summary>
    public IReadOnlyList<(byte Red, byte Green, byte Blue)> Colours => [.. _stops.Select(stop => stop.Colour.ToRgb())];

    /// <summary>The place of the brightest colour in the palettes for clouds. Beyond it, they would begin again with black.</summary>
    public const double Brightest = 0.95;

    /// <summary>The place of the brightest colour in the palettes for solutions. Before it, the graphics card would mix in the darkest one.</summary>
    public const double BrightestOfSolution = 0.001;

    /// <summary>The place of the darkest colour in the palettes for solutions. Beyond it, they would begin again with the brightest one.</summary>
    public const double Darkest = 0.95;

    /// <summary>A short name for addresses. For <see cref="Of"/> it consists of the colours: "0a1445-2b74cf-f1f6ee".</summary>
    public string Key { get; }

    /// <summary>A palette of the visitor's own colours. They follow each other at equal distances.</summary>
    /// <param name="colours">From <see cref="FewestColours"/> to <see cref="MostColours"/>.</param>
    public static Palette Of(params IReadOnlyList<(byte Red, byte Green, byte Blue)> colours)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(colours.Count, FewestColours, nameof(colours));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(colours.Count, MostColours, nameof(colours));
        string[] texts = [.. colours.Select(colour => $"{colour.Red:x2}{colour.Green:x2}{colour.Blue:x2}")];
        return new Palette(string.Join('-', texts), [.. texts.Select((text, i) => ((double)i / texts.Length, $"#{text}"))]);
    }

    /// <summary>The palette with this <see cref="Key"/>, or null. The key may come from a link, and so from anyone.</summary>
    public static Palette? Find(string key)
    {
        if (All.FirstOrDefault(palette => palette.Key == key) is { } known)
        {
            return known;
        }

        string[] texts = key.Split('-');
        return texts.Length is >= FewestColours and <= MostColours && texts.All(text => text.Length == 6 && text.All(char.IsAsciiHexDigit))
            ? Of([.. texts.Select(Convert.FromHexString).Select(rgb => (rgb[0], rgb[1], rgb[2]))])
            : null;
    }

    /// <summary>True for two palettes with the same colours.</summary>
    public bool Equals(Palette? other) => other is not null && other.Key == Key;

    public override bool Equals(object? obj) => Equals(obj as Palette);

    public override int GetHashCode() => Key.GetHashCode(StringComparison.Ordinal);

    /// <summary>Where on the circle the given colours lie, from 0 to 1.</summary>
    public IEnumerable<double> Positions => _stops.Select(stop => stop.Position);

    /// <summary>The colour at a place on the circle. 0.3, 1.3 and -0.7 are the same place.</summary>
    public (byte Red, byte Green, byte Blue) At(double position) => LabAt(position).ToRgb();

    private Lab LabAt(double position)
    {
        position -= Math.Floor(position);
        int next = Array.FindIndex(_stops, stop => stop.Position > position);
        (double from, Lab before) = _stops[next < 0 ? ^1 : next - 1]; // the first position is always 0
        (double to, Lab after) = next < 0 ? (1, _stops[0].Colour) : _stops[next];
        return before.Towards(after, (position - from) / (to - from));
    }

    // Colours of this palette, each as different as possible from all those before it. So the first solutions keep their colours when another
    // one comes. The darkest colour of the palette becomes bright enough for a ring on the picture.
    private List<Lab> Different(int count)
    {
        const int Places = 60;
        const double Dimmest = 0.58, Whitest = 0.97, ClearlyDifferent = 0.12;
        Lab[] all = [.. Enumerable.Range(0, Places).Select(i => LabAt((double)i / Places))];
        (double least, double most) = (all.Min(colour => colour.Brightness), all.Max(colour => colour.Brightness));
        double stretch = most > least ? (Whitest - Dimmest) / (most - least) : 0;
        Lab[] offered = [.. all.Select(colour => colour with { Brightness = Dimmest + stretch * (colour.Brightness - least) })];
        List<Lab> chosen = [];
        while (chosen.Count < count)
        {
            // What the visitor has chosen comes first, unless nobody could tell it from a colour before it.
            Lab? own = IsOwn && chosen.Count < _stops.Length ? Bright(_stops[chosen.Count].Colour) : null;
            chosen.Add(own is { } colour && chosen.All(before => colour.DifferenceTo(before) > ClearlyDifferent)
                ? colour
                : offered.MaxBy(other => chosen.Count == 0 ? other.Colourfulness : chosen.Min(other.DifferenceTo)));
        }

        return chosen;

        static Lab Bright(Lab colour) => colour with { Brightness = Math.Max(Dimmest, colour.Brightness) };
    }

    // As s_rings, for any colour.
    private static Palette FromBrightToDark(Lab colour, int i)
    {
        Lab dark = colour.With(0.18, 0.25);
        return new Palette($"solution-{i + 1}", [(0, colour.Towards(new Lab(1, 0, 0), 0.5)), (0.18, colour), (0.45, colour.With(0.62, 0.9)), (0.75, dark), (0.96, dark)]);
    }

    /// <summary>The whole circle as a strip for the graphics card: red, green, blue and 255 of each colour.</summary>
    /// <param name="count">How many colours.</param>
    public byte[] Strip(int count)
    {
        var strip = new byte[4 * count];
        for (int i = 0; i < count; i++)
        {
            (strip[4 * i], strip[4 * i + 1], strip[4 * i + 2]) = At((double)i / count);
            strip[4 * i + 3] = 255;
        }

        return strip;
    }

    // Brightness, and how much the colour tends to red or green and to yellow or blue.
    private readonly record struct Lab(double Brightness, double RedGreen, double YellowBlue)
    {
        public static Lab Parse(string text)
        {
            int rgb = int.Parse(text.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            (double r, double g, double b) = (ToLight(rgb >> 16), ToLight((rgb >> 8) & 255), ToLight(rgb & 255));
            double l = Math.Cbrt(0.4122214708 * r + 0.5363325363 * g + 0.0514459929 * b);
            double m = Math.Cbrt(0.2119034982 * r + 0.6806995451 * g + 0.1073969566 * b);
            double s = Math.Cbrt(0.0883024619 * r + 0.2817188376 * g + 0.6299787005 * b);
            return new Lab(
                0.2104542553 * l + 0.7936177850 * m - 0.0040720468 * s,
                1.9779984951 * l - 2.4285922050 * m + 0.4505937099 * s,
                0.0259040371 * l + 0.7827717662 * m - 0.8086757660 * s);
        }

        public double Colourfulness => double.Hypot(RedGreen, YellowBlue);

        // The difference between red and green counts little, because not everybody sees it.
        public double DifferenceTo(Lab other) => Math.Sqrt(
            Math.Pow(Brightness - other.Brightness, 2) + Math.Pow(0.4 * (RedGreen - other.RedGreen), 2) + Math.Pow(YellowBlue - other.YellowBlue, 2));

        // Darker and paler: both are shares of what is there now.
        public Lab With(double brightness, double colourfulness) =>
            new(brightness * Brightness, colourfulness * RedGreen, colourfulness * YellowBlue);

        public Lab Towards(Lab other, double share) => new(
            Brightness + share * (other.Brightness - Brightness),
            RedGreen + share * (other.RedGreen - RedGreen),
            YellowBlue + share * (other.YellowBlue - YellowBlue));

        public (byte, byte, byte) ToRgb()
        {
            double l = Math.Pow(Brightness + 0.3963377774 * RedGreen + 0.2158037573 * YellowBlue, 3);
            double m = Math.Pow(Brightness - 0.1055613458 * RedGreen - 0.0638541728 * YellowBlue, 3);
            double s = Math.Pow(Brightness - 0.0894841775 * RedGreen - 1.2914855480 * YellowBlue, 3);
            return (
                ToByte(4.0767416621 * l - 3.3077115913 * m + 0.2309699292 * s),
                ToByte(-1.2684380046 * l + 2.6097574011 * m - 0.3413193965 * s),
                ToByte(-0.0041960863 * l - 0.7034186147 * m + 1.7076147010 * s));
        }

        // The numbers in "#2b74cf" are not proportional to the light of the screen.
        private static double ToLight(int value)
        {
            double share = value / 255.0;
            return share <= 0.04045 ? share / 12.92 : Math.Pow((share + 0.055) / 1.055, 2.4);
        }

        private static byte ToByte(double light)
        {
            light = Math.Clamp(light, 0, 1);
            return (byte)Math.Round(255 * (light <= 0.0031308 ? 12.92 * light : 1.055 * Math.Pow(light, 1 / 2.4) - 0.055));
        }
    }
}

using System.Numerics;
using Fractals.Core;
using Fractals.Web.Client.Interop;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Client.Demos;

/// <summary>The words and numbers of "Closer and closer" (<see cref="CloserDemo"/>).</summary>
public static class Closer
{
    /// <summary>So many times larger with each press.</summary>
    public const double Factor = 5;

    /// <summary>
    /// So many times in a row. Of the jumps, ever fewer land in the picture: at the second time about one in
    /// 750. After a third one, it would take minutes until something can be seen.
    /// </summary>
    public const int Deepest = 2;

    // From here on, the share of the jumps that land in the picture is known well enough for two digits.
    private const long EnoughHits = 2_000;
    private const int EnoughJumps = 3_000_000;

    /// <summary>A cloud that is a fractal: its lines consist of lines.</summary>
    public static Attractor Ribbon { get; } = new(AttractorRule.Clifford, 1.6, -0.6, -1.2, 1.6);

    /// <summary>Where the ring is at first: on the uppermost line.</summary>
    public static Complex Place { get; } = new(0.69, 1.83);

    /// <summary>The part of the plane that holds the whole ribbon, with a little space around it.</summary>
    public static Area Frame { get; } = new(-2.03, -0.65, 2.13, 2.48);

    /// <summary>What a picture of this size shows at the beginning.</summary>
    public static View Whole(PictureSize size) => Clouds.ViewOf(Frame, size);

    /// <summary>The view around the ring, one level deeper.</summary>
    public static View Around(Complex ring, View view) => new(ring.Real, ring.Imaginary, view.Width / Factor);

    /// <summary>So many jumps make a smooth picture. The deeper it is, the more it takes.</summary>
    public static int Most(int level) => level < Deepest ? Clouds.Most : 4 * Clouds.Most;

    /// <summary>What the visitor sees.</summary>
    /// <param name="lang">The language of the page.</param>
    /// <param name="level">How often the visitor has looked closer.</param>
    /// <param name="jumps">How often the point has jumped.</param>
    /// <param name="hits">How often it landed in the picture.</param>
    public static string Sentence(Lang lang, int level, long jumps, long hits)
    {
        if (level == 0)
        {
            return lang.Pick("This is the whole picture. The ring marks the place that you can enlarge.",
                "Das ist das ganze Bild. Der Ring markiert die Stelle, die du vergrößern kannst.");
        }

        string larger = lang.Times(Math.Pow(Factor, level));
        if (hits < EnoughHits)
        {
            return jumps < EnoughJumps
                ? lang.Pick($"Everything is now {larger} as large.", $"Alles ist jetzt {larger} so groß.")
                : lang.Pick("The point hardly ever lands here, or never. Go back and choose a place on a line.",
                    "Hier landet der Punkt so gut wie nie. Geh zurück und wähl eine Stelle auf einer Linie.");
        }

        string share = lang.Rough((double)jumps / hits);
        return lang.Pick($"Everything is now {larger} as large. Of {share} jumps, only one still lands in this picture.",
            $"Alles ist jetzt {larger} so groß. Von {share} Sprüngen landet nur noch einer in diesem Bild.");
    }
}

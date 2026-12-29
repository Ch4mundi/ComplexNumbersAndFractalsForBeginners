using System.Numerics;
using System.Runtime.CompilerServices;

namespace Fractals.Core;

/// <summary>How bright a pixel becomes from its hits.</summary>
public enum Tone
{
    /// <summary>Ten times as many hits always make it brighter by the same amount. So thin veils and bright edges can be seen together.</summary>
    Veils,

    /// <summary>Twice as many hits are twice as bright. What is hit everywhere stays dark.</summary>
    Glow,

    /// <summary>Hit is bright, and not hit is dark. Nothing is counted.</summary>
    HitOrNot,
}

/// <summary>Turns a picture that counts hits into colours, like a photo that is developed.</summary>
/// <remarks>
/// The brightest colour belongs to a number of hits that only one pixel in a thousand exceeds. So the picture looks the same after one and
/// after a hundred million hits, only smoother, and a few pixels with very many hits do not make all others dark.
/// </remarks>
public static class Exposure
{
    // Numbers of hits are sorted into classes: up to 127 each has its own, and from then on there are 64 for each doubling.
    private const int Bits = 6;
    private const int Classes = (31 - Bits + 1) << Bits;

    private const double Exceeding = 0.001;
    private const double Below = 0.02;

    // Enough to know what is bright in this picture. Looking at every pixel would take as long as colouring it.
    private const int Sampled = 60_000;

    /// <summary>Colours one picture.</summary>
    /// <param name="map">The hits.</param>
    /// <param name="shades">The colours, dark at 0 and bright at <see cref="Palette.Brightest"/>.</param>
    /// <param name="tone">How bright a pixel becomes.</param>
    /// <param name="pixels">Gets one number for each pixel, with red in the lowest eight bits, then green, blue and 255.</param>
    /// <param name="strength">2 makes everything twice as bright.</param>
    /// <param name="fog">So much is added everywhere, also where nothing has been hit. Below 0, thin veils disappear.</param>
    public static void Develop(HitMap map, Palette shades, Tone tone, Span<int> pixels, double strength = 1, double fog = 0) =>
        Of(map, shades, tone, strength, fog).All(pixels);

    /// <summary>Lays three pictures over each other: one gives the red, one the green, and one the blue.</summary>
    /// <param name="red">The hits for red.</param>
    /// <param name="green">The hits for green.</param>
    /// <param name="blue">The hits for blue.</param>
    /// <param name="tone">How bright each of the three becomes.</param>
    /// <param name="pixels">As in <see cref="Develop"/>.</param>
    /// <param name="strength">As in <see cref="Develop"/>.</param>
    /// <param name="fog">As in <see cref="Develop"/>.</param>
    public static void DevelopThree(HitMap red, HitMap green, HitMap blue, Tone tone, Span<int> pixels, double strength = 1, double fog = 0) =>
        OfThree(red, green, blue, tone, strength, fog).All(pixels);

    /// <summary>The same as <see cref="Develop"/>, for a picture that is coloured in parts. It must not get any more hits until then.</summary>
    public static Development Of(HitMap map, Palette shades, Tone tone, double strength, double fog)
    {
        double[] brightness = Brightness(map.Counts, tone);
        var colours = new int[Classes];
        for (int i = 0; i < Classes; i++)
        {
            (byte red, byte green, byte blue) = shades.At(Math.Clamp(strength * brightness[i] + fog, 0, 1) * Palette.Brightest);
            colours[i] = red | green << 8 | blue << 16 | 255 << 24;
        }

        return new Development(map.Size, (first, pixels) => Paint(map.Counts.Slice(first, pixels.Length), colours, pixels));
    }

    /// <summary>The same as <see cref="DevelopThree"/>, for a picture that is coloured in parts. It must not get any more hits until then.</summary>
    public static Development OfThree(HitMap red, HitMap green, HitMap blue, Tone tone, double strength, double fog)
    {
        int[] reds = Shades(red, 0), greens = Shades(green, 8), blues = Shades(blue, 16);
        return new Development(red.Size, (first, pixels) =>
        {
            int count = pixels.Length;
            Paint(red.Counts.Slice(first, count), reds, green.Counts.Slice(first, count), greens, blue.Counts.Slice(first, count), blues, pixels);
        });

        int[] Shades(HitMap map, int shift) =>
            [.. Brightness(map.Counts, tone).Select(value => (int)Math.Round(255 * Math.Clamp(strength * value + fog, 0, 1)) << shift)];
    }

    private static void Paint(ReadOnlySpan<int> counts, int[] colours, Span<int> pixels)
    {
        for (int i = 0; i < counts.Length; i++)
        {
            pixels[i] = colours[ClassOf(counts[i])];
        }
    }

    private static void Paint(ReadOnlySpan<int> r, int[] reds, ReadOnlySpan<int> g, int[] greens, ReadOnlySpan<int> b, int[] blues, Span<int> pixels)
    {
        for (int i = 0; i < r.Length; i++)
        {
            pixels[i] = reds[ClassOf(r[i])] | greens[ClassOf(g[i])] | blues[ClassOf(b[i])] | 255 << 24;
        }
    }

    // For each class the brightness from 0 to 1.
    private static double[] Brightness(ReadOnlySpan<int> counts, Tone tone)
    {
        var brightness = new double[Classes];
        (double dark, double bright) = tone == Tone.HitOrNot ? (0, 1) : Range(counts, tone);
        for (int i = 1; i < Classes; i++)
        {
            double hits = FirstOf(i);
            brightness[i] = tone switch
            {
                Tone.Veils => Math.Min(1, Math.Log(1 + hits) / Math.Log(1 + bright)),
                Tone.Glow => Math.Clamp((hits - dark) / (bright - dark), 0, 1),
                _ => 1,
            };
        }

        return brightness;
    }

    // So many hits are dark, and so many are as bright as possible.
    private static (double Dark, double Bright) Range(ReadOnlySpan<int> counts, Tone tone)
    {
        var pixels = new int[Classes];
        int all = 0;
        for (int i = 0; i < counts.Length; i += Math.Max(1, counts.Length / Sampled))
        {
            // Around an attractor there is much that is never hit. That must not decide how bright its veils are.
            if (counts[i] > 0 || tone == Tone.Glow)
            {
                pixels[ClassOf(counts[i])]++;
                all++;
            }
        }

        double bright = Math.Max(1, Reaching(pixels, all * (1 - Exceeding)));
        double dark = Reaching(pixels, all * Below);
        return (dark < bright ? dark : 0, bright);
    }

    // The number of hits that so many pixels do not exceed.
    private static double Reaching(int[] pixels, double share)
    {
        int seen = 0;
        for (int i = 0; i < Classes; i++)
        {
            seen += pixels[i];
            if (seen > 0 && seen >= share)
            {
                return FirstOf(i);
            }
        }

        return 0;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int ClassOf(int hits)
    {
        if (hits < 1 << Bits)
        {
            return hits;
        }

        int doublings = 31 - BitOperations.LeadingZeroCount((uint)hits) - Bits;
        return (doublings << Bits) + (hits >> doublings);
    }

    private static double FirstOf(int number)
    {
        int doublings = (number >> Bits) - 1;
        return doublings <= 0 ? number : (long)(number - (doublings << Bits)) << doublings;
    }
}

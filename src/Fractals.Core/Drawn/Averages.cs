namespace Fractals.Core.Drawn;

/// <summary>
/// Makes one pixel of four. A curve drawn in pixels has stairs at its edges. In the average of a picture that is twice as large, they are gone.
/// </summary>
public static class Averages
{
    // So many shades of light are told apart. With fewer, dark colours would change.
    private const int Shades = 4096;

    // The numbers of a screen are not proportional to its light, and only light can be averaged.
    private const double Gamma = 2.2;

    private static readonly float[] s_light = [.. Enumerable.Range(0, 256).Select(value => (float)Math.Pow(value / 255.0, Gamma))];
    private static readonly byte[] s_value = [.. Enumerable.Range(0, Shades + 1).Select(light => (byte)Math.Round(255 * Math.Pow((double)light / Shades, 1 / Gamma)))];

    /// <summary>Halves some complete rows.</summary>
    /// <param name="fine">Pixels as a <see cref="Development"/> gives them. The number of rows is even.</param>
    /// <param name="width">The even number of pixels in one of these rows.</param>
    /// <param name="pixels">Gets a quarter as many. Where something is only in a part of the four, the pixel is partly transparent.</param>
    public static void Halve(ReadOnlySpan<int> fine, int width, Span<int> pixels)
    {
        for (int i = 0; i < pixels.Length; i++)
        {
            int first = i / (width / 2) * 2 * width + i % (width / 2) * 2;
            (int a, int b, int c, int d) = (fine[first], fine[first + 1], fine[first + width], fine[first + width + 1]);
            pixels[i] = a == b && b == c && c == d ? a : Average(a, b, c, d);
        }
    }

    private static int Average(int a, int b, int c, int d)
    {
        (float red, float green, float blue, int there) = (0, 0, 0, 0);
        foreach (int pixel in (ReadOnlySpan<int>)[a, b, c, d])
        {
            if (pixel != 0)
            {
                red += s_light[pixel & 255];
                green += s_light[pixel >> 8 & 255];
                blue += s_light[pixel >> 16 & 255];
                there++;
            }
        }

        return Value(red) | Value(green) << 8 | Value(blue) << 16 | 255 * there / 4 << 24;

        int Value(float light) => s_value[(int)(light / there * Shades + 0.5f)];
    }
}

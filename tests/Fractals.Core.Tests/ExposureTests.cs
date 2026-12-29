namespace Fractals.Core.Tests;

public class ExposureTests
{
    private static readonly Palette Grey = Palette.Chalk.ForACloud;

    [Test]
    public void A_hit_is_counted_in_the_pixel_that_shows_its_place()
    {
        HitMap map = new(new View(1, 2, 4), new PictureSize(8, 4)); // from -1 to 3 and from 1 to 3, a pixel is 0.5 wide
        map.Hit(-0.9, 2.9);
        map.Hit(2.9, 1.1);
        map.Hit(2.9, 1.1);
        map.Hit(1.01, 1.99);
        foreach ((double x, double y) in new[] { (-1.01, 2.0), (3.01, 2.0), (1.0, 3.01), (1.0, 0.99), (-1.4, 3.4), (double.NaN, 2) })
        {
            map.Hit(x, y); // outside
        }

        int[] expected = new int[32];
        (expected[0], expected[31], expected[2 * 8 + 4]) = (1, 2, 1);
        Assert.That(map.Counts.ToArray(), Is.EqualTo(expected));
        Assert.That(map.Hits, Is.EqualTo(4));
        map.Clear();
        Assert.That((map.Hits, map.Counts.ToArray().Sum()), Is.EqualTo((0L, 0)));
    }

    [Test]
    public void More_hits_are_never_darker([Values] Tone tone)
    {
        int[] counts = [.. Enumerable.Range(0, 130), .. Enumerable.Range(0, 200).Select(i => (int)(130 * Math.Pow(1.04, i)))];
        int[] light = [.. Develop(MapWith(counts), tone).Select(LightOf)];
        Assert.That(light, Is.Ordered);
        Assert.That(light[0], Is.Zero, "nothing hit is black");
        Assert.That(light[^1], Is.GreaterThan(3 * 230), "and most hits are nearly white");
        Assert.That(light.Distinct().Count(), tone == Tone.HitOrNot ? Is.EqualTo(2) : Is.GreaterThan(40));
    }

    // "Ten times as many hits always make it brighter by the same amount", and "twice as many hits are twice as bright".
    [Test]
    public void The_two_tones_are_as_the_text_says()
    {
        // The palette is an even ramp between its second and its last colour, so look at the share itself: red alone, from DevelopThree.
        int[] counts = [0, 9, 99, 999, 9999];
        int[] veils = Reds(Tone.Veils), glow = Reds(Tone.Glow, [0, 1000, 2000, 4000]);
        Assert.That(veils.Zip(veils.Skip(1)).Select(pair => pair.Second - pair.First), Is.All.InRange(62, 66));
        Assert.That(glow, Is.EqualTo(new[] { 0, 64, 128, 255 }).Within(2));

        int[] Reds(Tone tone, int[]? other = null)
        {
            HitMap map = MapWith(other ?? counts);
            int[] pixels = new int[map.Counts.Length];
            HitMap empty = new(map.View, map.Size);
            Exposure.DevelopThree(map, empty, empty, tone, pixels);
            Assert.That(pixels.All(pixel => (pixel & 0xffff00) == 0 && (uint)pixel >> 24 == 255), "green and blue stay dark");
            return [.. pixels.Select(pixel => pixel & 255)];
        }
    }

    // "At first, many pixels have only one or two hits. Later, many have dozens or hundreds of hits, and one more hardly matters."
    [Test]
    public void Dust_becomes_veils()
    {
        (int[] early, int[] later) = (HitsAfter(230_000), HitsAfter(12_000_000));
        Assert.That(early.Count(hits => hits <= 2), Is.GreaterThan(0.6 * early.Length));
        Assert.That(later.Count(hits => hits <= 2), Is.LessThan(0.1 * later.Length));
        Assert.That(later.Count(hits => hits >= 24), Is.GreaterThan(0.5 * later.Length));

        static int[] HitsAfter(int jumps)
        {
            Attractor shell = new(AttractorRule.Clifford, 1.7, 1.7, 0.6, 1.2);
            PictureSize size = new(638, 638); // as on a phone
            HitMap map = new(View.Around(-1.7, -2.3, 1.7, 2.3, size), size);
            shell.Jump(shell.Arrive(0.1), jumps, map);
            return [.. map.Counts.ToArray().Where(hits => hits > 0)];
        }
    }

    // The brightness is log(1 + n) / log(1 + m), and the palette says which colour that is.
    [Test]
    public void Every_pixel_has_the_colour_of_its_hits()
    {
        Palette shades = Palette.Classic.ForACloud; // brown and yellow, so red, green and blue can be told apart
        int[] counts = [0, 1, 2, 7, 40, 64, 300, 1024, 2048, 8192];
        HitMap map = MapWith(counts);
        int[] pixels = new int[counts.Length];
        Exposure.Develop(map, shades, Tone.Veils, pixels);
        for (int i = 0; i < counts.Length; i++)
        {
            (byte red, byte green, byte blue) = shades.At(Palette.Brightest * Math.Log(1 + counts[i]) / Math.Log(1 + counts[^1]));
            Assert.That(new[] { pixels[i] & 255, pixels[i] >> 8 & 255, pixels[i] >> 16 & 255 }, Is.EqualTo(new int[] { red, green, blue }).Within(2), $"{counts[i]} hits");
        }
    }

    [Test]
    public void Three_pictures_give_red_green_and_blue()
    {
        (HitMap red, HitMap green, HitMap blue) = (MapWith([0, 100, 0, 0]), MapWith([0, 0, 100, 0]), MapWith([0, 0, 0, 100]));
        int[] pixels = new int[4];
        Exposure.DevelopThree(red, green, blue, Tone.Glow, pixels);
        Assert.That(pixels.Select(pixel => (uint)pixel), Is.EqualTo(new[] { 0xff000000, 0xff0000ff, 0xff00ff00, 0xffff0000 }));
    }

    // Without a single hit, or with only one, nothing is divided by 0.
    [Test]
    public void An_empty_picture_is_black([Values] Tone tone)
    {
        Assert.That(Develop(MapWith([0, 0, 0, 0]), tone).Select(LightOf), Is.All.Zero);
        Assert.That(LightOf(Develop(MapWith([0, 0, 0, 1]), tone)[3]), Is.GreaterThan(3 * 230));
    }

    // One row of pixels with these numbers of hits.
    private static HitMap MapWith(int[] counts)
    {
        HitMap map = new(new View(counts.Length / 2.0, 0, counts.Length), new PictureSize(counts.Length, 1));
        for (int i = 0; i < counts.Length; i++)
        {
            for (int hit = 0; hit < counts[i]; hit++)
            {
                map.Hit(i + 0.5, 0);
            }
        }

        return map;
    }

    private static int[] Develop(HitMap map, Tone tone)
    {
        int[] pixels = new int[map.Counts.Length];
        Exposure.Develop(map, Grey, tone, pixels);
        return pixels;
    }

    private static int LightOf(int pixel) => (pixel & 255) + (pixel >> 8 & 255) + (pixel >> 16 & 255);
}

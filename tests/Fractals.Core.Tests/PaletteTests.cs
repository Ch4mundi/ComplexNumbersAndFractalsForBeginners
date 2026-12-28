namespace Fractals.Core.Tests;

public class PaletteTests
{
    [Test]
    public void There_are_five_with_different_names() =>
        Assert.That(Palette.All.Select(palette => palette.Key), Is.EqualTo(new[] { "classic", "embers", "lagoon", "blossom", "chalk" }));

    [Test]
    public void Given_colours_are_met_exactly()
    {
        Assert.That(Palette.Classic.At(0), Is.EqualTo(((byte)0x0a, (byte)0x14, (byte)0x45)));
        Assert.That(Palette.Classic.At(0.2), Is.EqualTo(((byte)0x2b, (byte)0x74, (byte)0xcf)));
        Assert.That(Palette.Chalk.At(0.5), Is.EqualTo(((byte)0xf7, (byte)0xf7, (byte)0xf3)));
    }

    [Test]
    public void The_circle_has_no_beginning_and_no_end()
    {
        foreach (Palette palette in Palette.All)
        {
            Assert.That(palette.At(1.3), Is.EqualTo(palette.At(0.3)));
            Assert.That(palette.At(-0.7), Is.EqualTo(palette.At(0.3)));
            Assert.That(Difference(palette.At(0.9999), palette.At(0)), Is.LessThan(1));
        }
    }

    // Without jumps, and without a dull middle: brightness goes straight from one colour to the next.
    [Test]
    public void Brightness_changes_evenly_between_two_colours()
    {
        foreach (Palette palette in Palette.All)
        {
            double[] stops = [.. palette.Positions, 1];
            for (int i = 0; i + 1 < stops.Length; i++)
            {
                (double from, double to) = (Brightness(palette.At(stops[i])), Brightness(palette.At(stops[i + 1])));
                for (double share = 0.1; share < 1; share += 0.1)
                {
                    double brightness = Brightness(palette.At(stops[i] + share * (stops[i + 1] - stops[i])));
                    Assert.That(brightness, Is.EqualTo(from + share * (to - from)).Within(0.015), $"{palette.Key}, {share:0.0} after {stops[i]}");
                }
            }
        }
    }

    // About one man in twelve confuses red and green. Neighbouring colours have to stay clearly different for them: a palette of plain red,
    // green and yellow would get a 4 here.
    [Test]
    public void All_palettes_work_without_telling_red_from_green()
    {
        foreach (Palette palette in Palette.All)
        {
            double[] stops = [.. palette.Positions, 1];
            for (int i = 0; i + 1 < stops.Length; i++)
            {
                foreach (double[,] eye in new[] { WithoutRed, WithoutGreen })
                {
                    double difference = Difference(Seen(eye, palette.At(stops[i])), Seen(eye, palette.At(stops[i + 1])));
                    Assert.That(difference, Is.GreaterThan(10), $"{palette.Key}, {i}");
                }
            }
        }
    }

    [Test]
    public void Own_colours_lie_at_equal_distances_on_the_circle()
    {
        Palette palette = Palette.Of([(255, 0, 0), (0, 128, 255), (250, 250, 210)]);

        Assert.That(palette.Key, Is.EqualTo("ff0000-0080ff-fafad2"));
        Assert.That(palette.At(0), Is.EqualTo(((byte)255, (byte)0, (byte)0)));
        Assert.That(palette.At(1 / 3.0), Is.EqualTo(((byte)0, (byte)128, (byte)255)));
        Assert.That(palette.At(2 / 3.0), Is.EqualTo(((byte)250, (byte)250, (byte)210)));
        Assert.That(Difference(palette.At(0.9999), palette.At(0)), Is.LessThan(1));
        Assert.That(() => Palette.Of([(1, 2, 3)]), Throws.InstanceOf<ArgumentOutOfRangeException>());
        Assert.That(() => Palette.Of([.. Enumerable.Repeat(((byte)1, (byte)2, (byte)3), 7)]), Throws.InstanceOf<ArgumentOutOfRangeException>());
    }

    [Test]
    public void Palettes_are_found_by_their_key()
    {
        foreach (Palette palette in Palette.All)
        {
            Assert.That(Palette.Find(palette.Key), Is.SameAs(palette));
        }

        Palette own = Palette.Of([(255, 0, 0), (0, 128, 255)]);
        Assert.That(Palette.Find(own.Key), Is.EqualTo(own));
        Assert.That(Palette.Find("FF0000-0080FF"), Is.EqualTo(own));
        Assert.That(own, Is.Not.EqualTo(Palette.Classic));
        foreach (string key in new[] { "", "pink", "ff0000", "ff0000-", "ff0000-0080f", "ff0000-0080fg", "ff0000-0080ff-", "solution-1", string.Join('-', Enumerable.Repeat("ff0000", 7)) })
        {
            Assert.That(Palette.Find(key), Is.Null, key);
        }
    }

    [Test]
    public void The_strip_for_the_graphics_card()
    {
        byte[] strip = Palette.Embers.Strip(512);

        Assert.That(strip, Has.Length.EqualTo(4 * 512));
        Assert.That((strip[4 * 128], strip[4 * 128 + 1], strip[4 * 128 + 2]), Is.EqualTo(Palette.Embers.At(0.25)));
        Assert.That(strip.Where((_, i) => i % 4 == 3), Has.All.EqualTo(255));
    }

    [Test]
    public void Colours_follow_the_square_root_of_the_steps()
    {
        Colouring colouring = new(Palette.Classic, Density: 0.1, Shift: 0.25);

        Assert.That(colouring.At(7, 7), Is.EqualTo(Palette.Classic.At(0.55)));
        Assert.That(colouring.At(98, 98), Is.EqualTo(Palette.Classic.At(0.25)));
        Assert.That(colouring.At(0, -5), Is.EqualTo(Palette.Classic.At(0.25)));
        Assert.That(colouring.At(7, 6.41), Is.EqualTo(Palette.Classic.At(0.54)));
        Assert.That((colouring with { HasBands = true }).At(7, 6.41), Is.EqualTo(Palette.Classic.At(0.55)));
    }

    [Test]
    public void The_first_solutions_of_the_classic_palette_are_yellow_blue_and_pink() =>
        Assert.That(Palette.Classic.ForSolutions.Take(3).Select(palette => palette.At(0.18)), Is.EqualTo(new[]
        {
            ((byte)0xff, (byte)0xc0, (byte)0x43), ((byte)0x58, (byte)0xa9, (byte)0xf8), ((byte)0xf2, (byte)0x70, (byte)0x9c),
        }));

    // Two areas side by side have to be told apart, also by people who cannot tell red from green. Where paths need many steps, all is dark.
    [Test]
    public void Solutions_have_different_colours()
    {
        double[,] all = { { 1, 0, 0 }, { 0, 1, 0 }, { 0, 0, 1 } };
        foreach (Palette palette in SomePalettes)
        {
            Assert.That(palette.ForSolutions, Has.Count.EqualTo(Palette.MostSolutions));
            foreach ((string name, double[,] eye) in new[] { ("all colours", all), ("without red", WithoutRed), ("without green", WithoutGreen) })
            {
                for (double place = 0.1; place < 0.3; place += 0.04)
                {
                    double[][] seen = [.. palette.ForSolutions.Select(solution => Seen(eye, solution.At(place)))];
                    double smallest = (from i in Enumerable.Range(0, seen.Length) from j in Enumerable.Range(0, i) select Difference(seen[i], seen[j])).Min();
                    Assert.That(smallest, Is.GreaterThan(4), $"{palette.Key}, {name}, {place:0.00}");
                }
            }
        }
    }

    // Whoever chooses red, green and blue for three solutions wants to see them there, and in this order.
    [Test]
    public void Own_colours_belong_to_the_solutions_in_their_order()
    {
        (byte, byte, byte)[] own = [(0xff, 0x40, 0x30), (0x30, 0xc0, 0x50), (0x40, 0xa0, 0xff)];
        IReadOnlyList<Palette> solutions = Palette.Of(own).ForSolutions;
        Assert.That(solutions.Take(3).Select(solution => solution.At(0.18)), Is.EqualTo(own));
        Assert.That(Palette.Find("000028-ffff00")!.ForSolutions[1].At(0.18), Is.EqualTo(((byte)0xff, (byte)0xff, (byte)0)), "a dark one becomes brighter, the others stay");
    }

    [Test]
    public void Clouds_are_black_where_nothing_is_and_get_brighter_with_every_hit()
    {
        foreach (Palette palette in SomePalettes)
        {
            Palette shades = palette.ForACloud;
            Assert.That(shades.At(0), Is.EqualTo(((byte)0, (byte)0, (byte)0)), palette.Key);
            double before = -0.001;
            for (double place = 0; place <= Palette.Brightest; place += 0.01)
            {
                double brightness = Brightness(shades.At(place));
                Assert.That(brightness, Is.GreaterThan(before - 0.02), $"{palette.Key} at {place:0.00}"); // two colours can be equally bright for the eye, but not for this sum
                before = Math.Max(before, brightness);
            }
        }

        foreach (Palette palette in Palette.All)
        {
            Assert.That(Brightness(palette.ForACloud.At(Palette.Brightest)), Is.GreaterThan(0.7), palette.Key);
        }

        Assert.That(Palette.All.Select(palette => palette.ForACloud).Distinct().Count(), Is.EqualTo(Palette.All.Count));
        Palette own = Palette.Find("fff020-102080-f04040")!.ForACloud;
        Assert.That(own.At(Palette.Brightest / 3), Is.EqualTo(((byte)0x10, (byte)0x20, (byte)0x80)), "the darkest one comes first");
        Assert.That(own.At(Palette.Brightest), Is.EqualTo(((byte)0xff, (byte)0xf0, (byte)0x20)));
    }

    [Test]
    public void Own_colours_can_begin_with_those_of_a_palette()
    {
        foreach (Palette palette in Palette.All)
        {
            Palette own = Palette.Of(palette.Colours);
            Assert.That(own.IsOwn, palette.Key);
            Assert.That(palette.IsOwn, Is.False);
            Assert.That(own.Colours, Is.EqualTo(palette.Colours));
            Assert.That(Palette.Find(own.Key), Is.EqualTo(own));
        }
    }

    // The ring of a solution lies on its own area, and its name on the board.
    [Test]
    public void The_colours_of_solutions_can_be_read_on_the_board()
    {
        double board = Light((0x2b, 0x2f, 0x35))[1]; // the lighter one of the two schemes, almost grey
        foreach (Palette palette in SomePalettes)
        {
            foreach (Palette solution in palette.ForSolutions)
            {
                double[] light = Light(solution.At(0.18));
                double contrast = (0.2126 * light[0] + 0.7152 * light[1] + 0.0722 * light[2] + 0.05) / (board + 0.05);
                Assert.That(contrast, Is.GreaterThan(Palette.All.Contains(palette) ? 3 : 2.3), $"{palette.Key}, {solution.Key}"); // pure blue is a dark colour
            }
        }
    }

    [Test]
    public void A_solution_only_gets_darker_with_more_steps()
    {
        foreach (Palette palette in SomePalettes)
        {
            Colouring colouring = new(palette, Density: 0.1, Shift: -0.1);
            for (int solution = 0; solution < Palette.MostSolutions; solution++)
            {
                double before = 1.01;
                for (int steps = 0; steps <= 1000; steps++)
                {
                    double brightness = Brightness(colouring.At(new Found(solution, steps, steps)));
                    Assert.That(brightness, Is.LessThan(before + 0.004), $"{palette.Key}, solution {solution}, {steps} steps"); // a byte has only 256 steps
                    before = brightness;
                }

                Assert.That(before, Is.LessThan(0.25));
            }
        }
    }

    private static readonly Palette[] SomePalettes = [.. Palette.All, Palette.Find("ff0000-0000ff")!, Palette.Find("000000-282828")!];

    private static double Brightness((byte, byte, byte) colour) => Lab(Light(colour)).L;

    // 100 is the distance from black to white. 2 is hardly visible.
    private static double Difference((byte, byte, byte) a, (byte, byte, byte) b) => Difference(Light(a), Light(b));

    private static double Difference(double[] a, double[] b)
    {
        ((double L, double A, double B) p, (double L, double A, double B) q) = (Lab(a), Lab(b));
        return 100 * Math.Sqrt(Math.Pow(p.L - q.L, 2) + Math.Pow(p.A - q.A, 2) + Math.Pow(p.B - q.B, 2));
    }

    // How colours look to people without the receptors for red or for green, after Machado, Oliveira and Fernandes (2009).
    private static readonly double[,] WithoutRed = { { 0.152286, 1.052583, -0.204868 }, { 0.114503, 0.786281, 0.099216 }, { -0.003882, -0.048116, 1.051998 } };
    private static readonly double[,] WithoutGreen = { { 0.367322, 0.860646, -0.227968 }, { 0.280085, 0.672501, 0.047413 }, { -0.011820, 0.042940, 0.968881 } };

    private static double[] Seen(double[,] eye, (byte, byte, byte) colour)
    {
        double[] c = Light(colour);
        return [.. Enumerable.Range(0, 3).Select(i => Math.Clamp(eye[i, 0] * c[0] + eye[i, 1] * c[1] + eye[i, 2] * c[2], 0, 1))];
    }

    private static double[] Light((byte R, byte G, byte B) colour) =>
        [.. new[] { colour.R, colour.G, colour.B }.Select(value => value / 255.0).Select(v => v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4))];

    private static (double L, double A, double B) Lab(double[] c)
    {
        double l = Math.Cbrt(0.4122214708 * c[0] + 0.5363325363 * c[1] + 0.0514459929 * c[2]);
        double m = Math.Cbrt(0.2119034982 * c[0] + 0.6806995451 * c[1] + 0.1073969566 * c[2]);
        double s = Math.Cbrt(0.0883024619 * c[0] + 0.2817188376 * c[1] + 0.6299787005 * c[2]);
        return (0.2104542553 * l + 0.7936177850 * m - 0.0040720468 * s, 1.9779984951 * l - 2.4285922050 * m + 0.4505937099 * s,
            0.0259040371 * l + 0.7827717662 * m - 0.8086757660 * s);
    }
}

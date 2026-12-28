namespace Fractals.Core.Tests;

public sealed class PhotoTests
{
    private static readonly PictureSize s_size = new(600, 400);

    // The body c = 0 is a ball with the radius 1.
    private static Photo Ball(double direction = 0.3, double height = 0.4, double knife = 9, double width = 4.5) =>
        new(new JuliaBody(0), 40, knife, new View(direction, height, width), s_size);

    // From 6 away, the edge of a ball with the radius 1 seems to be a little wider than 1: 6 / √35.
    [Test]
    public void A_ball_is_as_large_as_it_should_be([Values(0.0, 1.0, 4.0)] double direction, [Values(-1.5, 0.0, 0.7, Math.PI / 2)] double height)
    {
        Photo photo = Ball(direction, height);
        double pixel = 4.5 / 600, edge = 6 / Math.Sqrt(35) / pixel;
        Assert.That(photo.At(300, 200), Is.Not.Null);
        foreach ((double x, double y) in new[] { (1.0, 0.0), (-1.0, 0.0), (0.0, 1.0), (0.0, -1.0), (0.6, 0.8) })
        {
            Assert.That(photo.At(300 + x * (edge - 0.5), 200 + y * (edge - 0.5)), Is.Not.Null, $"{x} {y}");
            Assert.That(photo.At(300 + x * (edge + 1.5), 200 + y * (edge + 1.5)), Is.Null, $"{x} {y}");
        }
    }

    [Test]
    public void The_lamp_stands_at_the_upper_left()
    {
        Photo photo = Ball();
        double light(double x, double y) => photo.At(300 + 90 * x, 200 + 90 * y)!.Value.Light;
        Assert.That(light(-0.5, -0.7), Is.GreaterThan(1));
        Assert.That(light(-0.5, -0.7), Is.GreaterThan(light(0, 0)));
        Assert.That(light(0, 0), Is.GreaterThan(light(0.8, 0.8)));
        Assert.That(light(0.8, 0.8), Is.InRange(0.1, 0.4), "even the dark side can be seen");
    }

    // From above, as in all flat pictures: the real part to the right, the imaginary part up.
    [Test]
    public void From_above_the_plane_lies_as_in_the_other_chapters()
    {
        (Point3 right, Point3 up, Point3 back) = Photo.CameraAt(-Math.PI / 2, Math.PI / 2);
        Assert.That((right - new Point3(1, 0, 0)).Length + (up - new Point3(0, 1, 0)).Length + (back - new Point3(0, 0, 1)).Length, Is.LessThan(1e-12));
    }

    // Cut at height 0, a ball seen from above is a flat disc: the light is the same everywhere, except at the edge.
    [Test]
    public void The_cut_face_is_flat()
    {
        Photo cut = Ball(-Math.PI / 2, Math.PI / 2, knife: 0);
        Seen middle = cut.At(300, 200)!.Value, beside = cut.At(360, 160)!.Value;
        Assert.That(beside.Light, Is.EqualTo(middle.Light).Within(0.001));
        Assert.That(cut.At(300 + 132, 200), Is.Not.Null, "the disc has the radius 1, or 133.3 pixels");
        Assert.That(cut.At(300 + 136, 200), Is.Null);

        // Without the knife, the light changes from place to place.
        Photo whole = Ball(-Math.PI / 2, Math.PI / 2);
        Assert.That(whole.At(360, 160)!.Value.Light, Is.Not.EqualTo(whole.At(300, 200)!.Value.Light).Within(0.05));
    }

    // The colours show how close the path comes to 0. On the ball, all paths stay at the distance 1.
    [Test]
    public void What_gives_the_colour()
    {
        Assert.That(Ball().At(300, 200)!.Value.Nearest, Is.EqualTo(1).Within(0.02));

        Colouring colouring = new(Palette.Classic, Density: -0.5, Shift: 0.75);
        (byte red, byte green, byte blue) = Palette.Classic.At(0.25);
        Assert.That(colouring.At(new Seen(1, 0, 1)), Is.EqualTo((red, green, blue)));
        Assert.That(colouring.At(new Seen(0, 0, 1)), Is.EqualTo(((byte)0, (byte)0, (byte)0)));
        Assert.That(colouring.At(new Seen(0.5, 0, 1)).Blue, Is.LessThan(blue).And.GreaterThan(blue / 2), "half the light is more than half the number");
        Assert.That(colouring.At(new Seen(2, 1, 1)).Blue, Is.EqualTo(255));
    }

    // Shadows and corners: a bulb has both, a ball has none.
    [Test]
    public void A_bulb_has_darker_places_than_a_ball_with_the_same_light()
    {
        Photo bulb = new(new Mandelbulb(8), 8, 9, new View(0.3, 0.4, 4.5), s_size);
        double[] lights = [.. from x in Enumerable.Range(10, 21) from y in Enumerable.Range(5, 21) let seen = bulb.At(100 + 10 * x, 50 + 10 * y) where seen is not null select seen.Value.Light];
        Assert.That(lights, Has.Length.GreaterThan(420), "the bulb covers almost all of these 441 places");
        Assert.That(lights.Min(), Is.LessThan(0.15));
        Assert.That(lights.Max(), Is.GreaterThan(0.8));
    }

    // Walks from the body to the lamp in tiny steps. Where something is in the way, only the light that comes from everywhere is left.
    [Test]
    public void What_the_body_hides_from_the_lamp_lies_in_the_shadow()
    {
        Mandelbulb body = new(8);
        View view = new(0.3, 0.4, 4.5);
        Photo photo = new(body, 8, 9, view, s_size);
        (Point3 right, Point3 up, Point3 back) = Photo.CameraAt(0.3, 0.4);
        Point3 inSpace(double x, double y, double z) => x * right + y * up + z * back;
        Point3 lamp = inSpace(-0.5, 0.7, 0.6).Direction;
        double pixel = view.PixelStep(s_size);
        List<double> hidden = [], lit = [];
        for (int x = 155; x < 450; x += 10)
        {
            for (int y = 65; y < 340; y += 10)
            {
                if (photo.At(x, y) is not { } seen)
                {
                    continue;
                }

                // From the place where the ray meets the ball with the radius 2.
                Point3 way = inSpace((x - 300) * pixel, (200 - y) * pixel, -Photo.Distance).Direction, from = Photo.Distance * back;
                double middle = -from.Dot(way);
                Point3 place = from + (middle - Math.Sqrt(middle * middle - 36 + 4)) * way;
                while (body.Look(place, 8).Away is var away && away >= 0.5 * pixel)
                {
                    place += away * way;
                }

                // Not from the first few pixels, where the place itself is in the way.
                bool isHidden = Enumerable.Range(10, 600).Any(i => body.Has(place + i * pixel / 2 * lamp, 8));
                (isHidden ? hidden : lit).Add(seen.Light);
            }
        }

        Assert.That((hidden.Count, lit.Count), Is.EqualTo((100, 100)).Using<(int, int)>((a, b) => a.Item1 > b.Item1 && a.Item2 > b.Item2));
        Assert.That(hidden.Count(light => light > 0.26) / (double)hidden.Count, Is.LessThan(0.02), "hidden, but bright");
        Assert.That(lit.Average(), Is.GreaterThan(2 * hidden.Average()));
    }

    // In small pictures, a pixel is larger than the longest step to the lamp. Here it is about 0.2, and the longest step 0.1.
    [Test]
    public void Even_a_tiny_picture_can_be_taken()
    {
        PictureSize tiny = new(24, 14);
        Photo photo = new(new Mandelbulb(8), 8, Photo.NoKnife, View.Around(Photo.Front, tiny), tiny);
        var seen = from row in Enumerable.Range(0, 14) from column in Enumerable.Range(0, 24) select photo.At(column + 0.5, row + 0.5);
        Assert.That(seen.Count(place => place is not null), Is.InRange(50, 160));
    }
}

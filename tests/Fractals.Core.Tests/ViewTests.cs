namespace Fractals.Core.Tests;

public class ViewTests
{
    private static readonly PictureSize Picture = new(1000, 600);
    private static readonly View Start = new(-0.5, 0.25, View.WidthAtZoom1);

    [Test]
    public void Corners_and_centre()
    {
        Assert.That(Start.Zoom, Is.EqualTo(1));
        Assert.That(Start.PixelStep(Picture), Is.EqualTo(0.003));
        Assert.That(Start.At(500, 300, Picture), Is.EqualTo(((TwoDoubles)(-0.5), (TwoDoubles)0.25)));

        (TwoDoubles left, TwoDoubles top) = Start.At(0, 0, Picture);
        Assert.That((double)left, Is.EqualTo(-2).Within(1e-15));
        Assert.That((double)top, Is.EqualTo(1.15).Within(1e-15));
        (TwoDoubles right, TwoDoubles bottom) = Start.At(1000, 600, Picture);
        Assert.That((double)right, Is.EqualTo(1).Within(1e-15));
        Assert.That((double)bottom, Is.EqualTo(-0.65).Within(1e-15));
    }

    // 10¹³ makes the distance between two pixels 3e-16. The errors have to stay far below that.
    [Test]
    public void The_number_below_the_pointer_stays_the_same_while_zooming_to_the_deepest_place_and_back()
    {
        const int Steps = 200;
        double factor = Math.Pow(1e13, 1.0 / Steps);
        (double right, double down) = (703.3, 118.7);
        (TwoDoubles X, TwoDoubles Y) below = Start.At(right, down, Picture);

        View view = Start;
        for (int i = 0; i < Steps; i++)
        {
            view = view.ZoomAround(factor, right, down, Picture, View.DeepestWithDifferences);
            AssertSame(view.At(right, down, Picture), below, 1e-29);
        }

        Assert.That(view.Zoom, Is.EqualTo(1e13).Within(0.001).Percent);

        for (int i = 0; i < Steps; i++)
        {
            view = view.ZoomAround(1 / factor, right, down, Picture, View.DeepestWithDifferences);
            AssertSame(view.At(right, down, Picture), below, 1e-29);
        }

        Assert.That(view.Width, Is.EqualTo(Start.Width).Within(1e-9));
    }

    [Test]
    public void Zooming_by_2_halves_the_width()
    {
        Assert.That(Start.ZoomAround(2, 10, 20, Picture, 0).Width, Is.EqualTo(1.5));
    }

    // Otherwise the page would say "zoom 1" and still believe that the visitor is somewhere else.
    [Test]
    public void After_zooming_in_and_out_nobody_can_see_a_difference([Values(1, 0.0053, 1e-12)] double width)
    {
        View view = new(-0.743643887, 0.131825904, width), back = view;
        for (int i = 0; i < 120; i++)
        {
            back = back.ZoomAround(i < 60 ? 1.02 : 1 / 1.02, Picture.Width / 2.0, Picture.Height / 2.0, Picture, 0);
        }

        Assert.That(back.IsLike(view, Picture));
        Assert.That(view.MoveBy(0.1, 0, Picture).IsLike(view, Picture), Is.False, "a tenth of a pixel to the right");
        Assert.That(view.MoveBy(0, -0.1, Picture).IsLike(view, Picture), Is.False, "a tenth of a pixel down");
        Assert.That((view with { Width = width * 1.001 }).IsLike(view, Picture), Is.False, "the edge moves by half a pixel");
    }

    [Test]
    public void Zooming_ends_at_the_deepest_width_without_moving_on()
    {
        double deepest = View.DeepestWithoutDifferences(Picture);
        View view = Start.ZoomAround(1e9, 100, 100, Picture, deepest);

        Assert.That(view.Width, Is.EqualTo(deepest));
        AssertSame(view.At(100, 100, Picture), Start.At(100, 100, Picture), 1e-29);
        Assert.That(view.ZoomAround(2, 900, 500, Picture, deepest), Is.EqualTo(view));
    }

    // The largest numbers in most pictures lie between 1 and 2, where floats are furthest apart. An even width is the hard
    // case: the middles of the pixels then lie halfway between two multiples of the step.
    [Test]
    public void At_the_deepest_width_without_differences_no_two_columns_are_equal([Values(390, 999, 1000, 1920)] int width)
    {
        PictureSize size = new(width, 600);
        double deepest = View.DeepestWithoutDifferences(size);

        Random random = new(1);
        for (int i = 0; i < 200; i++)
        {
            float centre = (float)(1.01 + 0.98 * random.NextDouble()) * (i % 2 == 0 ? 1 : -1);
            Assert.That(DifferentColumns(centre, deepest, width), Is.EqualTo(width), $"centre {centre}");
            Assert.That(DifferentColumns(centre, deepest / 2, width), Is.LessThan(width), $"centre {centre}");
        }

        Assert.That(new View(0, 0, View.DeepestWithoutDifferences(Picture)).Zoom, Is.EqualTo(25_000).Within(1).Percent);
    }

    // Calculated like on the graphics card: only with floats, from the middle of the picture to the middle of each pixel.
    private static int DifferentColumns(float centre, double viewWidth, int width)
    {
        float step = (float)(viewWidth / width);
        return Enumerable.Range(0, width).Select(pixel => centre + (pixel + 0.5f - width * 0.5f) * step).Distinct().Count();
    }

    [Test]
    public void What_is_dragged_stays_below_the_pointer([Values(1, 1e13)] double zoom)
    {
        View view = Start with { Width = View.WidthAtZoom1 / zoom };

        View moved = view.MoveBy(120, -45.5, Picture);

        AssertSame(moved.At(400 + 120, 200 - 45.5, Picture), view.At(400, 200, Picture), 1e-29);
        Assert.That((double)(moved.X - view.X), Is.EqualTo(-120 * view.PixelStep(Picture)).Within(1e-9).Percent);
        Assert.That((double)(moved.Y - view.Y), Is.EqualTo(-45.5 * view.PixelStep(Picture)).Within(1e-9).Percent);
    }

    [Test]
    public void Moving_there_and_back_1000_times_ends_at_the_start()
    {
        View deep = new(new TwoDoubles(-0.7436438870371587, 3e-17), 0.1318259042053119, View.DeepestWithDifferences);
        View view = deep;
        for (int i = 0; i < 1000; i++)
        {
            view = view.MoveBy(37.1, -12.9, Picture).MoveBy(-37.1, 12.9, Picture);
        }

        AssertSame((view.X, view.Y), (deep.X, deep.Y), 1e-28);
    }

    [Test]
    public void A_rectangle_fits_into_wide_and_into_narrow_pictures()
    {
        Assert.That(View.Around(-2, -1.25, 1, 1.25, new PictureSize(1000, 500)), Is.EqualTo(new View(-0.5, 0, 5)));
        Assert.That(View.Around(-2, -1.25, 1, 1.25, new PictureSize(300, 600)), Is.EqualTo(new View(-0.5, 0, 3)));
    }

    [TestCase(3, 300)]
    [TestCase(12, 300, TestName = "Never fewer steps than at the beginning")]
    [TestCase(3e-3, 1800)]
    [TestCase(View.DeepestWithDifferences, 6800)]
    public void Deeper_views_get_more_steps(double width, int limit) =>
        Assert.That(new View(0, 0, width).StepLimit, Is.EqualTo(limit).Within(1));

    [Test]
    public void Nobody_gets_lost()
    {
        Assert.That(new View(9, -9, 100).Near(Start), Is.EqualTo(new View(1, -1.25, 12)));
        View deep = new(new TwoDoubles(0.7, 1e-20), -0.3, 1e-12);
        Assert.That(deep.Near(Start), Is.EqualTo(deep));
    }

    // While a new picture is being drawn, the old one follows the hand. Its points must lie where they will be in the new one.
    [Test]
    public void An_old_picture_can_be_drawn_within_a_new_view()
    {
        View old = new(-0.7436, 0.1318, 3e-10);
        View next = old.ZoomAround(1.7, 640, 100, Picture, 0).MoveBy(31, -12, Picture);
        (double factor, double right, double up) = old.Within(next, Picture);

        // 640 to the right and 100 down in the old picture, seen from its middle.
        double newRight = factor * (640 - 500) + right;
        double newUp = factor * (300 - 100) + up;
        Assert.That(factor, Is.EqualTo(1.7).Within(1e-12));
        Assert.That(newRight, Is.EqualTo(640 - 500 + 31).Within(1e-6));
        Assert.That(newUp, Is.EqualTo(300 - 100 + 12).Within(1e-6));
    }

    private static void AssertSame((TwoDoubles X, TwoDoubles Y) actual, (TwoDoubles X, TwoDoubles Y) expected, double tolerance)
    {
        Assert.That((double)(actual.X - expected.X), Is.Zero.Within(tolerance));
        Assert.That((double)(actual.Y - expected.Y), Is.Zero.Within(tolerance));
    }
}

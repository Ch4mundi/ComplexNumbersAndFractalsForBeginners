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

    private static void AssertSame((TwoDoubles X, TwoDoubles Y) actual, (TwoDoubles X, TwoDoubles Y) expected, double tolerance)
    {
        Assert.That((double)(actual.X - expected.X), Is.Zero.Within(tolerance));
        Assert.That((double)(actual.Y - expected.Y), Is.Zero.Within(tolerance));
    }
}

using Fractals.Core;

namespace Fractals.Web.Client.Demos;

/// <summary>A flight from one view of a fractal to another.</summary>
/// <param name="Start">What is seen at the beginning.</param>
/// <param name="End">What is seen at the end.</param>
public sealed record Flight(View Start, View End)
{
    private const double SecondsPerDoubling = 0.45;
    private const double Shortest = 1;

    /// <summary>How long it takes. Far flights take longer.</summary>
    public double Seconds => Math.Max(Shortest, SecondsPerDoubling * Math.Abs(Math.Log2(End.Width / Start.Width)));

    /// <summary>What is seen on the way.</summary>
    /// <param name="share">How much of the way is done, from 0 to 1.</param>
    /// <remarks>
    /// Every second enlarges by the same factor, and the destination moves evenly to the middle of the picture. A flight out is a flight in
    /// that runs backwards, otherwise it would swing far to the side.
    /// </remarks>
    public View On(double share)
    {
        if (share >= 1)
        {
            return End;
        }

        if (End.Width > Start.Width)
        {
            return new Flight(End, Start).On(1 - share);
        }

        // How far the destination is away from the middle, in widths of the view.
        (double right, double up) = Offset(Start, End);
        double width = Start.Width * Math.Pow(End.Width / Start.Width, share);
        double rest = (1 - share) * width;
        return new View(End.X + right * rest, End.Y + up * rest, width);
    }

    /// <summary>True if the middle of the destination can be seen in this view.</summary>
    public static bool IsInSight(View view, View destination)
    {
        (double right, double up) = Offset(view, destination);
        return Math.Max(Math.Abs(right), Math.Abs(up)) < 0.5;
    }

    private static (double Right, double Up) Offset(View view, View destination) =>
        ((view.X - destination.X).High / view.Width, (view.Y - destination.Y).High / view.Width);
}

using System.Numerics;
using Fractals.Web.Client.Controls;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Client.Interop;

/// <summary>A rectangle in the plane of numbers.</summary>
public readonly record struct Area(double XMin, double YMin, double XMax, double YMax);

/// <summary>
/// Where a handle may go: anywhere, along a circle or along a line, and if wanted only in steps. JavaScript reports the place of
/// the pointer, and this decides what becomes of it.
/// </summary>
public abstract record Track
{
    // With the arrow keys: a tenth of a square, or one degree. If the steps of the pointer are larger, those of the keys are, too.
    private const double KeyStep = 0.1;
    private const double KeyStepInDegrees = 1;

    /// <summary>True if the handle can move to the right and up independently.</summary>
    public abstract bool IsFlat { get; }

    /// <summary>Everywhere in the visible part of the plane.</summary>
    /// <param name="snap">
    /// Only multiples of this, for example 1 for whole numbers. With 0.01, nobody notices the steps, and the numbers in the text are
    /// exact, so that a visitor can check a sum.
    /// </param>
    public static Track Free(double snap = 0) => new FreeTrack(snap);

    /// <summary>Along a circle.</summary>
    /// <param name="centre">Its middle.</param>
    /// <param name="radius">Its radius.</param>
    /// <param name="snapInDegrees">Only directions that are a multiple of this.</param>
    public static Track Circle(Complex centre, double radius, double snapInDegrees = 0) => new CircleTrack(centre, radius, snapInDegrees);

    /// <summary>Along a straight line.</summary>
    /// <param name="from">One end. The keys to the left and down lead there.</param>
    /// <param name="to">The other end.</param>
    /// <param name="snap">Only places whose distance from the first end is a multiple of this.</param>
    public static Track Line(Complex from, Complex to, double snap = 0) => new LineTrack(from, to, snap);

    /// <summary>The place on this track that is nearest to the pointer, or almost, if there are only steps.</summary>
    /// <param name="pointer">Where the visitor would like to have the handle.</param>
    /// <param name="visible">The part of the plane that can be seen. A handle outside of it could not be brought back.</param>
    public abstract Complex Nearest(Complex pointer, Area visible);

    /// <summary>The place after an arrow key.</summary>
    /// <param name="place">Where the handle is.</param>
    /// <param name="right">How many steps to the right, negative for the left.</param>
    /// <param name="up">How many steps up, negative for down. On a circle or a line, up and right are the same: further along.</param>
    /// <param name="visible">The part of the plane that can be seen.</param>
    public abstract Complex Step(Complex place, int right, int up, Area visible);

    /// <summary>The place in words: the number, or on a circle only the direction.</summary>
    public virtual string Describe(Lang lang, Complex place) => PlaneNumber.Write(lang, place);

    // The nearest multiple of the step that is still between the ends. A step of 0 allows everything.
    private static double Snap(double value, double min, double max, double step)
    {
        if (step == 0)
        {
            return Math.Clamp(value, min, max);
        }

        // One part in a billion of a step: 0.3 / 0.1 is a little less than 3.
        double count = Math.Clamp(Math.Round(value / step), Math.Ceiling(min / step - 1e-9), Math.Floor(max / step + 1e-9));
        return Math.Round(count * step, 12);
    }

    // Moves to a multiple of the step, but never backwards, which could happen at the edge.
    private static double Move(double value, int count, double min, double max, double step)
    {
        double moved = Snap(value + count * step, min, max, step);
        return count > 0 ? Math.Max(value, moved) : count < 0 ? Math.Min(value, moved) : value;
    }

    private sealed record FreeTrack(double SnapStep) : Track
    {
        public override bool IsFlat => true;

        public override Complex Nearest(Complex pointer, Area visible) => new(
            Snap(pointer.Real, visible.XMin, visible.XMax, SnapStep),
            Snap(pointer.Imaginary, visible.YMin, visible.YMax, SnapStep));

        public override Complex Step(Complex place, int right, int up, Area visible)
        {
            double step = Math.Max(SnapStep, KeyStep);
            return Nearest(new Complex(
                Move(place.Real, right, visible.XMin, visible.XMax, step),
                Move(place.Imaginary, up, visible.YMin, visible.YMax, step)), visible);
        }
    }

    private sealed record CircleTrack(Complex Centre, double Radius, double SnapInDegrees) : Track
    {
        public override bool IsFlat => false;

        public override Complex Nearest(Complex pointer, Area visible) => At(Snap(Direction(pointer), -180, 180, SnapInDegrees));

        public override Complex Step(Complex place, int right, int up, Area visible)
        {
            double step = Math.Max(SnapInDegrees, KeyStepInDegrees);
            return At(Move(Direction(place), right + up, double.NegativeInfinity, double.PositiveInfinity, step));
        }

        public override string Describe(Lang lang, Complex place) => PlaneNumber.WriteDirection(lang, place - Centre);

        private double Direction(Complex place) => double.RadiansToDegrees((place - Centre).Phase);

        // Sine and cosine of a quarter turn are only almost 1 and 0. The number i should be exactly i.
        private Complex At(double degrees)
        {
            (double sin, double cos) = Math.SinCos(double.DegreesToRadians(degrees));
            return Centre + Radius * (degrees % 90 == 0 ? new Complex(Math.Round(cos), Math.Round(sin)) : new Complex(cos, sin));
        }
    }

    private sealed record LineTrack(Complex From, Complex To, double SnapStep) : Track
    {
        public override bool IsFlat => false;

        private double Length => (To - From).Magnitude;

        private Complex Direction => (To - From) / Length;

        public override Complex Nearest(Complex pointer, Area visible) => At(Snap(Along(pointer), 0, Length, SnapStep));

        public override Complex Step(Complex place, int right, int up, Area visible) =>
            At(Move(Along(place), right + up, 0, Length, Math.Max(SnapStep, KeyStep)));

        private double Along(Complex place) => ((place - From) * Complex.Conjugate(Direction)).Real;

        private Complex At(double distance) => From + distance * Direction;
    }
}

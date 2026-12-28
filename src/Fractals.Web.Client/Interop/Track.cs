using System.Numerics;
using Fractals.Core;
using Fractals.Web.Client.Controls;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Client.Interop;

/// <summary>
/// Where a handle may go: anywhere, along a circle or along a line, if wanted only in steps, or among a few places. JavaScript reports the
/// place of the pointer, and this decides what becomes of it.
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
    /// <param name="within">Only this part of it, for example so that the sum of two numbers can be seen, too.</param>
    public static Track Free(double snap = 0, Area? within = null) => new FreeTrack(snap, within);

    /// <summary>Everywhere in a picture that can be enlarged. The further the visitor goes in, the smaller are the steps.</summary>
    /// <param name="width">How much of the plane fits between the left and the right edge now.</param>
    public static Track InPicture(Func<double> width) => new PictureTrack(width);

    /// <summary>The same, but not everywhere.</summary>
    /// <param name="width">How much of the plane fits between the left and the right edge now.</param>
    /// <param name="nearest">The allowed place that is nearest to any other one.</param>
    /// <param name="isAllowed">Whether the handle may go exactly there.</param>
    /// <param name="magnet">A place that no step hits exactly. Whoever comes close to it lands there.</param>
    public static Track InPicture(Func<double> width, Func<Complex, Complex> nearest, Func<Complex, bool> isAllowed, Func<Complex> magnet) =>
        new HeldTrack(width, nearest, isAllowed, magnet);

    /// <summary>The steps in a picture of this width: a hundredth at the beginning, and about a pixel or two further down.</summary>
    public static double StepIn(double width) => Math.Min(0.01, Math.Pow(10, Math.Floor(Math.Log10(width / 300))));

    /// <summary>So many decimals tell two neighbouring steps in a picture of this width apart.</summary>
    public static int DecimalsIn(double width) => (int)Math.Round(-Math.Log10(StepIn(width)));

    /// <summary>Everywhere inside a circle, and on it.</summary>
    /// <param name="radius">Its radius.</param>
    /// <param name="snap">Only multiples of this. It must not be 0.</param>
    /// <param name="centre">Its middle, a multiple of the same.</param>
    /// <param name="keySteps">How many steps an arrow key leads further.</param>
    /// <param name="magnet">A place that no step hits exactly. Whoever comes closer to it than one step lands there.</param>
    /// <param name="within">Only this part of it. The middle has to belong to it.</param>
    public static Track Disc(double radius, double snap, Complex centre = default, int keySteps = 1, Complex? magnet = null, Area? within = null) =>
        new DiscTrack(radius, snap, centre, keySteps, magnet, within);

    /// <summary>
    /// Between two circles around 0, in steps of length and direction. So a visitor can check what happens to both when two numbers are
    /// multiplied: nothing is rounded.
    /// </summary>
    /// <param name="shortest">The radius of the inner circle. More than 0, because 0 has no direction.</param>
    /// <param name="longest">The radius of the outer circle.</param>
    /// <param name="snap">Only lengths that are a multiple of this. It must not be 0.</param>
    /// <param name="snapInDegrees">Only directions that are a multiple of this. It must not be 0.</param>
    public static Track Polar(double shortest, double longest, double snap, double snapInDegrees) =>
        new PolarTrack(shortest, longest, snap, snapInDegrees);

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

    /// <summary>From one of a few places to the next. A handle never stops between them.</summary>
    /// <param name="places">All places. The keys to the right and up lead to the next one in this list.</param>
    /// <param name="rowLength">
    /// If the places are a grid, how many of them are in a row. The first row is the lowest one, and the keys up and down lead from row to row.
    /// </param>
    public static Track Among(IReadOnlyList<Complex> places, int? rowLength = null) => new PlacesTrack(places, rowLength ?? places.Count);

    /// <summary>The place on this track that is nearest to the pointer, or almost, if there are only steps.</summary>
    /// <param name="pointer">Where the visitor would like to have the handle.</param>
    /// <param name="visible">The part of the plane that can be seen. A handle outside of it could not be brought back.</param>
    public abstract Complex Nearest(Complex pointer, Area visible);

    /// <summary>The place after an arrow key.</summary>
    /// <param name="place">Where the handle is.</param>
    /// <param name="right">How many steps to the right, negative for the left.</param>
    /// <param name="up">How many steps up, negative for down. On a circle or a line, up and right are the same: further along. With steps of length and direction, right is further around and up is longer.</param>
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

    private sealed record FreeTrack(double SnapStep, Area? Within) : Track
    {
        public override bool IsFlat => true;

        public override Complex Nearest(Complex pointer, Area visible)
        {
            visible = Limit(visible);
            return new Complex(
                Snap(pointer.Real, visible.XMin, visible.XMax, SnapStep),
                Snap(pointer.Imaginary, visible.YMin, visible.YMax, SnapStep));
        }

        public override Complex Step(Complex place, int right, int up, Area visible)
        {
            visible = Limit(visible);
            double step = Math.Max(SnapStep, KeyStep);
            return Nearest(new Complex(
                Move(place.Real, right, visible.XMin, visible.XMax, step),
                Move(place.Imaginary, up, visible.YMin, visible.YMax, step)), visible);
        }

        private Area Limit(Area visible) => Within is not { } area ? visible : new Area(
            Math.Max(visible.XMin, area.XMin), Math.Max(visible.YMin, area.YMin),
            Math.Min(visible.XMax, area.XMax), Math.Min(visible.YMax, area.YMax));
    }

    private sealed record PictureTrack(Func<double> Width) : Track
    {
        private const int KeySteps = 5;

        public override bool IsFlat => true;

        public override Complex Nearest(Complex pointer, Area visible)
        {
            double step = StepIn(Width());
            return new Complex(
                Snap(pointer.Real, visible.XMin, visible.XMax, step),
                Snap(pointer.Imaginary, visible.YMin, visible.YMax, step));
        }

        public override Complex Step(Complex place, int right, int up, Area visible) =>
            Nearest(place + KeySteps * StepIn(Width()) * new Complex(right, up), visible);

        public override string Describe(Lang lang, Complex place) => PlaneNumber.Write(lang, place, DecimalsIn(Width()));
    }

    private sealed record HeldTrack(Func<double> Width, Func<Complex, Complex> Allowed, Func<Complex, bool> IsAllowed, Func<Complex> Magnet) : Track
    {
        private const int KeySteps = 5, Around = 2;
        private const double Attraction = 0.01; // of the width of the picture

        public override bool IsFlat => true;

        public override Complex Nearest(Complex pointer, Area visible) => Nearest(pointer, visible, Attraction * Width());

        // The magnet holds nobody back who wants to go away from it.
        public override Complex Step(Complex place, int right, int up, Area visible)
        {
            double way = KeySteps * StepIn(Width());
            return Nearest(place + way * new Complex(right, up), visible, way / 2);
        }

        public override string Describe(Lang lang, Complex place) => PlaneNumber.Write(lang, place, DecimalsIn(Width()));

        private Complex Nearest(Complex pointer, Area visible, double attraction)
        {
            double step = StepIn(Width());
            pointer = Allowed(new Complex(
                Math.Clamp(pointer.Real, visible.XMin, visible.XMax), Math.Clamp(pointer.Imaginary, visible.YMin, visible.YMax)));
            if (Magnet() is var magnet && (magnet - pointer).Magnitude < attraction && IsAllowed(magnet))
            {
                return magnet;
            }

            // At a round edge, the nearest step can lie outside.
            (double right, double up) = (Math.Round(pointer.Real / step), Math.Round(pointer.Imaginary / step));
            Complex[] places =
            [
                .. from x in Enumerable.Range(-Around, 2 * Around + 1)
                   from y in Enumerable.Range(-Around, 2 * Around + 1)
                   select new Complex(Math.Round((right + x) * step, 12) + 0.0, Math.Round((up + y) * step, 12) + 0.0) into place
                   where IsAllowed(place)
                   select place,
            ];
            return places.Length == 0 ? pointer : places.MinBy(place => (place - pointer).Magnitude);
        }
    }

    private sealed record DiscTrack(double Radius, double SnapStep, Complex Centre, int KeySteps, Complex? Magnet, Area? Within) : Track
    {
        public override bool IsFlat => true;

        public override Complex Nearest(Complex pointer, Area visible)
        {
            double distance = (pointer - Centre).Magnitude;
            if (distance > Radius)
            {
                pointer = Centre + Radius / distance * (pointer - Centre);
            }

            if (Within is { } area)
            {
                pointer = new Complex(Math.Clamp(pointer.Real, area.XMin, area.XMax), Math.Clamp(pointer.Imaginary, area.YMin, area.YMax));
            }

            // Of the four places around the pointer, the nearest one that is not outside. The one that is nearest to the middle never is.
            Complex place = Around(pointer.Real)
                .SelectMany(x => Around(pointer.Imaginary).Select(y => new Complex(x, y)))
                .Where(place => (place - Centre).Magnitude <= Radius + 1e-9)
                .MinBy(place => (place - pointer).Magnitude);
            return Magnet is { } magnet && (magnet - place).Magnitude < SnapStep ? magnet : place;
        }

        public override Complex Step(Complex place, int right, int up, Area visible) =>
            Nearest(place + KeySteps * SnapStep * new Complex(right, up), visible);

        // The multiples of the step before and after the value, without a trace of rounding: 0.3 and not 0.30000000000000004.
        private double[] Around(double value) =>
            [Math.Round(Math.Floor(value / SnapStep + 1e-9) * SnapStep, 12), Math.Round(Math.Ceiling(value / SnapStep - 1e-9) * SnapStep, 12)];
    }

    private sealed record PolarTrack(double Shortest, double Longest, double SnapStep, double SnapInDegrees) : Track
    {
        public override bool IsFlat => true;

        public override Complex Nearest(Complex pointer, Area visible) => At(pointer.Magnitude, double.RadiansToDegrees(pointer.Phase));

        public override Complex Step(Complex place, int right, int up, Area visible) =>
            At(place.Magnitude + up * SnapStep, double.RadiansToDegrees(place.Phase) + right * SnapInDegrees);

        public override string Describe(Lang lang, Complex place) => PlaneNumber.WriteTurned(lang, place);

        private Complex At(double length, double degrees) => Core.Polar.At(
            Snap(degrees, double.NegativeInfinity, double.PositiveInfinity, SnapInDegrees), Snap(length, Shortest, Longest, SnapStep));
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

        private Complex At(double degrees) => Centre + Core.Polar.At(degrees, Radius);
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

    private sealed record PlacesTrack(IReadOnlyList<Complex> Places, int RowLength) : Track
    {
        public override bool IsFlat => RowLength < Places.Count;

        public override Complex Nearest(Complex pointer, Area visible) => Places.MinBy(place => (place - pointer).Magnitude);

        public override Complex Step(Complex place, int right, int up, Area visible)
        {
            int current = Enumerable.Range(0, Places.Count).MinBy(i => (Places[i] - place).Magnitude);
            if (!IsFlat)
            {
                return Places[Math.Clamp(current + right + up, 0, Places.Count - 1)];
            }

            (int row, int column) = Math.DivRem(current, RowLength);
            return Places[Math.Clamp(row + up, 0, Places.Count / RowLength - 1) * RowLength + Math.Clamp(column + right, 0, RowLength - 1)];
        }
    }
}

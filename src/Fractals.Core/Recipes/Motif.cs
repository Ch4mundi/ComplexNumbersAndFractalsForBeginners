using System.Numerics;
using Fractals.Core.Formulas;

namespace Fractals.Core.Recipes;

/// <summary>The six kinds of pictures, in the order in which they are offered.</summary>
public enum Kind
{
    /// <summary>z² + c and its relatives: chapters 5 to 7.</summary>
    Mandelbrot,

    /// <summary>Newton fractals: chapter 8.</summary>
    Newton,

    /// <summary>Copies of copies: chapter 4.</summary>
    Copies,

    /// <summary>Clouds of points: chapter 9.</summary>
    Clouds,

    /// <summary>Fractals in 3D: chapter 10.</summary>
    Space,

    /// <summary>A formula that the visitor has written.</summary>
    Own,
}

/// <summary>What a picture shows: a kind of fractal with all its numbers, but without the part that can be seen and the colours.</summary>
/// <remarks>
/// Two motifs are equal if they show the same. The limits are those of the workbench; a link may bring any numbers, so
/// <see cref="IsPossible"/> has to be asked before something from there is drawn.
/// </remarks>
public abstract record Motif
{
    /// <summary>No part of a corner, or of the number c of a body, may be larger than this.</summary>
    protected const double Far = 4;

    /// <summary>On a picture that can be zoomed out, nobody can drag a ring further than this.</summary>
    protected const double Farthest = 30;

    /// <summary>Which kind it is.</summary>
    public abstract Kind Kind { get; }

    /// <summary>What can be seen at the beginning.</summary>
    public abstract Area Home { get; }

    /// <summary>
    /// So many times it can be enlarged at most. Where the seven digits of the graphics card are the reason, the end comes earlier on a large
    /// screen.
    /// </summary>
    public abstract double DeepestZoom { get; }

    /// <summary>The colours as long as nobody has chosen others.</summary>
    public virtual Colouring UsualColours => new(Palette.Classic, Density: 0.3, Shift: 0.6);

    /// <summary>True if all numbers lie within their limits.</summary>
    public abstract bool IsPossible { get; }

    /// <summary>True if this part can be reached by moving and zooming.</summary>
    /// <param name="view">What is to be seen.</param>
    /// <param name="home">What can be seen at the beginning, in the same shape.</param>
    public virtual bool Allows(View view, View home) =>
        IsWideEnough(view, home) && view.Near(home with { Width = home.Width * Rounding }) == view;

    /// <summary>True if the view is neither too deep nor wider than four times the beginning.</summary>
    protected bool IsWideEnough(View view, View home) =>
        view.Width >= home.Width / DeepestZoom / Rounding && view.Width <= 4 * home.Width * Rounding;

    // On the screen, the shape of a picture is right only up to a pixel, and in a link, numbers are rounded.
    private const double Rounding = 1.05;

    /// <summary>True if neither part of the number is larger than the limit.</summary>
    protected static bool IsNear(Complex number, double limit = Far) => Math.Abs(number.Real) <= limit && Math.Abs(number.Imaginary) <= limit;
}

/// <summary>A picture of the Mandelbrot family: the map of all c, or the Julia picture for one of them.</summary>
/// <param name="Family">The rule.</param>
/// <param name="IsJulia">True for the Julia picture. Without it, this is the map.</param>
/// <param name="C">
/// The number of the Julia picture; null means 0. On the map it is the place of the ring, for which the small picture beside it shows the Julia
/// picture; null means the middle of what can be seen.
/// </param>
/// <param name="Steps">After so many steps, a path that is still there counts as staying. Null means that the number grows with the zoom.</param>
public sealed record FamilyMotif(Family Family, bool IsJulia = false, Complex? C = null, int? Steps = null) : Motif
{
    /// <summary>The limits for the steps.</summary>
    public const int FewestSteps = 10, MostSteps = 20_000;

    public override Kind Kind => Kind.Mandelbrot;

    public override Area Home => IsJulia ? Family.JuliaArea : Family.MapArea;

    public override double DeepestZoom => !IsJulia && Family == Family.Mandelbrot ? View.DeepestZoom : DeepestWithSevenDigits;

    public override bool IsPossible => IsNear(C ?? 0, Farthest) && Steps is null or (>= FewestSteps and <= MostSteps);

    /// <summary>On a small phone, the seven digits last longest: there are fewer pixels to tell from each other.</summary>
    internal const double DeepestWithSevenDigits = 200_000;
}

/// <summary>A Newton picture: which solution a path finds.</summary>
/// <param name="Solutions">The solutions of the equation.</param>
/// <param name="StepLength">1 is the rule itself. Shorter steps are more careful, longer ones overshoot.</param>
public sealed record NewtonMotif(IReadOnlyList<Complex> Solutions, double StepLength = 1) : Motif
{
    /// <summary>The limits for the number of solutions.</summary>
    public const int FewestSolutions = 2, MostSolutions = Palette.MostSolutions;

    /// <summary>The limits for the length of the steps. From 2 on, no solution would be found any more.</summary>
    public const double ShortestStep = 0.5, LongestStep = 1.9;

    public override Kind Kind => Kind.Newton;

    public override Area Home => new(-2, -1.6, 2, 1.6);

    public override double DeepestZoom => FamilyMotif.DeepestWithSevenDigits;

    public override Colouring UsualColours => new(Palette.Classic, Density: 0.1, Shift: -0.1);

    public override bool IsPossible =>
        Solutions.Count is >= FewestSolutions and <= MostSolutions && Solutions.All(solution => IsNear(solution, Farthest))
        && StepLength is >= ShortestStep and <= LongestStep;

    /// <summary>All solutions of zⁿ = 1: at equal distances on the circle around 0, beginning with 1.</summary>
    public static IReadOnlyList<Complex> Evenly(int count) =>
        [.. Enumerable.Range(0, count).Select(i => Polar.At(360.0 * i / count))];

    /// <summary>
    /// The same with more or fewer solutions. If they are spread evenly on a circle, they stay so. Otherwise those that are there stay where the
    /// visitor has put them, and a new one goes to a free place.
    /// </summary>
    /// <param name="count">From <see cref="FewestSolutions"/> to <see cref="MostSolutions"/>.</param>
    public NewtonMotif WithCount(int count)
    {
        if (OnACircle(Solutions.Count).Zip(Solutions).All(pair => (pair.First - pair.Second).Magnitude < SamePlace))
        {
            return this with { Solutions = OnACircle(count) };
        }

        List<Complex> solutions = [.. Solutions.Take(count)];
        while (solutions.Count < count)
        {
            solutions.Add(s_places.MaxBy(place => solutions.Min(solution => (solution - place).Magnitude)));
        }

        return this with { Solutions = solutions };
    }

    // At equal distances on the circle around 0 on which the first solution lies, beginning with it.
    private Complex[] OnACircle(int count) => [.. Evenly(count).Select(turn => Solutions[0] * turn)];

    // In links and ready-made pictures, the places are rounded.
    private const double SamePlace = 1e-3;

    // Where a new solution can go: around the middle, at a distance from the edge of the picture.
    private static readonly Complex[] s_places =
        [.. from up in Enumerable.Range(-12, 25) from right in Enumerable.Range(-12, 25) select new Complex(right / 10.0, up / 10.0)];

    public bool Equals(NewtonMotif? other) => other is not null && other.StepLength == StepLength && other.Solutions.SequenceEqual(Solutions);

    public override int GetHashCode() => HashCode.Combine(StepLength, Solutions.Count, Solutions.FirstOrDefault());
}

/// <summary>Which picture is made of copies.</summary>
public enum Pattern
{
    /// <summary>Two copies, the second one backwards.</summary>
    Dragon,

    /// <summary>Four copies for each of three sides.</summary>
    Snowflake,

    /// <summary>Three copies, half as large.</summary>
    Triangle,

    /// <summary>Four copies, squashed in different ways.</summary>
    Fern,

    /// <summary>An arrow with smaller copies of the whole tree at its tip.</summary>
    Tree,
}

/// <summary>A picture that consists of smaller copies of itself.</summary>
/// <param name="Pattern">Which one.</param>
/// <param name="Numbers">
/// What the visitor can change. Dragon and snowflake: the tip of the first step, on a line from 0 to 1. Triangle: its three corners. Fern: the
/// number w that turns and shrinks its largest copy. Tree: the two numbers that turn and shrink its branches.
/// </param>
/// <param name="Steps">So often, copies are made of the copies. Null means until nobody can see a difference.</param>
public sealed record CopiesMotif(Pattern Pattern, IReadOnlyList<Complex> Numbers, int? Steps = null) : Motif
{
    /// <summary>After 20 steps, the dragon curve has a million lines.</summary>
    public const int MostSteps = 20;

    /// <summary>The largest length for the w of the fern. With 1, it would never end.</summary>
    public const double LongestForFern = 0.9;

    /// <summary>A copy that is hardly smaller than the whole would need thousands of steps until nothing can be seen of it.</summary>
    public const double LongestCopy = 0.95;

    /// <summary>So far from 0 a corner of the triangle can be dragged.</summary>
    public const double FarthestCorner = Far;

    /// <summary>The trunk of the tree. The fern has a <see cref="Patterns.Shoot"/>.</summary>
    public static Complex Trunk => Complex.ImaginaryOne;

    /// <summary>The picture as it is known.</summary>
    public CopiesMotif(Pattern pattern, int? steps = null) : this(pattern, UsualNumbers(pattern), steps)
    {
    }

    public override Kind Kind => Kind.Copies;

    public override Area Home => Pattern switch
    {
        Pattern.Dragon => new(-0.45, -0.45, 1.3, 0.79),
        Pattern.Snowflake => new(-0.66, -0.66, 0.66, 0.66),
        Pattern.Triangle => new(-1.2, -0.13, 1.2, 1.87),
        Pattern.Fern => new(-2.7, -0.4, 3.3, 10.4),
        _ => new(-2.2, -0.3, 2.2, 3.2),
    };

    public override double DeepestZoom => Pattern == Pattern.Tree ? 100 : 1e9;

    /// <summary>The colours follow the way from the beginning of the picture to its end.</summary>
    public override Colouring UsualColours => new(Palette.Classic, Density: 0.5, Shift: 0.2);

    public override bool IsPossible =>
        Numbers.Count == UsualNumbers(Pattern).Count && Numbers.All(number => IsNear(number)) && Steps is null or (>= 0 and <= MostSteps) && Pattern switch
        {
            Pattern.Triangle => true,
            Pattern.Fern => Numbers[0].Magnitude <= LongestForFern,
            _ => FillsNoMoreThanAnArea(),
        };

    /// <summary>What the numbers are as long as nobody has changed them.</summary>
    public static IReadOnlyList<Complex> UsualNumbers(Pattern pattern) => pattern switch
    {
        Pattern.Dragon => [LineRule.DragonTip],
        Pattern.Snowflake => [LineRule.SnowflakeTip],
        Pattern.Triangle => [-1, new(0, Math.Sqrt(3)), 1],
        Pattern.Fern => [new(0.85, -0.04)],
        _ => [Polar.At(35, 0.68), Polar.At(-43, 0.62)],
    };

    /// <summary>The first copies, from which everything else is made: the three sides of the snowflake, and otherwise only the picture itself.</summary>
    public IReadOnlyList<Copy> Beginning() => Pattern == Pattern.Snowflake ? LineRule.SidesOfTheSnowflake : [new Copy(1, 0)];

    /// <summary>What every copy is replaced with in each step.</summary>
    public IReadOnlyList<Copy> Copies() => Pattern switch
    {
        Pattern.Dragon => LineRule.Dragon(Numbers[0]).Copies,
        Pattern.Snowflake => LineRule.Snowflake(Numbers[0]).Copies,
        Pattern.Triangle => Patterns.Triangle(Numbers),
        Pattern.Fern => Patterns.Fern(Numbers[0]),
        _ => [.. Numbers.Select(number => new Copy(number, Trunk))],
    };

    /// <summary>True if the way through the picture leads through this copy from its end to its beginning. The first copy has the number 0.</summary>
    public bool IsBackwards(int copy) => Pattern == Pattern.Dragon && copy == 1;

    /// <summary>
    /// What a copy looks like if no smaller copies are made of it any more, from corner to corner: a line, for the triangle a filled triangle, for the
    /// fern its stem, and for the tree its trunk.
    /// </summary>
    public Complex[] Outline() => Pattern switch
    {
        Pattern.Triangle => [Numbers[0], Numbers[1], Numbers[2], Numbers[0]],
        Pattern.Fern => [0, Patterns.Shoot / (1 - Numbers[0])],
        Pattern.Tree => [0, Trunk],
        _ => [0, 1],
    };

    public bool Equals(CopiesMotif? other) =>
        other is not null && other.Pattern == Pattern && other.Steps == Steps && other.Numbers.SequenceEqual(Numbers);

    public override int GetHashCode() => HashCode.Combine(Pattern, Steps, Numbers.FirstOrDefault());

    // If the areas of all copies together were larger than the picture, there would be more and more of them on top of each other, and no end.
    // For the dragon curve this means a tip in the circle around its line.
    private bool FillsNoMoreThanAnArea()
    {
        double[] sizes = [.. Copies().Select(copy => copy.Turn.Magnitude)];
        return sizes.Max() <= LongestCopy + 1e-9 && sizes.Sum(size => size * size) <= 1 + 1e-9;
    }
}

/// <summary>A cloud of points.</summary>
/// <param name="Attractor">By which rule and with which settings the point jumps. Null means the Buddhabrot, the paths of all c by lot.</param>
/// <param name="Tone">How bright the hits become.</param>
public sealed record CloudMotif(Attractor? Attractor, Tone Tone) : Motif
{
    /// <summary>The settings lie between this and its negative.</summary>
    public const double Largest = 3;

    // Around the outermost place that the point can reach.
    private const double Space = 1.04;

    /// <summary>The cloud with the tone of chapter 9.</summary>
    public CloudMotif(Attractor? attractor) : this(attractor, UsualTone(attractor))
    {
    }

    public override Kind Kind => Kind.Clouds;

    public override Area Home => Attractor?.Reach is { } reach
        ? new(-Space * reach.Right, -Space * reach.Up, Space * reach.Right, Space * reach.Up)
        : new(-1.9, -1.2, 1.3, 1.2);

    /// <summary>In a part of the Buddhabrot, hardly any path would come by, and it would never become smooth.</summary>
    public override double DeepestZoom => Attractor is null ? 8 : 25;

    public override Colouring UsualColours => new(Palette.Classic, Density: 1, Shift: 0);

    public override bool IsPossible => Tone is Tone.Veils or Tone.Glow
        && (Attractor is not { } a || new[] { a.A, a.B, a.C, a.D }.All(setting => Math.Abs(setting) <= Largest));

    /// <summary>Thin veils show best how an attractor is made. In the Buddhabrot, they would hide the figure.</summary>
    public static Tone UsualTone(Attractor? attractor) => attractor is null ? Tone.Glow : Tone.Veils;

    /// <summary>The settings as long as nobody has changed them.</summary>
    public static Attractor UsualAttractor(AttractorRule rule) =>
        rule == AttractorRule.Clifford ? new(rule, 1.7, 1.7, 0.6, 1.2) : new(rule, -2, -2, -1.2, 2);
}

/// <summary>A body in space. Its view is the camera, see <see cref="Photo"/>.</summary>
/// <param name="Body">Which body.</param>
/// <param name="Steps">After so many steps, a path that is still there counts as staying.</param>
/// <param name="Knife">Everything above this height has been cut away. Null means that nothing has.</param>
public sealed record BodyMotif(Body Body, int Steps, double? Knife = null) : Motif
{
    /// <summary>The limits for the power of the Mandelbulb.</summary>
    public const int LowestPower = 2, HighestPower = 10;

    /// <summary>The limits for the knife. Above and below, it touches no body.</summary>
    public const double LowestKnife = -1.3, HighestKnife = 1.3;

    /// <summary>The body with the steps of chapter 10.</summary>
    public BodyMotif(Body body, double? knife = null) : this(body, UsualSteps(body), knife)
    {
    }

    public override Kind Kind => Kind.Space;

    public override Area Home => Photo.Front;

    public override double DeepestZoom => 200;

    /// <summary>Gold where a path comes close to 0, then white, and blue where it stays far away. The paths of Julia bodies come closer.</summary>
    public override Colouring UsualColours => Body is Mandelbulb ? new(Palette.Classic, Density: -0.45, Shift: 0.72) : new(Palette.Classic, Density: -0.42, Shift: 0.66);

    public override bool IsPossible => Steps >= FewestSteps && Steps <= MostSteps(Body) && Knife is null or (>= LowestKnife and <= HighestKnife) && Body switch
    {
        Mandelbulb bulb => bulb.Power is >= LowestPower and <= HighestPower,
        JuliaBody julia => IsNear(julia.C),
        _ => false,
    };

    /// <summary>With fewer steps, every body is a ball.</summary>
    public const int FewestSteps = 2;

    /// <summary>With more steps, a bulb would only become dusty, because its details are smaller than a pixel then. A Julia body needs more.</summary>
    public static int MostSteps(Body body) => body is Mandelbulb ? 20 : 100;

    /// <summary>The steps at the beginning.</summary>
    public static int UsualSteps(Body body) => body is Mandelbulb ? 8 : 40;

    // Around the body, there is no end. Upwards, the camera stops above it.
    public override bool Allows(View view, View home) =>
        IsWideEnough(view, home) && Math.Abs(view.X.High) <= 1000 && Math.Abs(view.Y.High) <= Math.PI / 2 + 1e-6;
}

/// <summary>A picture for a formula that the visitor has written. As in <see cref="FamilyMotif"/>, it is a map or a Julia picture.</summary>
/// <param name="Formula">What becomes of z in each step, as <see cref="Formulas.Formula.Text"/> gives it.</param>
/// <param name="IsJulia">See <see cref="FamilyMotif"/>.</param>
/// <param name="C">See <see cref="FamilyMotif"/>.</param>
/// <param name="Start">
/// Where all paths of the map begin. Null means at c. For z² + c this is the same picture as with 0, but many other formulas never leave 0.
/// </param>
/// <param name="A">The number a in the formula.</param>
/// <param name="B">The number b in the formula.</param>
/// <param name="Steps">See <see cref="FamilyMotif"/>.</param>
public sealed record OwnMotif(
    string Formula, bool IsJulia = false, Complex? C = null, Complex? Start = null, Complex? A = null, Complex? B = null, int? Steps = null) : Motif
{
    /// <summary>The formula of the Mandelbrot set, as a beginning.</summary>
    public const string UsualFormula = "z^2 + c";

    /// <summary>The number a as long as nobody has changed it.</summary>
    public static Complex UsualA => 1;

    /// <summary>The number b as long as nobody has changed it.</summary>
    public static Complex UsualB => 0.5;

    /// <summary>Where a start of its own lies at first. Not at 0, because many formulas never leave it.</summary>
    public static Complex UsualStart => new(0, 0.5);

    public override Kind Kind => Kind.Own;

    public override Area Home => new(-3, -2, 3, 2);

    public override double DeepestZoom => FamilyMotif.DeepestWithSevenDigits;

    public override bool IsPossible => Steps is null or (>= FamilyMotif.FewestSteps and <= FamilyMotif.MostSteps)
        && new[] { C, Start, A, B }.All(number => IsNear(number ?? 0, Farthest))
        && Formulas.Formula.Read(Formula).Formula?.Text == Formula;

    /// <summary>The formula, ready for calculating. There is none if this motif is not possible.</summary>
    public Formula ReadFormula() => Formulas.Formula.Read(Formula).Formula ?? throw new InvalidOperationException("Nobody can calculate with this formula.");

    /// <summary>The numbers a and b.</summary>
    public Settings Settings => new(A ?? UsualA, B ?? UsualB);

    /// <summary>When the path for a point of the picture flees. Null if it stays.</summary>
    /// <param name="point">The point: the start in a Julia picture, and c on the map.</param>
    /// <param name="limit">After so many steps the search ends.</param>
    public Fled? Flee(Complex point, int limit) =>
        IsJulia ? ReadFormula().Flee(point, C ?? 0, Settings, limit) : ReadFormula().Flee(Start ?? point, point, Settings, limit);
}

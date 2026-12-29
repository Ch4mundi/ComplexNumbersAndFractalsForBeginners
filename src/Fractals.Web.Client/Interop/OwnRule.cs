using System.Numerics;
using Fractals.Core;
using Fractals.Core.Formulas;
using Fractals.Core.Recipes;

namespace Fractals.Web.Client.Interop;

/// <summary>A picture for a formula that somebody has written: the colours say how fast a path flees.</summary>
/// <param name="Motif">The formula and all its numbers. It has to be possible.</param>
public sealed record OwnRule(OwnMotif Motif) : FlatRule
{
    // Many formulas have something to see at places up to 4. There, neighbouring numbers of the graphics card lie twice as far apart as up to 2.
    private const double Coarser = 2;

    /// <summary>The same, ready for calculating.</summary>
    public Formula Formula { get; } = Motif.ReadFormula();

    public override Area Home => Motif.Home;

    // As in FractalRule: with too few steps, whole areas of a Julia picture would get the same colour.
    public override int StepLimit(View view) => view.StepLimit + (Motif.IsJulia ? 700 : 0);

    public override double Deepest(PictureSize size) => Coarser * View.DeepestWithoutDifferences(size);

    public override bool IsLike(PictureRule other) => other is OwnRule rule && rule.Motif.IsJulia == Motif.IsJulia;

    public override (byte Red, byte Green, byte Blue)? ColourAt(Complex point, int limit, Colouring colouring) =>
        Motif.Flee(point, limit) is { } fled ? colouring.At(fled.Steps, fled.Smooth) : null;
}

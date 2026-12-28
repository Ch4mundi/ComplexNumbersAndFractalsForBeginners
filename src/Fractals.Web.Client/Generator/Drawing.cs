using System.Numerics;
using Fractals.Core;
using Fractals.Core.Drawn;
using Fractals.Core.Recipes;
using Fractals.Web.Client.Interop;

namespace Fractals.Web.Client.Generator;

/// <summary>From a recipe to what is drawn, and to the rings on it.</summary>
public static class Drawing
{
    // A ring is placed with doubles, and further down its place would no longer be right to the pixel.
    private const double SmallestWidthForRings = 1e-9;

    /// <summary>True for the kinds that the workbench can show. The last one follows in the next plan.</summary>
    public static bool CanDraw(Kind kind) => kind is not Kind.Own;

    /// <summary>What the graphics card has to draw, for all motifs that C# does not draw itself (<see cref="DrawnPicture.IsFor"/>).</summary>
    public static PictureRule RuleFor(Motif motif) => motif switch
    {
        FamilyMotif { IsJulia: true } family => new FractalRule(family.Family, family.C ?? 0),
        FamilyMotif family => new FractalRule(family.Family),
        NewtonMotif newton => new NewtonRule(newton.Solutions, newton.Home, StepLength: newton.StepLength),
        BodyMotif body => new BodyRule(body.Body, body.Steps, body.Knife ?? Photo.NoKnife),
        _ => throw new NotSupportedException($"There is no picture for {motif.Kind} yet."),
    };

    /// <summary>The number of steps that the visitor has chosen, or null if it grows with the zoom. A body has it in its rule.</summary>
    public static int? StepsOf(Motif motif) => (motif as FamilyMotif)?.Steps;

    /// <summary>
    /// The small picture in the settings. Beside a map, it is the Julia picture for the ring, and beside a Julia picture the map on which c lies:
    /// exactly what "Swap" makes large. A Julia body has only the map. Null if there is nothing to show.
    /// </summary>
    public static Recipe? SmallOf(Recipe recipe) =>
        recipe.Motif is BodyMotif { Body: JuliaBody } ? new Recipe(new FamilyMotif(Family.Mandelbrot)) : recipe.Swapped;

    /// <summary>True if the picture is a map, and its ring can be seen and dragged.</summary>
    public static bool HasRingForC(Recipe recipe) => recipe.Motif is FamilyMotif { IsJulia: false } && recipe.Seen.Width >= SmallestWidthForRings;

    /// <summary>
    /// The recipe with other numbers. Its beginning may be larger or smaller then, and the present view has to stay close to it. Otherwise, the link would
    /// lead to a view that nobody can reach.
    /// </summary>
    public static Recipe With(this Recipe recipe, Motif motif)
    {
        Recipe next = recipe with { Motif = motif };
        if (next.View is not { } view)
        {
            return next;
        }

        View near = view.Near(next.Home);
        return next with { View = near with { Width = Math.Max(near.Width, next.Home.Width / motif.DeepestZoom) } };
    }

    /// <summary>The recipe with another c.</summary>
    public static Recipe WithC(this Recipe recipe, Complex? c) => recipe with
    {
        Motif = recipe.Motif switch
        {
            FamilyMotif family => family with { C = c },
            BodyMotif { Body: JuliaBody } body => body with { Body = new JuliaBody(c ?? 0) },
            var motif => motif,
        },
    };

    /// <summary>The recipe with one solution at another place.</summary>
    public static Recipe WithSolution(this Recipe recipe, int number, Complex place) => recipe.Motif is NewtonMotif newton
        ? recipe with { Motif = newton with { Solutions = [.. newton.Solutions.Select((solution, i) => i == number ? place : solution)] } }
        : recipe;

    /// <summary>
    /// The recipe after the visitor has moved or zoomed the picture. A ring that has gone out of sight could not be reached any more, so it comes back
    /// to the middle.
    /// </summary>
    /// <param name="recipe">The recipe before.</param>
    /// <param name="view">What the picture shows now, or null if that is the beginning.</param>
    /// <param name="size">Its size.</param>
    /// <param name="area">The same as a part of the plane.</param>
    public static Recipe After(this Recipe recipe, View? view, PictureSize size, Area area)
    {
        Recipe moved = view is null ? recipe with { View = null } : recipe.MovedTo(view, size);
        return moved.Motif is FamilyMotif { IsJulia: false, C: { } c } && !(HasRingForC(moved) && Contains(area, c)) ? moved.WithC(null) : moved;
    }

    private static bool Contains(Area area, Complex place) =>
        place.Real >= area.XMin && place.Real <= area.XMax && place.Imaginary >= area.YMin && place.Imaginary <= area.YMax;
}

using System.Numerics;
using Fractals.Core;
using Fractals.Core.Drawn;
using Fractals.Core.Formulas;
using Fractals.Core.Recipes;
using Fractals.Web.Client.Interop;

namespace Fractals.Web.Client.Generator;

/// <summary>From a recipe to what is drawn, and to the rings on it.</summary>
public static class Drawing
{
    // A ring is placed with doubles, and further down its place would no longer be right to the pixel.
    private const double SmallestWidthForRings = 1e-9;

    /// <summary>What the graphics card has to draw, for all motifs that C# does not draw itself (<see cref="DrawnPicture.IsFor"/>).</summary>
    public static PictureRule RuleFor(Motif motif) => motif switch
    {
        FamilyMotif { IsJulia: true } family => new FractalRule(family.Family, family.C ?? 0),
        FamilyMotif family => new FractalRule(family.Family),
        NewtonMotif newton => new NewtonRule(newton.Solutions, newton.Home, StepLength: newton.StepLength),
        BodyMotif body => new BodyRule(body.Body, body.Steps, body.Knife ?? Photo.NoKnife),

        // Whatever makes no difference is left out, or the picture would be counted again while the visitor drags the ring on a map.
        OwnMotif { IsJulia: true } own => new OwnRule(own with { C = own.C ?? 0, Start = null, Steps = null }),
        OwnMotif own => new OwnRule(own with { C = null, Steps = null }),
        _ => throw new NotSupportedException($"C# draws {motif.Kind} itself."),
    };

    /// <summary>The number of steps that the visitor has chosen, or null if it grows with the zoom. A body has it in its rule.</summary>
    public static int? StepsOf(Motif motif) => motif switch { FamilyMotif family => family.Steps, OwnMotif own => own.Steps, _ => null };

    /// <summary>
    /// The small picture in the settings. Beside a map, it is the Julia picture for the ring, and beside a Julia picture the map on which c lies:
    /// exactly what "Swap" makes large. A Julia body has only the map. Null if there is nothing to show.
    /// </summary>
    public static Recipe? SmallOf(Recipe recipe) =>
        recipe.Motif is BodyMotif { Body: JuliaBody } ? new Recipe(new FamilyMotif(Family.Mandelbrot)) : recipe.Swapped;

    /// <summary>True if the picture is a map, and its ring can be seen and dragged.</summary>
    public static bool HasRingForC(Recipe recipe) => IsMap(recipe.Motif) && recipe.Seen.Width >= SmallestWidthForRings;

    private static bool IsMap(Motif motif) => motif is FamilyMotif { IsJulia: false } or OwnMotif { IsJulia: false };

    /// <summary>
    /// The recipe with other numbers. Its beginning may be larger or smaller then, and the present view has to stay close to it. Otherwise, the link would
    /// lead to a view that nobody can reach.
    /// </summary>
    public static Recipe With(this Recipe recipe, Motif motif) => (recipe with { Motif = motif }).Held();

    /// <summary>The recipe with the nearest view that can be reached by moving and zooming.</summary>
    public static Recipe Held(this Recipe recipe)
    {
        if (recipe.View is not { } view)
        {
            return recipe;
        }

        View home = recipe.Home;
        View near = recipe.Motif is BodyMotif ? view with { Width = Math.Min(view.Width, 4 * home.Width) } : view.Near(home); // there is no edge around a body
        return recipe with { View = near with { Width = Math.Max(near.Width, home.Width / recipe.Motif.DeepestZoom) } };
    }

    /// <summary>The recipe with another c.</summary>
    public static Recipe WithC(this Recipe recipe, Complex? c) => recipe with
    {
        Motif = recipe.Motif switch
        {
            FamilyMotif family => family with { C = c },
            BodyMotif { Body: JuliaBody } body => body with { Body = new JuliaBody(c ?? 0) },
            OwnMotif own => own with { C = c },
            var motif => motif,
        },
    };

    /// <summary>
    /// The recipe with another formula of the visitor. Whoever has gone deep into the picture has details in front of them that the new one has somewhere
    /// else, if at all, and begins again from outside.
    /// </summary>
    public static Recipe WithFormula(this Recipe recipe, string formula)
    {
        const double Deep = 4;
        return recipe with
        {
            Motif = (OwnMotif)recipe.Motif with { Formula = formula },
            View = recipe.Home.Width > Deep * recipe.Seen.Width ? null : recipe.View,
        };
    }

    /// <summary>
    /// The rings on a picture for an own formula, with their letters. The start is called z, because it is the first z. In a Julia picture, every point is
    /// a start.
    /// </summary>
    public static IReadOnlyDictionary<string, Complex> RingsOf(Recipe recipe)
    {
        Dictionary<string, Complex> rings = [];
        if (recipe.Motif is not OwnMotif own)
        {
            return rings;
        }

        if (HasRingForC(recipe))
        {
            rings["c"] = recipe.C!.Value;
        }

        if (own is { IsJulia: false, Start: { } start })
        {
            rings["z"] = start;
        }

        foreach ((Letter letter, string name, Complex place) in new[] { (Letter.A, "a", own.Settings.A), (Letter.B, "b", own.Settings.B) })
        {
            if (own.ReadFormula().Has(letter))
            {
                rings[name] = place;
            }
        }

        return rings;
    }

    /// <summary>The recipe after a ring on a picture for an own formula has been dragged.</summary>
    public static Recipe WithRing(this Recipe recipe, string name, Complex place) => recipe.Motif is not OwnMotif own ? recipe : name switch
    {
        "z" => recipe with { Motif = own with { Start = place } },
        "a" => recipe with { Motif = own with { A = place } },
        "b" => recipe with { Motif = own with { B = place } },
        _ => recipe.WithC(place),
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
        Complex? ring = moved.Motif switch { FamilyMotif { IsJulia: false, C: var c } => c, OwnMotif { IsJulia: false, C: var c } => c, _ => null };
        return ring is { } place && !(HasRingForC(moved) && Contains(area, place)) ? moved.WithC(null) : moved;
    }

    private static bool Contains(Area area, Complex place) =>
        place.Real >= area.XMin && place.Real <= area.XMax && place.Imaginary >= area.YMin && place.Imaginary <= area.YMax;
}

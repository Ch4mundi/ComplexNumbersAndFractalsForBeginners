using System.Numerics;

namespace Fractals.Core.Recipes;

/// <summary>
/// Everything that is needed to draw a picture again, and nothing else. The same recipe is drawn on the screen, written into a link
/// (<see cref="RecipeLink"/>), taken back (<see cref="History"/>) and saved as a large picture.
/// </summary>
/// <param name="Motif">What there is to see.</param>
/// <param name="Colours">Its colours.</param>
/// <param name="Shape">Its shape.</param>
/// <param name="View">The part that can be seen in this shape. Null means the beginning.</param>
public sealed record Recipe(Motif Motif, Colouring Colours, Shape Shape, View? View = null)
{
    /// <summary>A motif as it looks at the beginning.</summary>
    public Recipe(Motif motif) : this(motif, motif.UsualColours, Shape.Usual)
    {
    }

    /// <summary>What can be seen at the beginning in this shape.</summary>
    public View Home => View.Around(Motif.Home, new PictureSize(Shape.Right, Shape.Up));

    /// <summary>What can be seen in this shape.</summary>
    public View Seen => View ?? Home;

    /// <summary>
    /// The number c of a Julia picture. On a map it is the place of the ring, which lies in the middle until the visitor drags it. Null for a kind
    /// without such a number.
    /// </summary>
    public Complex? C => Motif switch
    {
        FamilyMotif { IsJulia: true, C: var c } => c ?? 0,
        FamilyMotif { C: var c } => c ?? Middle,
        OwnMotif { IsJulia: true, C: var c } => c ?? 0,
        OwnMotif { C: var c } => c ?? Middle,
        BodyMotif { Body: JuliaBody body } => body.C,
        _ => null,
    };

    /// <summary>
    /// The other picture for the same rule and the same c: the Julia picture for a map, and the map for a Julia picture. It shows its beginning.
    /// Null for a kind without such a pair.
    /// </summary>
    public Recipe? Swapped => Motif switch
    {
        FamilyMotif family => this with { Motif = family with { IsJulia = !family.IsJulia, C = C }, View = null },
        OwnMotif own => this with { Motif = own with { IsJulia = !own.IsJulia, C = C }, View = null },
        _ => null,
    };

    private Complex Middle => new(Seen.X.High, Seen.Y.High);

    /// <summary>
    /// What a picture of any size has to show so that everything of this recipe can be seen. If it has another shape, there is more to see on two
    /// sides.
    /// </summary>
    public View SeenIn(PictureSize size) => Seen with { Width = Seen.Width * Excess(size) };

    /// <summary>The recipe after the visitor has moved a picture of any size: the opposite of <see cref="SeenIn"/>.</summary>
    public Recipe MovedTo(View view, PictureSize size) => this with { View = view with { Width = view.Width / Excess(size) } };

    /// <summary>
    /// The same picture in another shape. Its height stays, and only the sides come or go, so the way back leads to the same picture. The beginning stays
    /// the beginning: it shows the whole fractal in every shape.
    /// </summary>
    public Recipe WithShape(Shape shape)
    {
        Recipe next = this with { Shape = shape };
        if (View is null || shape == Shape)
        {
            return next;
        }

        View home = next.Home, same = View with { Width = Math.Clamp(View.Width * shape.Ratio / Shape.Ratio, home.Width / Motif.DeepestZoom, 4 * home.Width) };
        return next with { View = Motif is BodyMotif ? same : same.Near(home) }; // around a body, there is no edge
    }

    /// <summary>
    /// True if nobody could tell the two pictures apart. After changing the shape and back again, or on the way through a link, the last digits of the
    /// view can be others.
    /// </summary>
    public bool IsLike(Recipe other) =>
        (this with { View = null }) == (other with { View = null }) && (View is null) == (other.View is null) && Seen.IsLike(other.Seen, Shape.WithLongSide(1000));

    // How many times wider the view becomes, because the picture is lower than its shape says.
    private double Excess(PictureSize size) => Math.Max(1, (double)size.Width / size.Height / Shape.Ratio);
}

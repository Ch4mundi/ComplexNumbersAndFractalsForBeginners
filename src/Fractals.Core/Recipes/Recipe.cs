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

    // How many times wider the view becomes, because the picture is lower than its shape says.
    private double Excess(PictureSize size) => Math.Max(1, (double)size.Width / size.Height / Shape.Ratio);
}

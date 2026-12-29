using Fractals.Core.Recipes;

namespace Fractals.Core.Drawn;

/// <summary>
/// A picture that no graphics card has to draw, because it does not consist of a calculation for each pixel: many small pieces are put into it one
/// after the other. That takes longer than one frame, so the work is divided into portions, and there is something to see before it is finished.
/// </summary>
/// <param name="view">The part of the plane.</param>
/// <param name="size">The size of the finished picture.</param>
public abstract class DrawnPicture(View view, PictureSize size)
{
    /// <summary>The part of the plane.</summary>
    public View View { get; } = view;

    /// <summary>The size of the finished picture.</summary>
    public PictureSize Size { get; } = size;

    /// <summary>True as soon as there is something to see.</summary>
    public abstract bool CanBeSeen { get; }

    /// <summary>
    /// True as soon as it shows more than an older picture of the same motif that has been enlarged or moved to its place. Until then, the older one
    /// is the better one.
    /// </summary>
    public virtual bool IsBetterThanAnOldOne => CanBeSeen;

    /// <summary>Grows whenever <see cref="Develop(Colouring)"/> would make another picture than before.</summary>
    public abstract int Progress { get; }

    /// <summary>About how much of the work is done, from 0 to 1.</summary>
    public abstract double Share { get; }

    /// <summary>Goes on for about a millisecond.</summary>
    /// <returns>False if the picture is finished.</returns>
    public abstract bool GoOn();

    /// <summary>Colours what is there.</summary>
    /// <param name="colours">The colours.</param>
    /// <param name="pixels">
    /// Gets one number for each pixel, row by row from the top: red in the lowest eight bits, then green, blue, and 255, or 0 where nothing is.
    /// It has room for the finished picture.
    /// </param>
    /// <returns>The size of what is there. It can be smaller than the finished picture, and has to be enlarged then.</returns>
    public PictureSize Develop(Colouring colours, Span<int> pixels)
    {
        Development picture = Develop(colours);
        picture.All(pixels);
        return picture.Size;
    }

    /// <summary>The same, to be coloured in parts. Do not go on drawing until that is done.</summary>
    /// <param name="colours">The colours.</param>
    public abstract Development Develop(Colouring colours);

    /// <summary>True for the kinds that are drawn like this.</summary>
    public static bool IsFor(Motif motif) => motif is CopiesMotif or CloudMotif;

    /// <summary>Begins a picture.</summary>
    /// <param name="motif">A motif for which <see cref="IsFor"/> is true.</param>
    /// <param name="view">The part of the plane.</param>
    /// <param name="size">The size of the finished picture.</param>
    /// <param name="before">The picture before this one, if there is one. What the two have in common is not calculated again.</param>
    public static DrawnPicture Of(Motif motif, View view, PictureSize size, DrawnPicture? before = null) => motif switch
    {
        CopiesMotif copies => new CopiesPicture(copies, view, size, before as CopiesPicture),
        CloudMotif cloud => new CloudPicture(cloud, view, size, before as CloudPicture),
        _ => throw new NotSupportedException($"{motif.Kind} is not drawn in portions."),
    };

    /// <summary>One number for a pixel, with red in the lowest eight bits.</summary>
    protected static int Packed((byte Red, byte Green, byte Blue) colour) => colour.Red | colour.Green << 8 | colour.Blue << 16 | 255 << 24;
}

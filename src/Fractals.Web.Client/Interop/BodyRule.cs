using Fractals.Core;

namespace Fractals.Web.Client.Interop;

/// <summary>
/// A body in space. The view holds the camera: its centre is the direction and the height in radians, and its width that of the picture at the
/// middle of the body (<see cref="Photo"/>). So everything that moves and zooms a flat picture also turns and zooms a body.
/// </summary>
/// <param name="Body">The body.</param>
/// <param name="Steps">After so many steps, a path that is still there counts as staying.</param>
/// <param name="Knife">Everything above this height has been cut away.</param>
public sealed record BodyRule(Body Body, int Steps, double Knife = BodyRule.NoKnife) : PictureRule
{
    /// <summary>A height above everything that fits into a ball with the radius 2.</summary>
    public const double NoKnife = 3;

    /// <summary>Enlarged so much, two neighbouring pixels are still different numbers for the graphics card.</summary>
    public const double DeepestZoom = 200;

    // So much can be seen in both directions at least. A bulb is about 2.3 wide.
    private const double Size = 3;

    /// <summary>In front, a little to the right, and from above.</summary>
    public static readonly (double Direction, double Height) Beginning = (-1.1, 0.45);

    /// <summary>From above, where all numbers lie as in the other chapters.</summary>
    public static readonly (double Direction, double Height) Top = (-Math.PI / 2, Math.PI / 2);

    public override Area Home =>
        new(Beginning.Direction - Size / 2, Beginning.Height - Size / 2, Beginning.Direction + Size / 2, Beginning.Height + Size / 2);

    public override int StepLimit(View view) => Steps;

    public override double Deepest(PictureSize size) => View.Around(0, 0, Size, Size, size).Width / DeepestZoom;

    public override bool IsLike(PictureRule other) => other is BodyRule rule && rule.Body.GetType() == Body.GetType();

    // Around the body, there is no end. Upwards, the camera stops above it.
    public override View Hold(View view, View home) =>
        new(view.X, Math.Clamp(view.Y.High, -Math.PI / 2, Math.PI / 2), Math.Min(view.Width, 4 * home.Width));

    /// <summary>The view from another side, on the shorter way around the body.</summary>
    /// <param name="view">Where the camera is.</param>
    /// <param name="side">The side from which the body is to be seen.</param>
    public static View From(View view, (double Direction, double Height) side) =>
        view with { X = side.Direction + Math.Tau * Math.Round((view.X.High - side.Direction) / Math.Tau), Y = side.Height };

    /// <summary>What the camera sees at a place of the picture.</summary>
    public Photo PhotoOf(View view, PictureSize size) => new(Body, Steps, Knife, view, size);
}

using System.Numerics;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.JavaScript;
using Fractals.Core;
using Fractals.Web.Client.Controls;
using Fractals.Web.Client.Localization;
using Microsoft.AspNetCore.Components;

namespace Fractals.Web.Client.Interop;

/// <summary>Everything about a plane that does not change while it is shown.</summary>
/// <param name="Lang">The language of the numbers on its axes.</param>
/// <param name="Area">
/// The part that can be seen in every window. One step to the right is always as long as one step up, otherwise turning would look
/// like bending. So there is usually more to see on two sides.
/// </param>
/// <param name="Description">What there is to see, for people who cannot see it.</param>
/// <param name="Grid">What lies below the drawings.</param>
/// <param name="IsMovable">
/// It lies on a picture that can be moved and enlarged. There a handle may well be outside, and must stay there: whoever opens a link to a small part
/// of a picture wants to see that part, and not another picture. Otherwise a handle comes back into sight when the window becomes smaller.
/// </param>
public sealed record PlaneOptions(Lang Lang, Area Area, string Description, Grid Grid = Grid.Plane, bool IsMovable = false);

/// <summary>What lies below the drawings.</summary>
public enum Grid
{
    /// <summary>Lines in both directions and two axes with numbers: 1, 2, 3 and i, 2i, 3i.</summary>
    Plane,

    /// <summary>
    /// Only the number line. Drawings may leave it, but nothing shows that there are numbers beside it, and no "i" appears.
    /// </summary>
    Line,

    /// <summary>Nothing, for a picture in which the numbers do not matter.</summary>
    None,
}

/// <summary>How the points of a path are drawn.</summary>
public enum PathStyle
{
    Line,
    Dots,
    LineAndDots,
}

/// <summary>
/// The plane of numbers: a grid with axes, and on it arrows, paths, shapes, angles, dots, names and handles to drag. It appears in
/// <c>&lt;div id="..." class="plane"&gt;&lt;/div&gt;</c>. Everything has a name, and drawing something with the same name again
/// replaces it. What has been drawn first lies at the bottom.
/// </summary>
/// <remarks>
/// Create it in OnAfterRenderAsync and dispose it together with the component. It is drawn at most once per frame, and only when
/// something has changed.
/// </remarks>
public sealed partial class Plane : IDisposable
{
    private readonly string _id;
    private readonly Lang _lang;

    private Plane(string id, Lang lang) => (_id, _lang) = (id, lang);

    /// <summary>The part of the plane that can be seen now, at least the one from the options.</summary>
    public Area Visible => GetVisible(_id) is [double xMin, double yMin, double xMax, double yMax] ? new(xMin, yMin, xMax, yMax) : default;

    /// <summary>Loads the JavaScript and draws the empty plane.</summary>
    /// <param name="navigation">The service that knows the base address of the app.</param>
    /// <param name="id">The id of the element.</param>
    /// <param name="options">What it shows.</param>
    public static async Task<Plane> CreateAsync(NavigationManager navigation, string id, PlaneOptions options)
    {
        await JsModules.LoadAsync(navigation, "plane");
        (double xMin, double yMin, double xMax, double yMax) = options.Area;
        Create(id, options.Description, options.Lang.Culture().Name, xMin, yMin, xMax, yMax, NameOf(options.Grid), options.IsMovable);
        return new Plane(id, options.Lang);
    }

    /// <summary>Draws an arrow.</summary>
    /// <param name="name">For replacing or removing it later.</param>
    /// <param name="from">Where it begins.</param>
    /// <param name="to">Where its point is.</param>
    /// <param name="colour">Its colour.</param>
    /// <param name="label">What stands beyond its point.</param>
    /// <param name="isFaint">Thin and dashed, for something that only helps or that was there before.</param>
    public void DrawArrow(string name, Complex from, Complex to, Colour colour, string label = "", bool isFaint = false) =>
        UpdateArrow(_id, name, from.Real, from.Imaginary, to.Real, to.Imaginary, colour.CssVariable(), label, isFaint);

    /// <summary>Draws a path from point to point.</summary>
    /// <param name="name">For replacing or removing it later.</param>
    /// <param name="points">All points. They may lie outside of the visible part.</param>
    /// <param name="colour">Its colour.</param>
    /// <param name="style">As a line, as dots, or both.</param>
    /// <param name="thickness">The width of the line in pixels. Dots are three times as wide.</param>
    public void DrawPath(string name, Span<Complex> points, Colour colour, PathStyle style = PathStyle.Line, double thickness = 2) =>
        UpdatePath(_id, name, AsDoubles(points), colour.CssVariable(), style != PathStyle.Dots, style != PathStyle.Line, thickness);

    /// <summary>Draws tens of thousands of small dots. If two lie at the same place, the later one can be seen.</summary>
    /// <param name="name">For replacing or removing it later.</param>
    /// <param name="points">All dots. They may lie outside of the visible part.</param>
    /// <param name="kinds">For each dot the number of its colour in <paramref name="colours"/>.</param>
    /// <param name="size">The width of a dot in pixels.</param>
    /// <param name="colours">The colours.</param>
    public void DrawDots(string name, Span<Complex> points, Span<byte> kinds, double size, params IReadOnlyList<Colour> colours) =>
        UpdateDots(_id, name, AsDoubles(points), kinds, [.. colours.Select(colour => colour.CssVariable())], size, isInPlane: false);

    /// <summary>Draws a picture made of square dots, for example one for every start of a path.</summary>
    /// <param name="name">For replacing or removing it later.</param>
    /// <param name="points">The middles of all dots. They may lie outside of the visible part.</param>
    /// <param name="kinds">For each dot the number of its colour in <paramref name="colours"/>.</param>
    /// <param name="side">How wide a dot is in the plane. If it is as wide as the distance of the dots, there are no gaps.</param>
    /// <param name="colours">The colours as in CSS, "#ffc043".</param>
    public void DrawMosaic(string name, Span<Complex> points, Span<byte> kinds, double side, string[] colours) =>
        UpdateDots(_id, name, AsDoubles(points), kinds, colours, side, isInPlane: true);

    /// <summary>Draws a shape with a pale filling.</summary>
    /// <param name="name">For replacing or removing it later.</param>
    /// <param name="corners">Its corners. The last one is connected to the first.</param>
    /// <param name="colour">Its colour.</param>
    public void DrawShape(string name, Span<Complex> corners, Colour colour) =>
        UpdateShape(_id, name, AsDoubles(corners), colour.CssVariable());

    /// <summary>Draws an angle as an arc with a small point that shows the direction. It has the same size at every scale.</summary>
    /// <param name="name">For replacing or removing it later.</param>
    /// <param name="centre">The corner of the angle.</param>
    /// <param name="from">Where it begins, in radians.</param>
    /// <param name="to">
    /// Where it ends. More than <paramref name="from"/> means a turn to the left. For the direction of a number, use
    /// <see cref="PlaneNumber.Direction"/>.
    /// </param>
    /// <param name="colour">Its colour.</param>
    /// <param name="label">What stands beside it, for example "56°".</param>
    /// <param name="radius">The distance from the corner in pixels, so that several angles can lie around each other.</param>
    public void DrawAngle(string name, Complex centre, double from, double to, Colour colour, string label = "", double radius = 36) =>
        UpdateAngle(_id, name, centre.Real, centre.Imaginary, from, to, radius, colour.CssVariable(), label);

    /// <summary>Draws a dot with a name beside it, or only the name.</summary>
    /// <param name="name">For replacing or removing it later.</param>
    /// <param name="place">Where it is.</param>
    /// <param name="label">What stands beside it.</param>
    /// <param name="colour">Its colour.</param>
    /// <param name="hasDot">False for the name alone, which then stands exactly at the place.</param>
    /// <param name="isBelow">True for a name to the lower right of the dot, where there is more room than above it.</param>
    public void DrawLabel(string name, Complex place, string label, Colour colour, bool hasDot = true, bool isBelow = false) =>
        UpdateLabel(_id, name, place.Real, place.Imaginary, label, colour.CssVariable(), hasDot, isBelow);

    /// <summary>Draws a goal that the visitor should reach: a ring, which is filled as soon as they are there.</summary>
    /// <param name="name">For replacing or removing it later.</param>
    /// <param name="place">Where it is.</param>
    /// <param name="label">What stands above it.</param>
    /// <param name="isReached">Whether it is filled.</param>
    public void DrawGoal(string name, Complex place, string label, bool isReached) =>
        UpdateGoal(_id, name, place.Real, place.Imaginary, label, Colour.Chalk.CssVariable(), isReached);

    /// <summary>Removes what has been drawn with this name, if there is something.</summary>
    public void Remove(string name) => Remove(_id, name);

    /// <summary>Shows another part of the plane.</summary>
    public void Show(Area area) => Show(_id, area.XMin, area.YMin, area.XMax, area.YMax);

    /// <summary>Changes what lies below the drawings, for example when a chapter leaves the number line.</summary>
    public void ShowGrid(Grid grid) => ShowGrid(_id, NameOf(grid));

    /// <summary>Shows or hides the circle with the radius 1 around 0.</summary>
    public void ShowUnitCircle(bool isShown) => ShowUnitCircle(_id, isShown);

    /// <summary>
    /// Adds a point that the visitor can move with the mouse, a finger or the keys. It is only a ring: draw an arrow or a dot to the
    /// same place, in <paramref name="moved"/> as well.
    /// </summary>
    /// <param name="name">What a screen reader calls it, for example "z".</param>
    /// <param name="place">Where it is at first.</param>
    /// <param name="colour">Its colour.</param>
    /// <param name="track">Where it may go.</param>
    /// <param name="moved">Called with the new place, at most once per frame.</param>
    /// <param name="describe">How a screen reader says the place. If it is left out: "2 + 3i", and on a circle "56°".</param>
    public Handle AddHandle(string name, Complex place, Colour colour, Track track, Action<Complex> moved, Func<Complex, string>? describe = null)
    {
        var handle = new Handle(this, name, track, moved, describe ?? (z => track.Describe(_lang, z)));
        AddHandle(_id, name, track.IsFlat ? _lang.Pick("2D slider", "2D-Regler") : "", colour.CssVariable(), handle.Drag, handle.Step);
        handle.MoveTo(place);
        return handle;
    }

    /// <summary>Takes a point away again that was there for the visitor to move.</summary>
    /// <param name="name">Its name in <see cref="AddHandle(string, Complex, Colour, Track, Action{Complex}, Func{Complex, string}?)"/>.</param>
    public void RemoveHandle(string name) => RemoveHandle(_id, name);

    /// <summary>True if everything can be found on the canvas, in its colour and where it should be. For tests.</summary>
    public bool IsDrawn() => IsDrawn(_id);

    public void Dispose() => Dispose(_id);

    internal void MoveHandle(string name, Complex place, string text) => MoveHandle(_id, name, place.Real, place.Imaginary, text);

    private static string NameOf(Grid grid) => grid switch
    {
        Grid.Plane => "plane",
        Grid.Line => "line",
        _ => "none",
    };

    // A complex number is nothing but two doubles, so nothing has to be copied.
    private static Span<double> AsDoubles(Span<Complex> points) => MemoryMarshal.Cast<Complex, double>(points);

    [JSImport("create", "plane")]
    private static partial void Create(string id, string description, string locale, double xMin, double yMin, double xMax, double yMax,
        string grid, bool isMovable);

    [JSImport("updateArrow", "plane")]
    private static partial void UpdateArrow(string id, string name, double fromX, double fromY, double toX, double toY, string colour, string label, bool isFaint);

    [JSImport("updatePath", "plane")]
    private static partial void UpdatePath(string id, string name, [JSMarshalAs<JSType.MemoryView>] Span<double> points, string colour,
        bool hasLine, bool hasDots, double thickness);

    [JSImport("updateDots", "plane")]
    private static partial void UpdateDots(string id, string name, [JSMarshalAs<JSType.MemoryView>] Span<double> points,
        [JSMarshalAs<JSType.MemoryView>] Span<byte> kinds, string[] colours, double size, bool isInPlane);

    [JSImport("updateShape", "plane")]
    private static partial void UpdateShape(string id, string name, [JSMarshalAs<JSType.MemoryView>] Span<double> corners, string colour);

    [JSImport("updateAngle", "plane")]
    private static partial void UpdateAngle(string id, string name, double x, double y, double from, double to, double radius, string colour, string label);

    [JSImport("updateLabel", "plane")]
    private static partial void UpdateLabel(string id, string name, double x, double y, string label, string colour, bool hasDot, bool isBelow);

    [JSImport("updateGoal", "plane")]
    private static partial void UpdateGoal(string id, string name, double x, double y, string label, string colour, bool isReached);

    [JSImport("remove", "plane")]
    private static partial void Remove(string id, string name);

    [JSImport("show", "plane")]
    private static partial void Show(string id, double xMin, double yMin, double xMax, double yMax);

    [JSImport("showGrid", "plane")]
    private static partial void ShowGrid(string id, string grid);

    [JSImport("showUnitCircle", "plane")]
    private static partial void ShowUnitCircle(string id, bool isShown);

    [JSImport("addHandle", "plane")]
    private static partial void AddHandle(string id, string name, string kind, string colour,
        [JSMarshalAs<JSType.Function<JSType.Number, JSType.Number>>] Action<double, double> drag,
        [JSMarshalAs<JSType.Function<JSType.Number, JSType.Number>>] Action<int, int> step);

    [JSImport("moveHandle", "plane")]
    private static partial void MoveHandle(string id, string name, double x, double y, string text);

    [JSImport("removeHandle", "plane")]
    private static partial void RemoveHandle(string id, string name);

    [JSImport("visible", "plane")]
    private static partial double[] GetVisible(string id);

    [JSImport("isDrawn", "plane")]
    private static partial bool IsDrawn(string id);

    [JSImport("dispose", "plane")]
    private static partial void Dispose(string id);
}

/// <summary>A point that the visitor can move, see <see cref="Plane.AddHandle(string, Complex, Colour, Track, Action{Complex}, Func{Complex, string}?)"/>.</summary>
public sealed class Handle
{
    private readonly Plane _plane;
    private readonly string _name;
    private readonly Track _track;
    private readonly Action<Complex> _moved;
    private readonly Func<Complex, string> _describe;

    internal Handle(Plane plane, string name, Track track, Action<Complex> moved, Func<Complex, string> describe) =>
        (_plane, _name, _track, _moved, _describe) = (plane, name, track, moved, describe);

    public Complex Place { get; private set; }

    /// <summary>Moves it from C#, for example back to its beginning. Nobody is told about it.</summary>
    public void MoveTo(Complex place)
    {
        Place = place;
        _plane.MoveHandle(_name, place, _describe(place));
    }

    internal void Drag(double x, double y) => Go(_track.Nearest(new Complex(x, y), _plane.Visible));

    internal void Step(int right, int up) => Go(_track.Step(Place, right, up, _plane.Visible));

    private void Go(Complex place)
    {
        if (place != Place)
        {
            MoveTo(place);
            _moved(place);
        }
    }
}

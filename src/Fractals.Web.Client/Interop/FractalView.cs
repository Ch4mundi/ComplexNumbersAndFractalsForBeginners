using System.Numerics;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.JavaScript;
using Fractals.Core;
using Fractals.Web.Client.Demos;
using Microsoft.AspNetCore.Components;

namespace Fractals.Web.Client.Interop;

/// <summary>What a fractal view shows.</summary>
public abstract record PictureRule
{
    /// <summary>The part of the plane that can be seen at the beginning.</summary>
    public abstract Area Home { get; }

    /// <summary>True for a picture in which nothing is black, even if some points take longer than the limit.</summary>
    public virtual bool IsDust => false;

    /// <summary>True for the Mandelbrot set, the only one that can be drawn as <see cref="Differences"/>, and so to 10 trillion times.</summary>
    public virtual bool CanGoDeep => false;

    /// <summary>After so many steps the search ends.</summary>
    public virtual int StepLimit(View view) => view.StepLimit;

    /// <summary>The smallest width for which the seven digits of the graphics card are enough.</summary>
    public virtual double Deepest(PictureSize size) => View.DeepestWithoutDifferences(size);

    /// <summary>True if the visitor should keep the same view when this replaces the other one.</summary>
    public abstract bool IsLike(PictureRule other);

    /// <summary>The allowed view that is closest to this one, so that nobody gets lost.</summary>
    /// <param name="view">Where the visitor wants to go.</param>
    /// <param name="home">The view at the beginning.</param>
    public virtual View Hold(View view, View home) => view.Near(home);
}

/// <summary>A picture in the plane.</summary>
public abstract record FlatRule : PictureRule
{
    /// <summary>The colour of a point, or null if it is black. The graphics card does the same.</summary>
    public abstract (byte Red, byte Green, byte Blue)? ColourAt(Complex point, int limit, Colouring colouring);
}

/// <summary>A picture of the Mandelbrot family: the colours say how fast a path flees.</summary>
/// <param name="Family">The rule for one step.</param>
/// <param name="JuliaC">
/// The number that is added in every step. Then this is a Julia picture, in which every point is the start of an orbit. Without it,
/// it is a Mandelbrot picture: every orbit starts at 0, and the point is the number that is added.
/// </param>
public sealed record FractalRule(Family Family, Complex? JuliaC = null) : FlatRule
{
    public override Area Home => JuliaC is null ? Family.MapArea : Family.JuliaArea;

    /// <summary>True for a Julia picture that is dust. Following the path from 0 takes a moment.</summary>
    public override bool IsDust => JuliaC is { } c && JuliaSet.IsDust(Family, c);

    public override bool CanGoDeep => JuliaC is null && Family == Family.Mandelbrot;

    /// <summary>
    /// After so many steps the search ends. In a Julia picture that is dust, whole areas can take hundreds of steps, and with too few all
    /// of them would get the same colour.
    /// </summary>
    public override int StepLimit(View view) => view.StepLimit + (JuliaC is null ? 0 : 700);

    public override bool IsLike(PictureRule other) => other is FractalRule rule && rule.Family == Family && rule.JuliaC is null == JuliaC is null;

    public override (byte Red, byte Green, byte Blue)? ColourAt(Complex point, int limit, Colouring colouring)
    {
        (Complex start, Complex c) = JuliaC is { } fixedC ? (point, fixedC) : (0, point);
        return Escape.Smooth(Family, start, c, limit) is { } smooth
            ? colouring.At(colouring.HasBands ? Escape.Count(Family, start, c, limit) : 0, smooth)
            : null;
    }
}

/// <summary>A Newton picture: the colours say which solution a path finds. Black is what finds none.</summary>
/// <param name="Solutions">The solutions of the equation, <see cref="Palette.MostSolutions"/> at most.</param>
/// <param name="Frame">The part of the plane that can be seen at the beginning.</param>
/// <param name="IsMap">
/// Without it, every point is the start of a path. With it, every point is the place of the last solution, and the path starts in the middle
/// of all solutions, because this one start decides whether there is something black in the picture for this place.
/// </param>
/// <param name="StepLength">1 is Newton's rule. See <see cref="Newton.NextWith"/>.</param>
public sealed record NewtonRule(IReadOnlyList<Complex> Solutions, Area Frame, bool IsMap = false, double StepLength = 1) : FlatRule
{
    public override Area Home => Frame;

    // Four times as wide as for numbers up to 2: up to 8, neighbouring floats lie four times as far apart.
    public override double Deepest(PictureSize size) => 4 * View.DeepestWithoutDifferences(size);

    public override bool IsLike(PictureRule other) => other is NewtonRule rule && rule.IsMap == IsMap && rule.Frame == Frame;

    /// <summary>What the path finds that belongs to this point.</summary>
    public Found? Find(Complex point, int limit)
    {
        Complex[] solutions = [.. Solutions];
        if (!IsMap)
        {
            return Newton.FindWith(StepLength, point, limit, solutions);
        }

        solutions[^1] = point;
        return Newton.FindWith(StepLength, Newton.Middle(solutions), limit, solutions);
    }

    public override (byte Red, byte Green, byte Blue)? ColourAt(Complex point, int limit, Colouring colouring) =>
        Find(point, limit) is { } found ? colouring.At(found) : null;
}

/// <summary>What the graphics card has counted for one pixel.</summary>
/// <param name="Solution">In a Newton picture the number of the solution that was found, beginning with 1. Otherwise 0.</param>
/// <param name="Steps">The number of steps, or the limit if nothing has happened until then.</param>
/// <param name="Smooth">The same with decimals, or -1000 instead of the limit.</param>
public readonly record struct Counted(int Solution, int Steps, double Smooth)
{
    private const int StepBits = 24;

    /// <summary>Unpacks the two numbers of a pixel in a picture of the plane.</summary>
    public static Counted From(uint first, uint second) =>
        new((int)(first >> StepBits), (int)(first & (1u << StepBits) - 1), BitConverter.UInt32BitsToSingle(second));
}

/// <summary>Something that a fractal view wants to have explained to the visitor.</summary>
public enum FractalNote
{
    /// <summary>The wheel has scrolled the page, because the picture has not been clicked yet.</summary>
    Wheel,

    /// <summary>One finger has scrolled the page. Two fingers would move the picture.</summary>
    Finger,

    /// <summary>The visitor wants to go deeper than possible.</summary>
    Deepest,

    /// <summary>The browser has taken the graphics card away for a while.</summary>
    Lost,

    /// <summary>The graphics card is there again.</summary>
    Restored,

    /// <summary>The graphics card does not accept the program.</summary>
    Broken,
}

/// <summary>
/// A fractal that the visitor can move and zoom, drawn by the graphics card in <c>&lt;div id="..." class="fractal"&gt;&lt;/div&gt;</c>.
/// Most pages use it through <see cref="Controls.FractalFrame"/>.
/// </summary>
/// <remarks>Create it in OnAfterRenderAsync and dispose it together with the component. A page has at most two.</remarks>
public sealed partial class FractalView : IDisposable
{
    private const int PaletteSize = 1024;

    private readonly string _id;
    private readonly string _description;
    private readonly Action _changed;
    private readonly Action<FractalNote> _noted;

    private PictureRule _rule = new FractalRule(Family.Mandelbrot);
    private bool _allFlee;
    private Colouring? _colouring;
    private PictureSize _size;
    private int? _limit;
    private View? _view;
    private View? _sent;
    private bool _isAtHome = true;
    private ReferenceOrbit? _reference;
    private (TwoDoubles X, TwoDoubles Y)? _pointer;

    private FractalView(string id, string description, Action changed, Action<FractalNote> noted) =>
        (_id, _description, _changed, _noted) = (id, description, changed, noted);

    /// <summary>False if this browser cannot use the graphics card. Then <see cref="ShowStillAsync"/> is all there is.</summary>
    public bool IsSupported { get; private set; }

    /// <summary>The fractal that is shown.</summary>
    public PictureRule Rule => _rule;

    /// <summary>What can be seen now. Null as long as the element has no size.</summary>
    public View? View => _view;

    /// <summary>The size of the picture in pixels of the screen.</summary>
    public PictureSize Size => _size;

    /// <summary>The part of the plane that can be seen now, for whatever lies on the picture.</summary>
    public Area Area
    {
        get
        {
            if (_view is null)
            {
                return default;
            }

            (double x, double y, double halfHeight) = (_view.X.High, _view.Y.High, _view.Width / 2 * _size.Height / _size.Width);
            return new Area(x - _view.Width / 2, y - halfHeight, x + _view.Width / 2, y + halfHeight);
        }
    }

    /// <summary>How many times larger everything appears than at the beginning.</summary>
    public double Zoom => _view is null ? 1 : Home.Width / _view.Width;

    /// <summary>After so many steps the card gives up. Then the point counts as staying inside, unless the picture is dust.</summary>
    public int Limit => _limit ?? (_view is null ? 0 : _rule.StepLimit(_view));

    /// <summary>The name of the graphics card, if the browser tells it.</summary>
    public string CardName => IsSupported ? GetCardName(_id) : "";

    /// <summary>What can be seen at the beginning.</summary>
    public View Home => View.Around(_rule.Home, _size);

    /// <summary>
    /// True until the visitor or the program goes somewhere else, and again when they are back. Then the whole fractal can be seen, whatever the size.
    /// </summary>
    public bool IsAtHome => _isAtHome || _view is { } view && view.IsLike(Home, _size);

    // The smallest width. The start is wider in a wide window, and the zoom that the visitor reads must end at the same number everywhere.
    private double Deepest => _rule.CanGoDeep ? Home.Width / View.DeepestZoom : _rule.Deepest(_size);

    /// <summary>Loads the JavaScript and prepares the graphics card.</summary>
    /// <param name="navigation">The service that knows the base address of the app.</param>
    /// <param name="id">The id of the element.</param>
    /// <param name="description">What there is to see, for people who cannot see it.</param>
    /// <param name="changed">Called after the visitor has moved or zoomed.</param>
    /// <param name="noted">Called when the visitor needs an explanation.</param>
    /// <param name="sharpness">Pixels of the picture for each pixel of the page. 0 means as many as the screen has, but at most 2.</param>
    public static async Task<FractalView> CreateAsync(
        NavigationManager navigation, string id, string description, Action changed, Action<FractalNote> noted, double sharpness = 0)
    {
        await JsModules.LoadAsync(navigation, "fractal");
        var view = new FractalView(id, description, changed, noted);
        view.IsSupported = Create(id, description, sharpness, view.Resized, view.Moved, view.Zoomed, view.Noted);
        return view;
    }

    /// <summary>Shows a fractal. If only something like the number c of a Julia picture has changed, the view stays where it is.</summary>
    /// <param name="rule">The fractal.</param>
    public void Show(PictureRule rule)
    {
        bool isSameKind = rule.IsLike(_rule);
        _rule = rule;
        _allFlee = rule.IsDust;
        if (isSameKind)
        {
            Send();
        }
        else
        {
            GoHome();
        }
    }

    /// <summary>Shows a fractal at a certain place. All is sent at once, so nothing is counted that nobody will see.</summary>
    /// <param name="rule">The fractal.</param>
    /// <param name="view">What is to be seen, or null for the beginning.</param>
    /// <param name="limit">See <see cref="SetLimit"/>.</param>
    public void Show(PictureRule rule, View? view, int? limit)
    {
        (_allFlee, _limit) = (rule == _rule ? _allFlee : rule.IsDust, limit);
        _rule = rule;
        if (view is null || _size.Width == 0)
        {
            GoHome();
        }
        else
        {
            Stay(_id); // not in LookAt: during a flight, this would throw away the movement with which the visitor wants to stop it
            LookAt(view);
        }
    }

    /// <summary>Changes the colours. Nothing has to be counted again.</summary>
    public void Paint(Colouring colouring)
    {
        if (colouring != _colouring)
        {
            _colouring = colouring;
            Paint(_id, StripsOf(colouring.Palette), 1 + Palette.MostSolutions, colouring.Density, colouring.Shift, colouring.HasBands);
        }
    }

    /// <summary>Sets the number of steps after which a point counts as staying inside, or null to let it grow with the zoom.</summary>
    public void SetLimit(int? limit)
    {
        _limit = limit;
        Send();
    }

    /// <summary>Goes back to the beginning.</summary>
    public void GoHome()
    {
        Stay(_id);
        _isAtHome = true;
        if (_size.Width > 0)
        {
            _view = Home;
            Send();
            _changed();
        }
    }

    /// <summary>Goes to a certain place.</summary>
    /// <param name="view">What is to be seen.</param>
    /// <param name="towards">
    /// For a flight, the place where it ends. All pictures on the way are then compared with the orbit of this place, as long as it can
    /// be seen, and no other one has to be calculated.
    /// </param>
    public void LookAt(View view, (TwoDoubles X, TwoDoubles Y)? towards = null)
    {
        _isAtHome = false;
        _pointer = towards ?? (view.X, view.Y);
        _view = view with { Width = Math.Max(view.Width, _rule.CanGoDeep ? Math.Min(Deepest, View.DeepestWithDifferences) : Deepest) };
        Send();
        _changed();
    }

    /// <summary>Zooms around the middle, in a short movement.</summary>
    public void ZoomBy(double factor) => Glide(_id, factor);

    /// <summary>Fulfilled when the picture is complete and sharp.</summary>
    public Task FinishedAsync() => IsSupported ? Finished(_id) : Task.CompletedTask;

    /// <summary>The two numbers that the graphics card has written for each of some pixels. For tests.</summary>
    /// <param name="pixels">Column and row, counted from the upper left corner. Those of one row should follow each other.</param>
    /// <returns>Empty if the picture is not finished.</returns>
    public (uint First, uint Second)[] Read(IReadOnlyCollection<(int Column, int Row)> pixels)
    {
        double[] numbers = Read(_id, [.. pixels.Select(pixel => pixel.Column)], [.. pixels.Select(pixel => pixel.Row)]);
        return [.. numbers.Chunk(2).Select(pixel => ((uint)pixel[0], (uint)pixel[1]))];
    }

    /// <summary>Calculates a small picture in C#, for browsers that cannot use the graphics card.</summary>
    /// <param name="stop">Stops the calculation.</param>
    /// <param name="seen">What is to be seen in a picture of this size. Without it, this is the beginning.</param>
    /// <exception cref="OperationCanceledException">It has been stopped.</exception>
    public async Task ShowStillAsync(CancellationToken stop, Func<PictureSize, View>? seen = null)
    {
        PictureSize size = _rule is BodyRule ? new(240, 144) : new(400, 240); // a ray takes many more steps than a point
        View view = seen?.Invoke(size) ?? View.Around(_rule.Home, size);
        Colouring colouring = _colouring ?? new Colouring(Palette.Classic);
        var pixels = new byte[4 * size.Width * size.Height];
        await Portions.CalculateAsync(0, size.Height, row => StillPicture.DrawRow(pixels, row, _rule, view, size, colouring, _allFlee), (_, _) => { }, stop);
        ShowStill(_id, _description, pixels, size.Width, size.Height);
    }

    public void Dispose() => Dispose(_id);

    private void Resized(int width, int height)
    {
        _size = new PictureSize(width, height);
        _view = _isAtHome || _view is null ? Home : _view with { Width = Math.Max(_view.Width, Deepest) };
        _sent = null; // the old picture is gone
        Send();
        _changed();
    }

    private void Moved(double right, double down)
    {
        if (_view is not null)
        {
            Go(_view.MoveBy(right, down, _size));
        }
    }

    private void Zoomed(double factor, double right, double down)
    {
        if (_view is null)
        {
            return;
        }

        _pointer = _view.At(right, down, _size);

        // The widest view is four times as wide as the beginning. Going there step by step must not move the picture to the side.
        factor = Math.Max(factor, _view.Width / (4 * Home.Width));
        View closer = _view.ZoomAround(factor, right, down, _size, Deepest);
        if (factor > 1 && _view.Width < Deepest * 1.0001) // not compared with the closer view: a gentle zoom begins with steps that hardly change anything
        {
            _noted(FractalNote.Deepest);
        }

        Go(closer);
    }

    private void Go(View view)
    {
        _isAtHome = false;
        _view = _rule.Hold(view, Home);
        Send();
        _changed();
    }

    private void Noted(string what)
    {
        switch (what)
        {
            case "home":
                GoHome();
                break;
            case "wheel":
                _noted(FractalNote.Wheel);
                break;
            case "finger":
                _noted(FractalNote.Finger);
                break;
            case "lost":
                _noted(FractalNote.Lost);
                break;
            case "restored":
                _noted(FractalNote.Restored);
                break;
            case "broken":
                IsSupported = false;
                _noted(FractalNote.Broken);
                break;
        }
    }

    private void Send()
    {
        if (_view is null || _size.Width == 0)
        {
            return;
        }

        (double factor, double right, double up) = (_sent ?? _view).Within(_view, _size);
        _sent = _view;
        if (_rule is BodyRule body)
        {
            (string name, Complex c) = body.Body is JuliaBody julia ? ("julia", julia.C) : ("bulb", 0);
            (Point3 toRight, Point3 toTop, Point3 back) = Photo.CameraAt(_view.X.High, _view.Y.High);
            ShowBody(_id, name, body.Body.Power, c.Real, c.Imaginary, Limit, body.Knife,
                [toRight.X, toRight.Y, toRight.Z, toTop.X, toTop.Y, toTop.Z, back.X, back.Y, back.Z], _view.PixelStep(_size), factor);
            return;
        }

        (double X, double Y) fromReference = (0, 0);
        if (_rule.CanGoDeep)
        {
            ReferenceOrbit reference = Reference(_view);
            fromReference = ((_view.X - reference.X).High, (_view.Y - reference.Y).High);
        }

        // Power, fold, whether the point is a start, c, the solutions and the length of the steps. Without solutions, it is a picture of the
        // Mandelbrot family.
        (int Power, Fold Fold, bool IsStart, Complex C, IReadOnlyList<Complex> Solutions, double StepLength) rule = _rule switch
        {
            FractalRule family => (family.Family.Power, family.Family.Fold, family.JuliaC is not null, family.JuliaC ?? 0, [], 1),
            NewtonRule newton => (0, Fold.None, !newton.IsMap, 0, newton.Solutions, newton.StepLength),
            _ => throw new NotSupportedException($"The graphics card has no program for {_rule.GetType().Name}."),
        };
        Show(_id, rule.Power, (int)rule.Fold, rule.IsStart, _rule.CanGoDeep, _view.X.High, _view.Y.High, _view.PixelStep(_size), Limit, _allFlee,
            rule.C.Real, rule.C.Imaginary, [.. rule.Solutions.SelectMany(solution => new[] { solution.Real, solution.Imaginary })], rule.StepLength,
            fromReference.X, fromReference.Y, factor, right, up);
    }

    // The orbit with which all pixels are compared. The best point for it is the one below the pointer: it stays in the picture while the
    // visitor zooms, so that the same orbit serves all the way down and only has to become longer.
    private ReferenceOrbit Reference(View view)
    {
        bool isNew = _reference is null || !_reference.Fits(view);
        if (isNew)
        {
            _reference = _pointer is { } pointer ? new ReferenceOrbit(pointer.X, pointer.Y) : new ReferenceOrbit(view.X, view.Y);
            if (!_reference.Fits(view))
            {
                _reference = new ReferenceOrbit(view.X, view.Y);
            }
        }

        if (_reference!.ExtendTo(Limit) || isNew)
        {
            SetOrbit(_id, MemoryMarshal.AsBytes(_reference.Points));
        }

        return _reference;
    }

    // The colours for the steps until a path flees, and then those of each solution.
    private static byte[] StripsOf(Palette palette) =>
        [.. palette.Strip(PaletteSize), .. palette.ForSolutions.SelectMany(solution => solution.Strip(PaletteSize))];

    [JSImport("create", "fractal")]
    private static partial bool Create(string id, string description, double sharpness,
        [JSMarshalAs<JSType.Function<JSType.Number, JSType.Number>>] Action<int, int> resized,
        [JSMarshalAs<JSType.Function<JSType.Number, JSType.Number>>] Action<double, double> moved,
        [JSMarshalAs<JSType.Function<JSType.Number, JSType.Number, JSType.Number>>] Action<double, double, double> zoomed,
        [JSMarshalAs<JSType.Function<JSType.String>>] Action<string> noted);

    [JSImport("show", "fractal")]
    private static partial void Show(string id, int power, int fold, bool isStart, bool hasDifferences, double centreX, double centreY,
        double pixelStep, int limit, bool allFlee, double juliaX, double juliaY, double[] solutions, double stepLength, double fromX, double fromY,
        double factor, double right, double up);

    [JSImport("showBody", "fractal")]
    private static partial void ShowBody(string id, string body, int power, double juliaX, double juliaY, int limit, double knife, double[] camera,
        double pixelStep, double factor);

    [JSImport("setOrbit", "fractal")]
    private static partial void SetOrbit(string id, [JSMarshalAs<JSType.MemoryView>] Span<byte> points);

    [JSImport("paint", "fractal")]
    private static partial void Paint(string id, [JSMarshalAs<JSType.MemoryView>] Span<byte> strips, int rows, double density, double shift, bool hasBands);

    [JSImport("glide", "fractal")]
    private static partial void Glide(string id, double factor);

    [JSImport("stay", "fractal")]
    private static partial void Stay(string id);

    [JSImport("finished", "fractal")]
    private static partial Task Finished(string id);

    [JSImport("read", "fractal")]
    private static partial double[] Read(string id, int[] columns, int[] rows);

    [JSImport("cardName", "fractal")]
    private static partial string GetCardName(string id);

    [JSImport("showStill", "fractal")]
    private static partial void ShowStill(string id, string description, [JSMarshalAs<JSType.MemoryView>] Span<byte> pixels, int width, int height);

    [JSImport("dispose", "fractal")]
    private static partial void Dispose(string id);
}

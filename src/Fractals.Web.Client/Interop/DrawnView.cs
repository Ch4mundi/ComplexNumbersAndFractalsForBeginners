using System.Diagnostics;
using System.Runtime.InteropServices.JavaScript;
using Fractals.Core;
using Fractals.Core.Drawn;
using Fractals.Core.Recipes;
using Microsoft.AspNetCore.Components;

namespace Fractals.Web.Client.Interop;

/// <summary>
/// Copies or a cloud that the visitor can move and zoom, drawn by C# in <c>&lt;div id="..." class="drawn"&gt;&lt;/div&gt;</c>. It needs no graphics
/// card.
/// </summary>
/// <remarks>
/// A new picture takes a moment. Until it shows more than the last one, the last one is moved and enlarged to the place that it has in the present view.
/// Create it in OnAfterRenderAsync and dispose it together with the component.
/// </remarks>
public sealed partial class DrawnView : MovableView, IDisposable
{
    // C# has to colour all pixels again and again. For more of them, a picture that follows a hand would come too late.
    private const double MostPixelsOfCopies = 2_500_000, MostPixelsOfACloud = 900_000;

    // While C# calculates, the browser can neither draw nor react.
    private static readonly TimeSpan s_portion = TimeSpan.FromMilliseconds(12);

    // So long a picture that is not finished stays at least, and colouring takes at most a fifth of the time.
    private static readonly TimeSpan s_shortest = TimeSpan.FromMilliseconds(80);
    private const int RestBetweenPictures = 4;

    // When the visitor has gone on meanwhile, a picture that nobody has seen yet may take so much longer before it is given up.
    private static readonly TimeSpan s_patience = TimeSpan.FromMilliseconds(250);

    private readonly string _id;
    private readonly CancellationTokenSource _stop = new();
    private Motif _motif = new CopiesMotif(Pattern.Dragon);
    private Colouring _colours = new(Palette.Classic);
    private int[] _pixels = [];

    private Drawing? _shown; // what the visitor sees
    private Drawing? _next; // what is being drawn. The same one as soon as it can be seen, and null when it is finished
    private bool _isAsked; // something else has to be drawn next
    private long _askedAt;
    private bool _isRepainted;
    private bool _isInSight;
    private TaskCompletionSource _change = new();

    private DrawnView(string id, Action changed, Action<FractalNote> noted) : base(changed, noted) => _id = id;

    /// <summary>Called whenever the visitor sees another state of the picture.</summary>
    public event Action? Developed;

    /// <summary>The picture that can be seen, or null if there is none yet.</summary>
    public DrawnPicture? Picture => _shown?.Picture;

    /// <summary>True if the visitor sees what they want to see, and nothing about it will change any more.</summary>
    public bool IsFinished => _next is null && !_isAsked && !_isRepainted && _shown is not null;

    protected override Area HomeArea => _motif.Home;

    protected override double Deepest => Home.Width / _motif.DeepestZoom;

    /// <summary>Puts an empty picture on the page.</summary>
    /// <param name="navigation">The service that knows the base address of the app.</param>
    /// <param name="id">The id of the element.</param>
    /// <param name="description">What there is to see, for people who cannot see it.</param>
    /// <param name="changed">Called after the visitor has moved or zoomed.</param>
    /// <param name="noted">Called when the visitor needs an explanation.</param>
    public static async Task<DrawnView> CreateAsync(
        NavigationManager navigation, string id, string description, Action changed, Action<FractalNote> noted)
    {
        await JsModules.LoadAsync(navigation, "drawn");
        var view = new DrawnView(id, changed, noted);
        Create(id, description, view.Resized, view.SeenOrNot, view.Moved, view.Zoomed, view.Noted);
        _ = view.WorkAsync();
        return view;
    }

    /// <summary>Shows a motif at a certain place.</summary>
    /// <param name="motif">One for which <see cref="DrawnPicture.IsFor"/> is true.</param>
    /// <param name="view">What is to be seen, or null for the beginning.</param>
    /// <param name="colours">Its colours.</param>
    public void Show(Motif motif, View? view, Colouring colours)
    {
        bool isThere = motif.Equals(_motif) && (view is null ? IsAtHome : View?.IsLike(view, Size) == true);
        _motif = motif;
        Paint(colours);
        if (isThere)
        {
            return;
        }

        if (view is null || Size.Width == 0)
        {
            GoHome();
        }
        else
        {
            Stay();
            Go(view);
        }
    }

    /// <summary>Changes the colours. Nothing has to be drawn again.</summary>
    public void Paint(Colouring colours)
    {
        if (colours != _colours)
        {
            (_colours, _isRepainted) = (colours, true);
            _change.TrySetResult();
        }
    }

    public override void ZoomBy(double factor) => Glide(_id, factor);

    public void Dispose()
    {
        _stop.Cancel();
        _change.TrySetResult();
        Dispose(_id);
    }

    protected override void Stay() => Stay(_id);

    protected override void Send()
    {
        if (View is null)
        {
            return;
        }

        if (_shown is { } old && IsRelated(old.Motif, _motif))
        {
            (double factor, double right, double up) = old.Picture.View.Within(View, Size);
            Place(_id, factor, right, up);
        }

        if (!_isAsked)
        {
            (_isAsked, _askedAt) = (true, Stopwatch.GetTimestamp());
        }

        _change.TrySetResult();
    }

    /// <summary>True if a place in the one picture has something to do with the same place in the other one.</summary>
    private static bool IsRelated(Motif one, Motif other) => (one, other) switch
    {
        (CopiesMotif a, CopiesMotif b) => a.Pattern == b.Pattern,
        (CloudMotif a, CloudMotif b) => a.Attractor == b.Attractor,
        _ => false,
    };

    private void SeenOrNot(bool isInSight)
    {
        _isInSight = isInSight;
        _change.TrySetResult();
    }

    private async Task WorkAsync()
    {
        long developed = 0;
        TimeSpan rest = default;
        try
        {
            while (!_stop.IsCancellationRequested)
            {
                bool canBegin = _isAsked && View is not null && Size.Width > 0;
                if (!_isInSight || !(canBegin || _next is not null || _isRepainted))
                {
                    _change = new TaskCompletionSource();
                    await _change.Task;
                    continue;
                }

                if (canBegin && (_next is null || _next == _shown || Stopwatch.GetElapsedTime(_askedAt) > s_patience))
                {
                    Begin();
                }

                bool isNew = _next != _shown, isRepainted = _isRepainted && _shown is not null && _shown.Motif.Equals(_motif);
                if (_next is { } next)
                {
                    bool goesOn = GoOn(next.Picture);
                    if (isNew ? next.CanReplace(_shown) : next.Picture.Progress != next.Shown && (!goesOn || Stopwatch.GetElapsedTime(developed) > rest))
                    {
                        _shown = next;
                        isRepainted = true;
                    }

                    if (!goesOn)
                    {
                        _next = null;
                        Developed?.Invoke(); // not only when there are new pixels: the page says whether the picture is finished
                    }
                }

                if (isRepainted)
                {
                    await Turn.GiveAsync(_stop.Token);
                    long before = Stopwatch.GetTimestamp();
                    Develop(_shown!);
                    developed = Stopwatch.GetTimestamp();
                    rest = TimeSpan.FromTicks(Math.Max(s_shortest.Ticks, RestBetweenPictures * Stopwatch.GetElapsedTime(before, developed).Ticks));
                }

                await Turn.GiveAsync(_stop.Token);
            }
        }
        catch (OperationCanceledException)
        {
            // the visitor has left the page
        }
    }

    private void Begin()
    {
        double most = _motif is CloudMotif ? MostPixelsOfACloud : MostPixelsOfCopies;
        double share = Math.Min(1, Math.Sqrt(most / ((double)Size.Width * Size.Height)));
        PictureSize size = share == 1 ? Size : new(Math.Max(1, (int)(Size.Width * share)), Math.Max(1, (int)(Size.Height * share)));
        _next = new Drawing(_motif, DrawnPicture.Of(_motif, View!, size, (_next ?? _shown)?.Picture));
        _isAsked = false;
    }

    private static bool GoOn(DrawnPicture picture)
    {
        long start = Stopwatch.GetTimestamp();
        while (picture.GoOn())
        {
            if (Stopwatch.GetElapsedTime(start) > s_portion)
            {
                return true;
            }
        }

        return false;
    }

    private void Develop(Drawing drawing)
    {
        PictureSize size = drawing.Picture.Size;
        if (_pixels.Length != size.Width * size.Height)
        {
            _pixels = new int[size.Width * size.Height];
        }

        drawing.Shown = drawing.Picture.Progress;
        _isRepainted = false;
        (int width, int height) = drawing.Picture.Develop(_colours, _pixels);
        Show(_id, _pixels.AsSpan(0, width * height), width, height, drawing.Motif is CloudMotif ? "#000" : "");

        // The visitor may have gone on while this was drawn.
        (double factor, double right, double up) = IsRelated(drawing.Motif, _motif) ? drawing.Picture.View.Within(View!, Size) : (1, 0, 0);
        Place(_id, factor, right, up);
        Developed?.Invoke();
    }

    /// <summary>A picture and what it shows.</summary>
    private sealed class Drawing(Motif motif, DrawnPicture picture)
    {
        public Motif Motif { get; } = motif;

        public DrawnPicture Picture { get; } = picture;

        /// <summary>How far the picture had come when the visitor saw it for the last time.</summary>
        public int Shown { get; set; } = -1;

        /// <summary>True as soon as the visitor gets more from this one than from the old one.</summary>
        public bool CanReplace(Drawing? old) => old is not null && old.Motif.Equals(Motif) ? Picture.IsBetterThanAnOldOne : Picture.CanBeSeen;
    }

    [JSImport("create", "drawn")]
    private static partial void Create(string id, string description,
        [JSMarshalAs<JSType.Function<JSType.Number, JSType.Number>>] Action<int, int> resized,
        [JSMarshalAs<JSType.Function<JSType.Boolean>>] Action<bool> seen,
        [JSMarshalAs<JSType.Function<JSType.Number, JSType.Number>>] Action<double, double> moved,
        [JSMarshalAs<JSType.Function<JSType.Number, JSType.Number, JSType.Number>>] Action<double, double, double> zoomed,
        [JSMarshalAs<JSType.Function<JSType.String>>] Action<string> noted);

    [JSImport("show", "drawn")]
    private static partial void Show(string id, [JSMarshalAs<JSType.MemoryView>] Span<int> pixels, int width, int height, string background);

    [JSImport("place", "drawn")]
    private static partial void Place(string id, double factor, double right, double up);

    [JSImport("glide", "drawn")]
    private static partial void Glide(string id, double factor);

    [JSImport("stay", "drawn")]
    private static partial void Stay(string id);

    [JSImport("dispose", "drawn")]
    private static partial void Dispose(string id);
}

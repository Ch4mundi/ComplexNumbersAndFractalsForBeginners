using System.Diagnostics;
using System.Runtime.InteropServices.JavaScript;
using Fractals.Core;
using Microsoft.AspNetCore.Components;

namespace Fractals.Web.Client.Interop;

/// <summary>
/// A picture that grows: C# counts hits, and every now and then the picture is developed and shown. Pages use it through
/// <see cref="Controls.CloudFrame"/>.
/// </summary>
/// <remarks>
/// While C# calculates, the browser can neither draw nor react. So the work is divided into short portions, and what the visitor cannot see
/// does not grow. Create it in OnAfterRenderAsync and dispose it together with the component.
/// </remarks>
public sealed partial class CloudView : IDisposable
{
    // Counting and colouring so many takes a few milliseconds on a computer.
    private const int MostPixels = 900_000;

    private static readonly TimeSpan s_portion = TimeSpan.FromMilliseconds(12);

    // So long a developed picture stays at least, and developing takes at most a fifth of the time.
    private static readonly TimeSpan s_shortest = TimeSpan.FromMilliseconds(80);
    private const int RestBetweenPictures = 4;

    private readonly string _id;
    private readonly CancellationTokenSource _stop = new();
    private int[] _pixels = [];
    private Func<bool>? _work;
    private Action<int[]>? _develop;
    private bool _isNew;
    private bool _isHeld;
    private TaskCompletionSource _change = new();

    private CloudView(string id) => _id = id;

    /// <summary>The size of the picture in pixels.</summary>
    public PictureSize Size { get; private set; }

    /// <summary>True until the picture is finished.</summary>
    public bool IsGrowing => _work is not null;

    /// <summary>Puts an empty picture on the page.</summary>
    /// <param name="navigation">The service that knows the base address of the app.</param>
    /// <param name="id">The id of an element with the class cloud.</param>
    /// <param name="description">What a screen reader says about the picture.</param>
    /// <param name="resized">Called when the picture gets another size. Whoever counts has to begin again with <see cref="Grow"/>.</param>
    public static async Task<CloudView> CreateAsync(NavigationManager navigation, string id, string description, Action resized)
    {
        await JsModules.LoadAsync(navigation, "cloud");
        CloudView view = new(id);
        Create(id, description, MostPixels, () =>
        {
            if (view.Measure())
            {
                resized();
            }

            view._change.TrySetResult();
        });
        view.Measure();
        _ = view.WorkAsync();
        return view;
    }

    /// <summary>Lets a picture grow. What has been growing before is given up.</summary>
    /// <param name="work">Counts for about a millisecond. Returns false when the picture is finished.</param>
    /// <param name="develop">Colours the picture: one number for each pixel, as in <see cref="Exposure.Develop"/>.</param>
    public void Grow(Func<bool> work, Action<int[]> develop)
    {
        (_work, _develop, _isNew) = (work, develop, true);
        _change.TrySetResult();
    }

    /// <summary>Shows a picture that does not grow by itself. What has been growing before is given up.</summary>
    /// <param name="develop">As in <see cref="Grow"/>.</param>
    public void Show(Action<int[]> develop)
    {
        (_work, _develop) = (null, develop);
        Develop();
    }

    /// <summary>Stops growing. The picture stays as it is.</summary>
    public void Stop() => _work = null;

    /// <summary>
    /// Keeps the picture that can be seen now, until <see cref="Release"/>. Meanwhile, the next one can grow, and the old one can move away
    /// with <see cref="PlaceOld"/>.
    /// </summary>
    public void Hold() => _isHeld = true;

    /// <summary>Draws the old picture at the place that it has in another view, as calculated by <see cref="View.Within"/>.</summary>
    /// <param name="factor">How many times larger.</param>
    /// <param name="right">So many pixels of the picture to the right.</param>
    /// <param name="up">So many pixels up.</param>
    public void PlaceOld(double factor, double right, double up) => Move(_id, factor, right / Math.Max(1, Size.Width), up / Math.Max(1, Size.Height));

    /// <summary>Shows the picture that has been growing meanwhile.</summary>
    public void Release()
    {
        _isHeld = false;
        Develop();
        Move(_id, 1, 0, 0);
    }

    /// <summary>Shows the picture as it is now, for example after its colours have changed.</summary>
    public void Develop()
    {
        if (_develop is null || _isHeld || Size.Width == 0 || _stop.IsCancellationRequested)
        {
            return;
        }

        int count = Size.Width * Size.Height;
        if (_pixels.Length != count)
        {
            _pixels = new int[count];
        }

        _develop(_pixels);
        Show(_id, _pixels, Size.Width, Size.Height);
    }

    public void Dispose()
    {
        _stop.Cancel();
        _work = null;
        _change.TrySetResult();
        Dispose(_id);
    }

    private bool Measure()
    {
        PictureSize size = GetSize(_id) is [int width, int height] ? new(width, height) : default;
        bool isNew = size != Size;
        Size = size;
        return isNew;
    }

    private async Task WorkAsync()
    {
        long developed = 0;
        TimeSpan rest = default;
        try
        {
            while (!_stop.IsCancellationRequested)
            {
                // The beginning is shown in any case, so that nobody scrolls to a black picture.
                if (_work is null || Size.Width == 0 || !(_isNew || IsInSight(_id)))
                {
                    _change = new TaskCompletionSource();
                    await _change.Task;
                    continue;
                }

                long start = Stopwatch.GetTimestamp();
                bool goesOn;
                do
                {
                    goesOn = _work();
                }
                while (goesOn && Stopwatch.GetElapsedTime(start) < s_portion);

                if (!goesOn)
                {
                    _work = null;
                }

                // A new picture is shown at once, so that it follows a slider.
                if (!goesOn || _isNew || Stopwatch.GetElapsedTime(developed) > rest)
                {
                    _isNew = false;
                    await Turn.GiveAsync(_stop.Token);
                    long before = Stopwatch.GetTimestamp();
                    Develop();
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

    [JSImport("create", "cloud")]
    private static partial void Create(string id, string description, int mostPixels, [JSMarshalAs<JSType.Function>] Action changed);

    [JSImport("size", "cloud")]
    private static partial int[]? GetSize(string id);

    [JSImport("isInSight", "cloud")]
    private static partial bool IsInSight(string id);

    [JSImport("show", "cloud")]
    private static partial void Show(string id, [JSMarshalAs<JSType.MemoryView>] Span<int> pixels, int width, int height);

    [JSImport("move", "cloud")]
    private static partial void Move(string id, double factor, double right, double up);

    [JSImport("dispose", "cloud")]
    private static partial void Dispose(string id);
}

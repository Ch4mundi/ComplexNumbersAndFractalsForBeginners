using System.Diagnostics;
using System.Runtime.InteropServices;
using Fractals.Core;
using Fractals.Core.Drawn;
using Fractals.Core.Recipes;
using Fractals.Web.Client.Demos;
using Fractals.Web.Client.Interop;
using Microsoft.AspNetCore.Components;

namespace Fractals.Web.Client.Generator;

/// <summary>
/// A recipe that becomes a file. It has its own drawing, so the visitor can go on playing meanwhile, and the file still shows what they had chosen.
/// </summary>
/// <param name="recipe">What it shows.</param>
/// <param name="size">Its size, one of <see cref="SizesFor"/>.</param>
/// <param name="isTransparent">True if there should be nothing where the picture is empty. See <see cref="CanBeTransparent"/>.</param>
public sealed class LargePicture(Recipe recipe, PictureSize size, bool isTransparent)
{
    // Every pixel of the file is the average of a square of so many looks from side to side, so that thin threads do not fall into dots.
    private const int Finer = 2;

    // Beyond that, the digits of a double are not enough. Numbers up to 2 have steps of 2.2 · 10⁻¹⁶.
    private const double SmallestStepOfDoubles = 4.5e-16;

    private static readonly TimeSpan s_portion = TimeSpan.FromMilliseconds(12);

    private readonly CancellationTokenSource _stop = new();
    private bool _isTaken;

    /// <summary>The longer side of the pictures that are offered: a screen, a large screen, and the largest that every phone has room for.</summary>
    public static IReadOnlyList<int> Sides { get; } = [1920, 3840, 4096];

    /// <summary>Called whenever more of it is done.</summary>
    public event Action? Progressed;

    /// <summary>What it shows.</summary>
    public Recipe Recipe => recipe;

    /// <summary>Its size.</summary>
    public PictureSize Size => size;

    /// <summary>How much of it is done, from 0 to 1.</summary>
    public double Share { get; private set; }

    /// <summary>True if it shows something already, and would only become smoother. That is so for a cloud.</summary>
    public bool CanBeTaken { get; private set; }

    /// <summary>
    /// The sizes in which a recipe can be saved, beginning with the smallest. Deep inside, neighbouring pixels of a large picture would get the same
    /// number, and it would fall into blocks. If not even the smallest of the <see cref="Sides"/> is possible, the first size is as large as possible.
    /// </summary>
    /// <param name="recipe">The recipe.</param>
    /// <param name="hasCard">False if C# has to draw everything itself.</param>
    public static IReadOnlyList<PictureSize> SizesFor(Recipe recipe, bool hasCard)
    {
        double most = MostColumns(recipe, hasCard);
        PictureSize[] possible = [.. Sides.Select(recipe.Shape.WithLongSide).Where(size => size.Width <= most)];
        return possible.Length > 0 ? possible : [new PictureSize((int)most, (int)((int)most / recipe.Shape.Ratio))];
    }

    /// <summary>True if something can be behind the picture: beside a body and between copies. Everything else fills its frame.</summary>
    public static bool CanBeTransparent(Motif motif) => motif is BodyMotif or CopiesMotif;

    /// <summary>Gives it up. <see cref="DrawAsync"/> ends as soon as it notices.</summary>
    public void Stop() => _stop.Cancel();

    /// <summary>Takes it as it is now. Only for a picture that <see cref="CanBeTaken"/>.</summary>
    public void Take() => _isTaken = CanBeTaken;

    /// <summary>Draws it.</summary>
    /// <param name="navigation">The service that knows the base address of the app.</param>
    /// <param name="hasCard">False if C# has to draw everything itself.</param>
    /// <returns>The finished file. Dispose it.</returns>
    /// <exception cref="OperationCanceledException">It has been stopped.</exception>
    /// <exception cref="OutOfMemoryException">There is no room for it.</exception>
    /// <exception cref="InsufficientMemoryException">The browser has no room for it.</exception>
    /// <exception cref="JSException">The browser has taken the graphics card away.</exception>
    public async Task<PictureFile> DrawAsync(NavigationManager navigation, bool hasCard)
    {
        await Turn.LoadAsync(navigation); // so that it goes on in a hidden tab
        PictureFile file = await PictureFile.CreateAsync(navigation, size);
        try
        {
            if (DrawnPicture.IsFor(recipe.Motif))
            {
                await DrawPiecesAsync(file);
            }
            else if (!hasCard || !await DrawWithTheCardAsync(navigation, file))
            {
                await DrawRowsAsync(file);
            }

            _stop.Token.ThrowIfCancellationRequested();
            Report(1);
            await file.FinishAsync(recipe.Motif is CloudMotif ? Background.Black : isTransparent ? Background.Nothing : Background.Board);
            _stop.Token.ThrowIfCancellationRequested();
            return file;
        }
        catch
        {
            file.Dispose();
            throw;
        }
    }

    // So many pixels fit into its width until two neighbours get the same number.
    private static double MostColumns(Recipe recipe, bool hasCard)
    {
        if (DrawnPicture.IsFor(recipe.Motif) || recipe.Motif is BodyMotif)
        {
            return double.PositiveInfinity;
        }

        PictureRule rule = Drawing.RuleFor(recipe.Motif);
        PictureSize one = new(1, 1);
        double step = !hasCard ? SmallestStepOfDoubles : rule.CanGoDeep ? 0 : rule.Deepest(one);
        return recipe.Seen.Width / step;
    }

    private async Task<bool> DrawWithTheCardAsync(NavigationManager navigation, PictureFile file)
    {
        // A body has its looks already, and deep inside there is nothing between two pixels.
        int finer = MostColumns(recipe, hasCard: true) >= Finer * size.Width ? Finer : 1;
        using FractalView view = await FractalView.CreateForFileAsync(navigation, file, finer, isTransparent, Report);
        if (!view.IsSupported)
        {
            return false;
        }

        _stop.Token.ThrowIfCancellationRequested();
        view.Paint(recipe.Colours);
        view.Show(Drawing.RuleFor(recipe.Motif), recipe.SeenIn(size), Drawing.StepsOf(recipe.Motif));

        // It is disposed at once if the visitor stops it, and then ends early.
        await using CancellationTokenRegistration stopping = _stop.Token.Register(view.Dispose);
        await view.FinishedAsync();
        _stop.Token.ThrowIfCancellationRequested();
        return true;
    }

    private async Task DrawRowsAsync(PictureFile file)
    {
        PictureRule rule = Drawing.RuleFor(recipe.Motif);
        View view = recipe.SeenIn(size);
        int? steps = Drawing.StepsOf(recipe.Motif);
        bool isDust = rule.IsDust;
        var pixels = new byte[4 * size.Width];
        await Portions.CalculateAsync(0, size.Height, row =>
        {
            StillPicture.DrawRow(pixels, row, rule, view, size, recipe.Colours, isDust, steps);
            file.Put(MemoryMarshal.Cast<byte, int>(pixels.AsSpan()), row);
        }, (_, next) => Report((double)next / size.Height), _stop.Token);
    }

    private async Task DrawPiecesAsync(PictureFile file)
    {
        // Copies have hard edges, and are drawn very quickly. The averages of a cloud are its hits.
        PictureSize fine = recipe.Motif is CopiesMotif ? new(Finer * size.Width, Finer * size.Height) : size;
        DrawnPicture picture = DrawnPicture.Of(recipe.Motif, recipe.SeenIn(size), fine);
        long start = Stopwatch.GetTimestamp();
        while (picture.GoOn() && !_isTaken)
        {
            if (Stopwatch.GetElapsedTime(start) > s_portion)
            {
                CanBeTaken = recipe.Motif is CloudMotif && picture.CanBeSeen;
                Report(picture.Share);
                await Turn.GiveAsync(_stop.Token);
                start = Stopwatch.GetTimestamp();
            }
        }

        CanBeTaken = false;
        await PutAsync(file, picture.Develop(recipe.Colours));
    }

    // A picture that is twice as large is halved, and a cloud that has been taken early consists of squares.
    private async Task PutAsync(PictureFile file, Development picture)
    {
        const int RowsAtOnce = 32;
        (int width, int height) = picture.Size;
        bool isFiner = width == Finer * size.Width;
        int[] pixels = new int[RowsAtOnce * size.Width], there = new int[isFiner ? Finer * RowsAtOnce * width : width];
        for (int top = 0; top < size.Height; top += RowsAtOnce)
        {
            Fill(top, pixels.AsSpan(0, Math.Min(RowsAtOnce, size.Height - top) * size.Width));
            await Turn.GiveAsync(_stop.Token);
        }

        void Fill(int top, Span<int> some)
        {
            if (isFiner)
            {
                Span<int> fine = there.AsSpan(0, Finer * Finer * some.Length);
                picture.Rows(Finer * top, fine);
                Averages.Halve(fine, width, some);
            }
            else if (picture.Size == size)
            {
                picture.Rows(top, some);
            }
            else
            {
                for (int i = 0; i < some.Length; i++)
                {
                    int column = i % size.Width;
                    if (column == 0)
                    {
                        picture.Rows((top + i / size.Width) * height / size.Height, there);
                    }

                    some[i] = there[column * width / size.Width];
                }
            }

            file.Put(some, top);
        }
    }

    private void Report(double share)
    {
        Share = share;
        Progressed?.Invoke();
    }
}

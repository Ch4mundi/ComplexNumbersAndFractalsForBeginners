using System.Runtime.InteropServices.JavaScript;
using Fractals.Core;
using Microsoft.AspNetCore.Components;

namespace Fractals.Web.Client.Interop;

/// <summary>What lies behind a picture where it is empty.</summary>
public enum Background
{
    /// <summary>Nothing: the file is transparent there.</summary>
    Nothing,

    /// <summary>The board, as on the page.</summary>
    Board,

    /// <summary>Black, as behind a cloud.</summary>
    Black,
}

/// <summary>
/// A picture that becomes a PNG on the device of the visitor. Nobody sees it while it is put together, and nothing of it is sent anywhere. Dispose it,
/// because a large one needs much memory.
/// </summary>
public sealed partial class PictureFile : IDisposable
{
    private static int s_files;

    private PictureFile(PictureSize size) => Size = size;

    /// <summary>The name under which JavaScript knows it.</summary>
    internal string Id { get; } = $"file-{++s_files}";

    /// <summary>Its size in pixels.</summary>
    public PictureSize Size { get; }

    /// <summary>The number of its bytes, as soon as it is finished.</summary>
    public int Length { get; private set; }

    /// <summary>Begins an empty picture.</summary>
    /// <param name="navigation">The service that knows the base address of the app.</param>
    /// <param name="size">Its size in pixels.</param>
    /// <exception cref="InsufficientMemoryException">The browser has no room for a picture of this size.</exception>
    public static async Task<PictureFile> CreateAsync(NavigationManager navigation, PictureSize size)
    {
        await JsModules.LoadAsync(navigation, "file");
        var file = new PictureFile(size);
        return Begin(file.Id, size.Width, size.Height) ? file : throw new InsufficientMemoryException("The browser has no room for this picture.");
    }

    /// <summary>Puts complete rows into the picture.</summary>
    /// <param name="pixels">One number for each pixel: red in the lowest eight bits, then green, blue, and 255, or 0 where nothing is.</param>
    /// <param name="top">The number of the first row.</param>
    public void Put(Span<int> pixels, int top) => PutRows(Id, pixels, Size.Width, top);

    /// <summary>Makes the PNG. After that, nothing about it can be changed.</summary>
    /// <exception cref="InsufficientMemoryException">The browser has no room for it.</exception>
    public async Task FinishAsync(Background background)
    {
        Length = await Finish(Id, background switch { Background.Board => "--board", Background.Black => "#000", _ => "" });
        if (Length == 0)
        {
            throw new InsufficientMemoryException("The browser could not make a file of this picture.");
        }
    }

    /// <summary>Saves the finished PNG where the browser puts downloads.</summary>
    /// <param name="name">The name of the file.</param>
    public void Save(string name) => Save(Id, name);

    /// <summary>
    /// Opens the share menu of the device with the finished PNG. Call this right after a touch, and only if <see cref="Sharing.TakesPictures"/>.
    /// </summary>
    /// <param name="name">The name of the file.</param>
    /// <returns>False if the browser does not open it.</returns>
    public Task<bool> ShareAsync(string name) => Share(Id, name);

    /// <summary>The colours of some pixels before the PNG is made. For tests.</summary>
    /// <param name="pixels">Column and row, counted from the upper left corner.</param>
    public (byte Red, byte Green, byte Blue, byte Opacity)[] Read(IReadOnlyCollection<(int Column, int Row)> pixels) =>
        [.. Read(Id, [.. pixels.Select(pixel => pixel.Column)], [.. pixels.Select(pixel => pixel.Row)])
            .Chunk(4).Select(colour => ((byte)colour[0], (byte)colour[1], (byte)colour[2], (byte)colour[3]))];

    public void Dispose() => End(Id);

    [JSImport("begin", "file")]
    private static partial bool Begin(string id, int width, int height);

    [JSImport("putRows", "file")]
    private static partial void PutRows(string id, [JSMarshalAs<JSType.MemoryView>] Span<int> pixels, int width, int top);

    [JSImport("finish", "file")]
    private static partial Task<int> Finish(string id, string background);

    [JSImport("save", "file")]
    private static partial void Save(string id, string name);

    [JSImport("share", "file")]
    private static partial Task<bool> Share(string id, string name);

    [JSImport("read", "file")]
    private static partial int[] Read(string id, int[] columns, int[] rows);

    [JSImport("end", "file")]
    private static partial void End(string id);
}

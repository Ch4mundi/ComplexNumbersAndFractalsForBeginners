using System.Runtime.InteropServices.JavaScript;
using Microsoft.AspNetCore.Components;

namespace Fractals.Web.Client.Interop;

/// <summary>
/// What the workbench needs from the page around it: the part of the address behind the #, in which it keeps the recipe of its picture, and the full
/// screen.
/// </summary>
/// <remarks>Create it in OnAfterRenderAsync and dispose it together with the component.</remarks>
public sealed partial class WorkbenchPage : IDisposable
{
    private WorkbenchPage()
    {
    }

    /// <summary>Loads the JavaScript.</summary>
    /// <param name="navigation">The service that knows the base address of the app.</param>
    /// <param name="id">The id of the workbench. A link further down on the page leads back to it.</param>
    /// <param name="changed">Called if the visitor changes the part behind the #, or opens another link to the same page.</param>
    public static async Task<WorkbenchPage> CreateAsync(NavigationManager navigation, string id, Action<string> changed)
    {
        await JsModules.LoadAsync(navigation, "workbench");
        Begin(id, changed);
        return new WorkbenchPage();
    }

    /// <summary>What stands behind the # now.</summary>
    public string Address
    {
        get => Read();
        set => Write(value);
    }

    /// <summary>On a phone, the row with the kinds is wider than the screen. This brings the chosen one into view.</summary>
    public void Reveal(string id) => RevealIn(id);

    /// <summary>Lets an element fill the screen. Its class has to give it the size.</summary>
    /// <param name="id">The id of the element.</param>
    /// <param name="left">Called when this is over: after <see cref="Reduce"/>, with the Escape key, or in any other way that the browser knows.</param>
    public void Enlarge(string id, Action left) => EnlargeElement(id, left);

    /// <summary>Goes back from the full screen.</summary>
    public void Reduce() => ReduceElement();

    /// <summary>Types something into a text field where its cursor is. The keyboard of a phone stays open.</summary>
    /// <param name="id">The id of the field.</param>
    /// <param name="text">Mostly a single sign. It takes the place of whatever is marked.</param>
    public static void TypeInto(string id, string text) => TypeText(id, text);

    public void Dispose() => End();

    [JSImport("begin", "workbench")]
    private static partial void Begin(string id, [JSMarshalAs<JSType.Function<JSType.String>>] Action<string> changed);

    [JSImport("read", "workbench")]
    private static partial string Read();

    [JSImport("write", "workbench")]
    private static partial void Write(string text);

    [JSImport("reveal", "workbench")]
    private static partial void RevealIn(string id);

    [JSImport("enlarge", "workbench")]
    private static partial void EnlargeElement(string id, [JSMarshalAs<JSType.Function>] Action left);

    [JSImport("reduce", "workbench")]
    private static partial void ReduceElement();

    [JSImport("type", "workbench")]
    private static partial void TypeText(string id, string text);

    [JSImport("end", "workbench")]
    private static partial void End();
}

using System.Runtime.InteropServices.JavaScript;
using Microsoft.AspNetCore.Components;

namespace Fractals.Web.Client.Interop;

/// <summary>The part of the address behind the #, in which the workbench keeps the recipe of its picture.</summary>
/// <remarks>Create it in OnAfterRenderAsync and dispose it together with the component.</remarks>
public sealed partial class WorkbenchPage : IDisposable
{
    private WorkbenchPage()
    {
    }

    /// <summary>Loads the JavaScript.</summary>
    /// <param name="navigation">The service that knows the base address of the app.</param>
    /// <param name="changed">Called if the visitor changes the part behind the #, or opens another link to the same page.</param>
    public static async Task<WorkbenchPage> CreateAsync(NavigationManager navigation, Action<string> changed)
    {
        await JsModules.LoadAsync(navigation, "workbench");
        Begin(changed);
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

    public void Dispose() => End();

    [JSImport("begin", "workbench")]
    private static partial void Begin([JSMarshalAs<JSType.Function<JSType.String>>] Action<string> changed);

    [JSImport("read", "workbench")]
    private static partial string Read();

    [JSImport("write", "workbench")]
    private static partial void Write(string text);

    [JSImport("reveal", "workbench")]
    private static partial void RevealIn(string id);

    [JSImport("end", "workbench")]
    private static partial void End();
}

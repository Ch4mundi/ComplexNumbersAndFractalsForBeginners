using System.Runtime.InteropServices.JavaScript;
using Microsoft.AspNetCore.Components;

namespace Fractals.Web.Client.Interop;

/// <summary>Passes a link on, and knows what the device can do about it. Nothing here works before <see cref="LoadAsync"/>.</summary>
public static partial class Sharing
{
    /// <summary>
    /// True on a device for fingers with a share menu that takes pictures. There, this menu is the way to the photos, and it opens only right after a
    /// touch. See <see cref="PictureFile.ShareAsync"/>.
    /// </summary>
    public static bool TakesPictures => HasMenuForPictures();

    /// <summary>True if there is a share menu for links.</summary>
    public static bool TakesLinks => HasMenuForLinks();

    /// <summary>Loads the JavaScript.</summary>
    /// <param name="navigation">The service that knows the base address of the app.</param>
    public static Task LoadAsync(NavigationManager navigation) => JsModules.LoadAsync(navigation, "sharing");

    /// <summary>Copies what stands in a text field. If the browser does not allow it, the text is marked, so that the visitor can do it.</summary>
    /// <param name="id">The id of the field.</param>
    /// <returns>False if the visitor has to do it.</returns>
    public static Task<bool> CopyAsync(string id) => Copy(id);

    /// <summary>Opens the share menu with a link. Call this right after a click.</summary>
    /// <param name="link">A complete address.</param>
    /// <returns>False if the browser does not open it.</returns>
    public static Task<bool> ShareAsync(string link) => ShareLink(link);

    [JSImport("hasMenuForPictures", "sharing")]
    private static partial bool HasMenuForPictures();

    [JSImport("hasMenuForLinks", "sharing")]
    private static partial bool HasMenuForLinks();

    [JSImport("copy", "sharing")]
    private static partial Task<bool> Copy(string id);

    [JSImport("shareLink", "sharing")]
    private static partial Task<bool> ShareLink(string link);
}

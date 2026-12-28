namespace Fractals.Web.Client.Interop;

/// <summary>The colours on the board. The same thing has the same colour in all drawings and controls of a demo.</summary>
public enum Colour
{
    /// <summary>Yellow, for the arrow that the visitor moves first.</summary>
    Arrow1,

    /// <summary>Blue, for the second arrow, or for what has become of the first.</summary>
    Arrow2,

    /// <summary>Pink, for the result where two arrows make a third.</summary>
    Arrow3,

    /// <summary>White, for something that belongs to none of the arrows.</summary>
    Chalk,

    /// <summary>Grey, for helping lines and their names.</summary>
    ChalkSoft,

    /// <summary>The first solution of a Newton picture in the generator, whose colours follow the palette. The others come after it.</summary>
    Solution1,
    Solution2,
    Solution3,
    Solution4,
    Solution5,
}

internal static class ColourExtensions
{
    /// <summary>The name of the colour in app.css.</summary>
    public static string CssVariable(this Colour colour) => colour switch
    {
        Colour.Arrow1 => "--arrow-1",
        Colour.Arrow2 => "--arrow-2",
        Colour.Arrow3 => "--arrow-3",
        Colour.Chalk => "--chalk",
        Colour.ChalkSoft => "--chalk-soft",
        >= Colour.Solution1 and <= Colour.Solution5 => $"--solution-{colour - Colour.Solution1 + 1}", // set by Workbench.razor
        _ => throw new ArgumentOutOfRangeException(nameof(colour)),
    };
}

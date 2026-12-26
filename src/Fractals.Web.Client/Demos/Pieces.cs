using System.Numerics;
using Fractals.Core;
using Fractals.Web.Client.Interop;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Client.Demos;

/// <summary>Whether a Julia set is in one piece or dust, and all values of c that the visitor has tried.</summary>
public sealed class Pieces
{
    /// <summary>The colours of the dots: for one piece, and for dust.</summary>
    public static readonly IReadOnlyList<Colour> Colours = [Colour.Arrow1, Colour.Arrow2];

    private readonly HashSet<Complex> _tried = [];
    private readonly List<Complex> _places = [];
    private readonly List<byte> _kinds = [];

    /// <summary>All values of c so far.</summary>
    public Complex[] Places => [.. _places];

    /// <summary>For each of them the number of its colour.</summary>
    public byte[] Kinds => [.. _kinds];

    /// <summary>After how many steps the path from 0 flees with the latest c. Null if it stays, and the set is in one piece.</summary>
    public int? Steps { get; private set; }

    /// <summary>Tries a value of c, and remembers it.</summary>
    public void Try(Complex c)
    {
        Steps = JuliaSet.StepsUntilZeroFlees(Family.Mandelbrot, c);
        if (_tried.Add(c))
        {
            _places.Add(c);
            _kinds.Add((byte)(Steps is null ? 0 : 1));
        }
    }

    /// <summary>What the path from 0 does, and what the picture is.</summary>
    public string Sentence(Lang lang) => Sentence(lang, Steps);

    /// <summary>The same for any number of steps, or null for a path that stays.</summary>
    public static string Sentence(Lang lang, int? steps) => steps switch
    {
        null => lang.Pick("The path from 0 stays, and the Julia set is in one piece.", "Der Weg ab der 0 bleibt, und die Julia-Menge ist ein Stück."),
        > Journey.ExactlyCounted => lang.Pick(
            $"The path from 0 flees after more than {Journey.ExactlyCounted} steps, and the Julia set is dust.",
            $"Der Weg ab der 0 flieht nach mehr als {Journey.ExactlyCounted} Schritten, und die Julia-Menge ist Staub."),
        _ => lang.Pick($"The path from 0 flees after {steps} steps, and the Julia set is dust.", $"Der Weg ab der 0 flieht nach {steps} Schritten, und die Julia-Menge ist Staub."),
    };
}

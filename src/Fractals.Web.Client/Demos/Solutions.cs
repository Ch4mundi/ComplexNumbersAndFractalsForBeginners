using System.Numerics;
using Fractals.Core;
using Fractals.Web.Client.Interop;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Client.Demos;

/// <summary>Three solutions that the visitor can put anywhere, and the places that the text of chapter 8 talks about.</summary>
public static class Solutions
{
    /// <summary>The colours of the first, second and third solution, for rings and dots.</summary>
    public static IReadOnlyList<Colour> Rings { get; } = [Colour.Arrow1, Colour.Arrow2, Colour.Arrow3];

    /// <summary>What can be seen of the picture at the beginning.</summary>
    public static Area Frame { get; } = new(-2, -1.6, 2, 1.6);

    /// <summary>An example: three solutions, and a start whose path is worth a look.</summary>
    public sealed record Example(string NameEn, string NameDe, IReadOnlyList<Complex> Places, Complex Start);

    /// <summary>
    /// The solutions of z³ = 1, three on a line, and three for which some starts find nothing. These black spots have the shape of the Julia
    /// set with three stops from chapter 6. The start lies in the middle of the three solutions, and so in the middle of the largest spot.
    /// </summary>
    public static IReadOnlyList<Example> Examples { get; } =
    [
        new("Triangle", "Dreieck", Search.OfCube, new Complex(-0.6, 0.3)),
        new("Row", "Reihe", [-1.2, 0, 1.2], new Complex(0.7, 0.8)),
        new("Black spots", "Schwarze Flecken", [new(-0.70475218, -0.68685318), new(0.69524782, -0.68685318), new(0.00950436, 1.37370636)], Complex.Zero),
    ];

    /// <summary>What a screen reader calls the rings.</summary>
    public static IReadOnlyList<string> Names(Lang lang) =>
        lang.Pick<IReadOnlyList<string>>(["Yellow solution", "Blue solution", "Pink solution"], ["Gelbe Lösung", "Blaue Lösung", "Rosa Lösung"]);

    /// <summary>Where the pink solution makes black spots, if the other two are at -1 and 1.</summary>
    public static class Spot
    {
        /// <summary>The yellow and the blue solution. The pink one is every point of the map.</summary>
        public static IReadOnlyList<Complex> Others { get; } = [-1, 1];

        /// <summary>The part of the map that can be seen at the beginning: the other two solutions, and the largest black spot far above them.</summary>
        public static Area Map { get; } = new(-2.4, -1.3, 2.4, 3.5);

        /// <summary>The heart of the spot. For this place, the path from the middle returns after exactly three steps.</summary>
        public static Complex Heart { get; } = new(0, 2.938);

        /// <summary>The whole spot, from the notch of the heart to the end of the needle.</summary>
        public static Area Whole { get; } = new(-0.036, 2.92, 0.036, 2.994);

        /// <summary>The rule for the map. The last solution does not count, because it is every point.</summary>
        public static NewtonRule Rule { get; } = new([.. Others, 0], Map, IsMap: true);

        /// <summary>The path from the middle of the three solutions, which decides about the colour on the map.</summary>
        public static Search PathFor(Complex pink) => Search.From(Newton.Middle(Others[0], Others[1], pink), [.. Others, pink]);
    }
}

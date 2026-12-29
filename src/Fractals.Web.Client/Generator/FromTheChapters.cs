using System.Numerics;
using Fractals.Core;
using Fractals.Core.Recipes;
using Fractals.Web.Client.Demos;
using Fractals.Web.Client.Interop;

namespace Fractals.Web.Client.Generator;

/// <summary>
/// The recipes with which the visitor goes from an experiment into the generator: the picture as it is at this moment. Whatever the generator does not
/// allow becomes the closest that it does, so no such link leads to the message that something had to be replaced.
/// </summary>
public static class FromTheChapters
{
    /// <summary>Chapter 4: the lines that become smaller lines.</summary>
    /// <param name="isDragon">True for two lines, false for four.</param>
    /// <param name="tip">The place of the tip.</param>
    /// <param name="steps">So many steps the visitor has made.</param>
    public static Recipe Lines(bool isDragon, Complex tip, int steps)
    {
        CopiesMotif usual = new(isDragon ? Pattern.Dragon : Pattern.Snowflake);
        int most = isDragon ? Growth.MostForDragon : Growth.MostForSnowflake;

        // A single line would be no picture, and after the last step nobody sees a difference any more.
        int? some = steps == 0 || steps >= most ? null : steps;
        return new Recipe(usual.WithRing(0, usual.Allowed(0, tip)) with { Steps = some });
    }

    /// <summary>Chapter 5: only a number c. There, nobody has seen a picture yet, and here its ring lies on the map.</summary>
    public static Recipe Map(Complex c) => new(new FamilyMotif(Family.Mandelbrot, C: c));

    /// <summary>Chapter 6: a Julia picture.</summary>
    /// <param name="c">Its number.</param>
    /// <param name="colours">Its colours.</param>
    /// <param name="shown">What can be seen of it, or null at the beginning.</param>
    public static Recipe Julia(Complex c, Colouring colours, (View View, PictureSize Size)? shown) => At(shown, new FamilyMotif(Family.Mandelbrot, IsJulia: true, c), colours);

    /// <summary>Chapter 7: the Mandelbrot set, or a place deep inside.</summary>
    /// <param name="colours">Its colours.</param>
    /// <param name="shown">What can be seen of it, or null at the beginning.</param>
    public static Recipe Mandelbrot(Colouring colours, (View View, PictureSize Size)? shown) => At(shown, new FamilyMotif(Family.Mandelbrot), colours);

    /// <summary>Chapter 8: a Newton picture.</summary>
    /// <param name="solutions">The places of the solutions.</param>
    /// <param name="colours">Its colours.</param>
    /// <param name="shown">What can be seen of it, or null at the beginning.</param>
    public static Recipe Newton(IReadOnlyList<Complex> solutions, Colouring colours, (View View, PictureSize Size)? shown) =>
        At(shown, new NewtonMotif(solutions), colours);

    /// <summary>Chapter 9: a cloud.</summary>
    /// <param name="attractor">The rule and its settings.</param>
    /// <param name="palette">The palette whose <see cref="Palette.ForACloud"/> has the colours of the cloud.</param>
    /// <param name="tone">How bright the hits are. "Only hit or not" exists only in the chapter, to show what the counting is good for.</param>
    public static Recipe Cloud(Attractor attractor, Palette palette, Tone tone)
    {
        CloudMotif cloud = new(attractor, tone == Tone.HitOrNot ? Tone.Veils : tone);
        return new Recipe(cloud) { Colours = cloud.UsualColours with { Palette = palette } };
    }

    /// <summary>Chapter 10: the Mandelbulb.</summary>
    /// <param name="rule">The body, its steps and the knife.</param>
    /// <param name="colours">Its colours.</param>
    /// <param name="shown">From where it is seen, or null at the beginning.</param>
    public static Recipe Body(BodyRule rule, Colouring colours, (View View, PictureSize Size)? shown) =>
        At(shown, new BodyMotif(rule.Body, rule.Steps, rule.Knife == Photo.NoKnife ? null : rule.Knife), colours);

    private static Recipe At((View View, PictureSize Size)? shown, Motif motif, Colouring colours)
    {
        Recipe recipe = new(motif, colours, Shape.Usual);
        return shown is var (view, size) ? recipe.MovedTo(view, size).Held() : recipe;
    }
}

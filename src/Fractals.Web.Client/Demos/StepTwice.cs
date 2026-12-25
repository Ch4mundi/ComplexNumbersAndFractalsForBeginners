using System.Numerics;

namespace Fractals.Web.Client.Demos;

/// <summary>What comes out when the visitor does the same step twice, and what there is to say about it.</summary>
public enum StepResult
{
    /// <summary>The step does nothing: times 1, or a turn of 0°.</summary>
    NoStep,

    /// <summary>Times 0: the first step leads to 0, and nothing leads away from there.</summary>
    Lost,

    /// <summary>The first step reaches the goal, and the second one leads back to the start.</summary>
    ThereAndBack,

    /// <summary>On the line: both steps stay on the right side.</summary>
    StaysRight,

    /// <summary>On the line: the first step leads to the left side, and the second one back to the right.</summary>
    CrossesTwice,

    /// <summary>A turn that ends before the goal.</summary>
    TooShort,

    /// <summary>A turn that goes beyond the goal, but not once around.</summary>
    TooFar,

    /// <summary>A turn of more than 360°.</summary>
    OnceAround,

    /// <summary>The goal, with a quarter turn to the left.</summary>
    QuarterLeft,

    /// <summary>The goal, with three quarters to the left, which is a quarter to the right.</summary>
    QuarterRight,
}

/// <summary>
/// The rules of the experiment "The same step twice". It starts at 1, and its goal is −1. Everything is counted in whole tenths and
/// whole degrees, so there is no question whether the goal has been reached exactly.
/// </summary>
public static class StepTwice
{
    /// <summary>The largest factor on the number line, in tenths. The smallest is the same on the left side.</summary>
    public const int MostTenths = 12;

    /// <summary>The steps in which the visitor turns, in degrees.</summary>
    public const int DegreeStep = 5;

    public static readonly Complex Goal = -1;

    /// <summary>The place after "times <paramref name="tenths"/> / 10".</summary>
    public static double OnceOnLine(int tenths) => tenths / 10.0;

    /// <summary>The place after doing that twice.</summary>
    public static double TwiceOnLine(int tenths) => tenths * tenths / 100.0;

    /// <summary>What to say about a factor on the number line. None of them reaches the goal: a square is never negative.</summary>
    public static StepResult OnLine(int tenths) => tenths switch
    {
        10 => StepResult.NoStep,
        0 => StepResult.Lost,
        -10 => StepResult.ThereAndBack,
        > 0 => StepResult.StaysRight,
        < 0 => StepResult.CrossesTwice,
    };

    /// <summary>The place after turning the arrow 1 to the left. Quarter turns are exact.</summary>
    public static Complex Turned(int degrees)
    {
        (double sin, double cos) = Math.SinCos(double.DegreesToRadians(degrees));
        return degrees % 90 == 0 ? new Complex(Math.Round(cos), Math.Round(sin)) : new Complex(cos, sin);
    }

    /// <summary>What to say about a turn from 0° to 359°, done twice.</summary>
    public static StepResult OnCircle(int degrees) => degrees switch
    {
        0 => StepResult.NoStep,
        90 => StepResult.QuarterLeft,
        180 => StepResult.ThereAndBack,
        270 => StepResult.QuarterRight,
        < 90 => StepResult.TooShort,
        < 180 => StepResult.TooFar,
        _ => StepResult.OnceAround,
    };
}

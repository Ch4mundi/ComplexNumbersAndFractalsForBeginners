using System.Numerics;

namespace Fractals.Core;

/// <summary>
/// Puts a few smaller lines in the place of one, and then does the same with each of them, again and again. So the picture after one
/// more step consists of a few copies of the picture before. They are turned, shrunk and moved, but never mirrored.
/// </summary>
public sealed class LineRule
{
    private readonly Complex[] _corners;
    private readonly Complex[] _flat;
    private readonly bool[] _isBackwards;

    /// <summary>Creates a rule.</summary>
    /// <param name="corners">What becomes of the line from 0 to 1: the places where the smaller lines begin and end, from 0 to 1.</param>
    /// <param name="isBackwards">
    /// For each smaller line whether it is a copy that runs from its end to its beginning. Its teeth then lie on the other side.
    /// Without this, none of them does.
    /// </param>
    public LineRule(IReadOnlyList<Complex> corners, IReadOnlyList<bool>? isBackwards = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(corners.Count, 3);
        if (corners[0] != Complex.Zero || corners[^1] != Complex.One)
        {
            throw new ArgumentException("The corners have to lead from 0 to 1.", nameof(corners));
        }

        _corners = [.. corners];
        _isBackwards = isBackwards is null ? new bool[Pieces] : [.. isBackwards];
        if (_isBackwards.Length != Pieces)
        {
            throw new ArgumentException("There has to be one value for each line.", nameof(isBackwards));
        }

        _flat = Flatten(_corners);
        Copies =
        [
            .. Enumerable.Range(0, Pieces).Select(i => _isBackwards[i]
                ? Copy.OfLine(_corners[i + 1], _corners[i])
                : Copy.OfLine(_corners[i], _corners[i + 1])),
        ];
    }

    /// <summary>How many lines take the place of one.</summary>
    public int Pieces => _corners.Length - 1;

    /// <summary>What becomes of the whole picture in each step: one copy for each of the smaller lines.</summary>
    public IReadOnlyList<Copy> Copies { get; }

    /// <summary>What becomes of a single line, from 0 to 1.</summary>
    public IReadOnlyList<Complex> Corners => _corners;

    /// <summary>
    /// One side of the snowflake: the line is divided into three parts, and a tooth takes the place of the middle one.
    /// </summary>
    /// <param name="tip">The tip of the tooth.</param>
    public static LineRule Snowflake(Complex tip) => new([0, 1.0 / 3, tip, 2.0 / 3, 1]);

    /// <summary>The tip with which all four lines of <see cref="Snowflake"/> have the same length.</summary>
    public static Complex SnowflakeTip { get; } = new(0.5, Math.Sqrt(3) / 6);

    /// <summary>
    /// The three sides of the snowflake around 0, each as long as 1, and one corner at the top. They go with the clock: the teeth lie on the left
    /// of a line, and that is outside then.
    /// </summary>
    public static IReadOnlyList<Copy> SidesOfTheSnowflake { get; } =
        [Side(90, -30), Side(-30, 210), Side(210, 90)];

    /// <summary>The dragon curve: two lines for one, and the bends lie in turns on the one side and on the other.</summary>
    /// <param name="tip">Where the two lines meet.</param>
    public static LineRule Dragon(Complex tip) => new([0, tip, 1], [false, true]);

    /// <summary>The tip with which both lines of <see cref="Dragon"/> have the same length and meet in a right angle.</summary>
    public static Complex DragonTip { get; } = new(0.5, 0.5);

    /// <summary>How many lines there are after so many steps.</summary>
    public long Count(int steps) => (long)Math.Pow(Pieces, steps);

    /// <summary>How long the longest of the lines is after so many steps.</summary>
    public double Longest(int steps) => Math.Pow(Copies.Max(copy => copy.Turn.Magnitude), steps);

    /// <summary>The line after some steps, as places from 0 to 1. Each of the <see cref="Copies"/> has the same number of lines in it.</summary>
    /// <param name="steps">How many steps have been done completely.</param>
    /// <param name="share">How far the next one has come, from 0 to 1: its bends grow out of the lines.</param>
    public Complex[] Draw(int steps, double share = 0)
    {
        Complex[] places = share <= 0
            ? [0, 1]
            : [.. _corners.Zip(_flat, (corner, flat) => flat + share * (corner - flat))];
        for (int step = 0; step < steps; step++)
        {
            places = CopyAll(places);
        }

        return places;
    }

    private static Copy Side(double from, double to) => Copy.OfLine(Polar.At(from, 1 / Math.Sqrt(3)), Polar.At(to, 1 / Math.Sqrt(3)));

    // Where the corners are before anything can be seen of them. Those on the line are at their place already, the others lie between
    // them at equal distances and grow out of it.
    private static Complex[] Flatten(Complex[] corners)
    {
        var result = new Complex[corners.Length];
        int last = 0;
        for (int i = 1; i < corners.Length; i++)
        {
            if (corners[i].Imaginary != 0 || corners[i].Real <= corners[last].Real)
            {
                continue;
            }

            for (int between = last + 1; between <= i; between++)
            {
                double share = (double)(between - last) / (i - last);
                result[between] = corners[last].Real + share * (corners[i].Real - corners[last].Real);
            }

            last = i;
        }

        return result;
    }

    // The copies one after the other. Each begins where the one before has ended, so this place is needed only once.
    private Complex[] CopyAll(Complex[] places)
    {
        int lines = places.Length - 1;
        var result = new Complex[Pieces * lines + 1];
        for (int piece = 0; piece < Pieces; piece++)
        {
            (Complex turn, Complex shift, _) = Copies[piece];
            int first = piece * lines;
            for (int i = 0; i < lines; i++)
            {
                result[first + i] = turn * places[_isBackwards[piece] ? lines - i : i] + shift;
            }
        }

        result[^1] = 1;
        return result;
    }
}

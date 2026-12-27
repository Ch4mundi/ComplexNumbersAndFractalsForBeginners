using System.Numerics;
using Fractals.Web.Client.Interop;

namespace Fractals.Web.Client.Demos;

/// <summary>
/// The plane, coloured by what becomes of each start. At first only the starts that the visitor has tried have a dot. Then all of them, with
/// smaller and smaller dots, and each of these pictures grows from the top to the bottom.
/// </summary>
/// <param name="colours">The colours as in CSS.</param>
/// <param name="redraw">Called while a picture grows. It should call <see cref="Draw"/>.</param>
public sealed class StartsPicture(string[] colours, Action redraw)
{
    // A little less than their distance, so that the visitor sees single dots. Smaller ones would be too small for gaps.
    private const double WidthOfALargeDot = 0.08;

    private const double SecondsToGrow = 1.5;

    private readonly Dictionary<Complex, byte> _tried = []; // one by one, until all are coloured
    private Func<Complex, byte> _kind = _ => 0;
    private int _fineness; // how often the visitor has asked for more dots
    private Mosaic? _picture;
    private Mosaic? _before; // the last picture, over which the new one grows

    /// <summary>For growing. Without it, a picture is there at once.</summary>
    public Motion? Motion { get; set; }

    /// <summary>True as soon as all starts have a colour, or get one.</summary>
    public bool IsColoured => _picture is not null;

    /// <summary>True while a picture grows.</summary>
    public bool IsGrowing => Motion?.IsRunning == true;

    /// <summary>True if there are no smaller dots.</summary>
    public bool IsFinest => _fineness == Starts.Distances.Count;

    /// <summary>Changes the rule for the colours. If all starts were coloured, they are again.</summary>
    /// <param name="kind">The number of the colour of a start.</param>
    public void Follow(Func<Complex, byte> kind)
    {
        _kind = kind;
        _tried.Clear();
        if (IsColoured)
        {
            Grow();
        }
    }

    /// <summary>Gives a single start a dot, if they do not all have one.</summary>
    public void Try(Complex start)
    {
        if (!IsColoured)
        {
            _tried[start] = _kind(start);
        }
    }

    /// <summary>Colours all starts, or the next time with smaller dots.</summary>
    public void Refine()
    {
        _fineness = Math.Min(_fineness + 1, Starts.Distances.Count);
        Grow();
    }

    /// <summary>Removes all dots.</summary>
    public void Clear()
    {
        Motion?.Stop();
        (_fineness, _picture, _before) = (0, null, null);
        _tried.Clear();
    }

    /// <summary>Draws the dots. Always in the same order, also what is empty: what has been drawn first lies at the bottom.</summary>
    public void Draw(Interop.Plane plane)
    {
        Draw(plane, "before", _before);
        Draw(plane, "picture", _picture);
        plane.DrawMosaic("tried", _tried.Keys.ToArray(), _tried.Values.ToArray(), WidthOfALargeDot, colours);
    }

    private void Grow()
    {
        Motion?.Finish();
        _before = _picture;
        _tried.Clear();
        Mosaic picture = _picture = new Mosaic(Starts.Distances[_fineness - 1], _kind);
        Action<double> move = share =>
        {
            picture.ColourUpTo(share);
            if (share == 1)
            {
                _before = null;
            }

            redraw();
        };
        if (Motion is null)
        {
            move(1);
        }
        else
        {
            Motion.Run(SecondsToGrow, move);
        }
    }

    private void Draw(Interop.Plane plane, string name, Mosaic? mosaic)
    {
        int count = mosaic?.Count ?? 0;
        plane.DrawMosaic(name, (mosaic?.Places ?? []).AsSpan(0, count), (mosaic?.Kinds ?? []).AsSpan(0, count),
            mosaic?.Distance == Starts.Distances[0] ? WidthOfALargeDot : mosaic?.Distance ?? 0, colours);
    }

    // A picture that is coloured row by row.
    private sealed class Mosaic(double distance, Func<Complex, byte> kind)
    {
        private readonly int _row = Starts.RowLength(distance);

        public double Distance => distance;

        public Complex[] Places { get; } = Starts.Grid(distance);

        public byte[] Kinds { get; } = new byte[Starts.Grid(distance).Length];

        public int Count { get; private set; }

        public void ColourUpTo(double share)
        {
            int count = (int)Math.Round(share * Places.Length / _row) * _row;
            for (; Count < count; Count++)
            {
                Kinds[Count] = kind(Places[Count]);
            }
        }
    }
}

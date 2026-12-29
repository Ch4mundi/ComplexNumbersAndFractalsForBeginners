using System.Numerics;
using Fractals.Core.Recipes;

namespace Fractals.Core.Drawn;

/// <summary>
/// A picture that consists of smaller copies of itself, down to the pixel. Copies that lie outside are left out together with everything in them, so
/// a view that has been enlarged a billion times takes no longer than the first one.
/// </summary>
public sealed class CopiesPicture : DrawnPicture
{
    // Where it takes long, at first with pixels that are so many times larger. Lines would become thick then, so this is only for pictures without them.
    private const int Coarseness = 4;
    private const int StepsWithoutLines = 14;

    // Pixels that are so many times smaller need so many times more work: one side for a line, two sides for an area. Dragon and fern come close to an area.
    private const int MoreWork = Coarseness * Coarseness;

    // Two copies next to each other must not leave a pixel empty between them.
    private const double SmallestRadius = 0.7;

    // Takes about a millisecond.
    private const int PlacesAtOnce = 8_000;

    // The same for making a curve thicker.
    private const int PixelsAtOnce = 100_000;

    // The tones of all pixels are numbers with sixteen bits. They lie between 32 and its negative.
    private const int TonesPerUnit = 1024;
    private const int Tones = 65536;

    // The copies in a copy get colours of their own when it is larger than the picture, and completely when it is so many times larger.
    private const double Fading = 2;

    private readonly CopiesMotif _motif;
    private readonly Tuft _tuft;
    private readonly Stack<Piece> _open = new();
    private Sheet _sheet;
    private Sheet? _finished;
    private long _work; // for the present sheet, in places
    private long _expected; // the same for all of it, or 0 as long as nobody knows

    /// <summary>Begins a picture.</summary>
    /// <param name="motif">The copies.</param>
    /// <param name="view">The part of the plane.</param>
    /// <param name="size">The size of the finished picture.</param>
    /// <param name="before">Another part of the same picture, if there is one.</param>
    public CopiesPicture(CopiesMotif motif, View view, PictureSize size, CopiesPicture? before = null) : base(view, size)
    {
        (_motif, _tuft) = (motif, motif.Equals(before?._motif) ? before._tuft : new Tuft(motif));
        bool takesLong = motif.Pattern is Pattern.Dragon or Pattern.Fern && motif.Steps is null or > StepsWithoutLines;
        _sheet = Begin(takesLong ? Coarseness : 1);
    }

    /// <summary>True when every pixel is as fine as the picture can be.</summary>
    public bool IsFinished { get; private set; }

    /// <summary>So many places have been drawn. For measurements.</summary>
    public long Places { get; private set; }

    public override bool CanBeSeen => _finished is not null;

    public override int Progress => _finished is null ? 0 : IsFinished ? 2 : 1;

    // The first, coarse look says how much work the picture will be. Without one, it takes hardly a second.
    public override double Share => IsFinished ? 1 : _expected == 0 ? 0 : Math.Min(1, (double)_work / _expected);

    public override bool GoOn()
    {
        int places = 0;
        while (places < PlacesAtOnce && _open.TryPop(out Piece piece))
        {
            places += Draw(piece);
        }

        _work += places;

        if (_open.Count == 0 && !IsFinished)
        {
            // A coast without an area would be so thin that its colours could not be seen.
            if (_sheet.Size == Size && _motif is { Steps: null, Pattern: Pattern.Dragon or Pattern.Snowflake } && _sheet.Thicken(PixelsAtOnce))
            {
                return true;
            }

            _finished = _sheet;
            IsFinished = _sheet.Size == Size;
            if (!IsFinished)
            {
                (_expected, _work) = (MoreWork * _work, 0);
                _sheet = Begin(1);
            }
        }

        return !IsFinished;
    }

    public override Development Develop(Colouring colours)
    {
        Sheet sheet = _finished ?? _sheet;
        int[] shades = ShadesOf(colours);
        return new Development(sheet.Size, (first, pixels) => Paint(sheet.Tones.AsSpan(first, pixels.Length), shades, pixels));
    }

    private static void Paint(ReadOnlySpan<ushort> tones, int[] shades, Span<int> pixels)
    {
        for (int i = 0; i < tones.Length; i++)
        {
            pixels[i] = shades[tones[i]];
        }
    }

    // The colour of each tone.
    private static int[] ShadesOf(Colouring colours)
    {
        var colourAt = new int[TonesPerUnit + 1];
        for (int i = 0; i < colourAt.Length; i++)
        {
            colourAt[i] = Packed(colours.At((double)i / TonesPerUnit));
        }

        // Further inside, only the colours of the first look appear, forwards and backwards: a dark one could be invisible on the board.
        var shades = new int[Tones];
        for (int i = 1; i < Tones; i++)
        {
            int rest = i % (2 * TonesPerUnit); // the tone 0 is in the middle, a multiple of this
            shades[i] = colourAt[rest <= TonesPerUnit ? rest : 2 * TonesPerUnit - rest];
        }

        return shades;
    }

    private Sheet Begin(int coarseness)
    {
        PictureSize size = new((int)Math.Ceiling((double)Size.Width / coarseness), (int)Math.Ceiling((double)Size.Height / coarseness));
        IReadOnlyList<Copy> beginning = _motif.Beginning();
        double share = 1.0 / beginning.Count;
        for (int i = beginning.Count - 1; i >= 0; i--)
        {
            _open.Push(new Piece(beginning[i].Turn, beginning[i].Mirrored, beginning[i].Shift, _motif.Pattern == Pattern.Tree ? 1 : i * share, share, 0));
        }

        return new Sheet(View, size);
    }

    /// <summary>Draws a copy, or puts its copies on the stack.</summary>
    /// <returns>About how much work it was, compared with drawing one place.</returns>
    private int Draw(Piece piece)
    {
        const int WorkForOne = 8;
        Complex middle = piece.Of(_tuft.Middle);
        double radius = piece.Size * _tuft.Radius;
        if (!_sheet.IsNear(middle, radius))
        {
            return WorkForOne;
        }

        double pixels = radius * _sheet.PixelsPerUnit;
        int left = (_motif.Steps ?? int.MaxValue) - piece.Depth;
        if (pixels <= SmallestRadius)
        {
            _sheet.Draw(middle, piece.Tone + piece.Range / 2);
            return WorkForOne;
        }

        if (pixels <= SmallestRadius * Tuft.Fineness && left >= _tuft.Depth)
        {
            Places += _tuft.X.Length;
            _sheet.Draw(piece, _tuft);
            return WorkForOne + _tuft.X.Length;
        }

        if (_motif.Pattern == Pattern.Tree)
        {
            _sheet.DrawBranch(piece.Shift, piece.Of(CopiesMotif.Trunk), piece.Size, piece.Tone);
        }
        else if (left == 0)
        {
            _sheet.DrawShape([.. _motif.Outline().Select(piece.Of)], piece.Tone, piece.Tone + piece.Range);
        }

        if (left > 0)
        {
            double share = Math.Clamp(Math.Log(2 * pixels / _sheet.Size.Width) / Math.Log(Fading), 0, 1);
            for (int i = _tuft.Pieces.Count - 1; i >= 0; i--)
            {
                Piece copy = WithOwnColours(piece.With(_tuft.Pieces[i]), i, share);
                if (_tuft.Pieces[i].IsFlat)
                {
                    _sheet.DrawShape([piece.Of(0), piece.Of(Patterns.Shoot)], copy.Tone, copy.Tone + copy.Range);
                }
                else
                {
                    _open.Push(copy);
                }
            }
        }

        return WorkForOne;
    }

    /// <summary>
    /// Far inside, the whole picture is only a tiny part of the way, and would have only one colour. So the tone goes up and down once in every copy
    /// that is larger than the picture. This begins gently while the visitor zooms, and never changes a copy that has its colours already.
    /// </summary>
    private Piece WithOwnColours(Piece copy, int number, double share)
    {
        if (share == 0 || _motif.Pattern == Pattern.Tree)
        {
            return copy;
        }

        // Copies that are hardly smaller than the one before would otherwise go up and down too often.
        share *= Math.Min(1, -Math.Log2(_tuft.Pieces[number].Size));
        (double from, double to) = (Height(number), Height(number + 1));
        if (_motif.IsBackwards(number))
        {
            (from, to) = (to, from);
        }

        return copy with { Tone = copy.Tone + share * from, Range = copy.Range + share * (to - from) };

        // From -1/2 at the beginning to 1/2 in the middle and back.
        double Height(int border) => 0.5 - Math.Abs(2.0 * border / _tuft.Pieces.Count - 1);
    }

    /// <summary>What has been drawn: the tone of each pixel.</summary>
    private sealed class Sheet
    {
        // Up to so many pixels, a line is drawn point by point.
        private const double Thin = 4;

        // One pixel of the page in a usual window. In a larger or sharper picture, lines consist of more pixels.
        private const double UsualHeight = 730;

        // Nothing is close enough.
        private const int Far = int.MaxValue / 2;

        private readonly double _left, _top, _right, _bottom, _thickness;
        private readonly int[] _away; // so many steps from the curve, for the last row that has been thickened
        private int _thickened; // so many rows

        public Sheet(View view, PictureSize size)
        {
            Size = size;
            Tones = new ushort[size.Width * size.Height];
            _away = new int[size.Width];
            Array.Fill(_away, Far);
            PixelsPerUnit = 1 / view.PixelStep(size);
            _left = view.X.High - size.Width / 2.0 / PixelsPerUnit;
            _right = view.X.High + size.Width / 2.0 / PixelsPerUnit;
            _top = view.Y.High + size.Height / 2.0 / PixelsPerUnit;
            _bottom = view.Y.High - size.Height / 2.0 / PixelsPerUnit;
            _thickness = Math.Max(1, Math.Round(2 * Math.Min(size.Width, size.Height) / UsualHeight));
        }

        public PictureSize Size { get; }

        /// <summary>0 where nothing is. The tone 0 is in the middle.</summary>
        public ushort[] Tones { get; }

        public double PixelsPerUnit { get; }

        public bool IsNear(Complex middle, double radius) =>
            middle.Real + radius >= _left && middle.Real - radius <= _right && middle.Imaginary + radius >= _bottom && middle.Imaginary - radius <= _top;

        public void Draw(Complex place, double tone) => Set((place.Real - _left) * PixelsPerUnit, (_top - place.Imaginary) * PixelsPerUnit, NumberOf(tone));

        /// <summary>Puts all the small copies of the list into a copy.</summary>
        public void Draw(Piece piece, Tuft tuft)
        {
            // The same as Piece.Of, in pixels and without making numbers for each place: nearly the whole time is spent here.
            double scale = PixelsPerUnit;
            (Complex turn, Complex mirrored) = (piece.Turn, piece.Mirrored);
            double xx = (turn.Real + mirrored.Real) * scale, xy = (mirrored.Imaginary - turn.Imaginary) * scale, right = (piece.Shift.Real - _left) * scale;
            double yx = -(turn.Imaginary + mirrored.Imaginary) * scale, yy = (mirrored.Real - turn.Real) * scale, down = (_top - piece.Shift.Imaginary) * scale;
            double tone = NumberOf(piece.Tone), range = TonesPerUnit * piece.Range;
            double[] xs = tuft.X, ys = tuft.Y, along = tuft.Along;
            ushort[] tones = Tones;
            (int width, int height) = (Size.Width, Size.Height);
            for (int i = 0; i < xs.Length; i++)
            {
                double x = xs[i], y = ys[i];
                double column = xx * x + xy * y + right, row = yx * x + yy * y + down;
                if (column >= 0 && row >= 0 && column < width && row < height)
                {
                    tones[(int)row * width + (int)column] = (ushort)(int)(tone + range * along[i]);
                }
            }
        }

        public void DrawBranch(Complex from, Complex to, double size, double tone) => DrawLine(from, to, tone, tone, 0.056 * size * PixelsPerUnit + _thickness / 2);

        public void DrawShape(Complex[] corners, double from, double to)
        {
            for (int i = 1; i < corners.Length; i++)
            {
                DrawLine(corners[i - 1], corners[i], from, to, _thickness);
            }
        }

        // A line with round ends. Only the part in the picture costs time: far inside, a branch can be a million times longer than that.
        private void DrawLine(Complex from, Complex to, double toneFrom, double toneTo, double thickness)
        {
            double half = thickness / 2;
            (double x, double y) = ((from.Real - _left) * PixelsPerUnit, (_top - from.Imaginary) * PixelsPerUnit);
            (double right, double down) = ((to.Real - from.Real) * PixelsPerUnit, (from.Imaginary - to.Imaginary) * PixelsPerUnit);
            (double first, double last) = (0, 1);
            if (!Cut(x, right, Size.Width) || !Cut(y, down, Size.Height))
            {
                return;
            }

            double length = Math.Sqrt(right * right + down * down);
            if (thickness > Thin)
            {
                Fill();
                return;
            }

            int steps = (int)Math.Ceiling((last - first) * length);
            for (int i = 0; i <= steps; i++)
            {
                double share = steps == 0 ? first : first + (last - first) * i / steps;
                (double column, double row, ushort tone) = (x + share * right, y + share * down, NumberOf(toneFrom + share * (toneTo - toneFrom)));
                for (double dy = 0.5 - half; dy <= half - 0.5 + 1e-9; dy++)
                {
                    for (double dx = 0.5 - half; dx <= half - 0.5 + 1e-9; dx++)
                    {
                        Set(column + dx, row + dy, tone);
                    }
                }
            }

            // Leaves only the part between two edges of the picture, and says whether there is one.
            bool Cut(double start, double way, double end)
            {
                if (Math.Abs(way) < 1e-9)
                {
                    return start >= -half && start <= end + half;
                }

                (double one, double other) = ((-half - start) / way, (end + half - start) / way);
                (first, last) = (Math.Max(first, Math.Min(one, other)), Math.Min(last, Math.Max(one, other)));
                return first <= last;
            }

            // Every pixel around it that is not further away than half of its thickness.
            void Fill()
            {
                (double x1, double x2) = (x + first * right, x + last * right);
                (double y1, double y2) = (y + first * down, y + last * down);
                int left = (int)Math.Max(0, Math.Min(x1, x2) - half), end = (int)Math.Min(Size.Width - 1, Math.Max(x1, x2) + half);
                int bottom = (int)Math.Min(Size.Height - 1, Math.Max(y1, y2) + half);
                for (int row = (int)Math.Max(0, Math.Min(y1, y2) - half); row <= bottom; row++)
                {
                    for (int column = left; column <= end; column++)
                    {
                        (double dx, double dy) = (column + 0.5 - x, row + 0.5 - y);
                        double share = Math.Clamp((dx * right + dy * down) / (length * length), 0, 1);
                        (double across, double along) = (dx - share * right, dy - share * down);
                        if (across * across + along * along <= half * half)
                        {
                            Tones[row * Size.Width + column] = NumberOf(toneFrom + share * (toneTo - toneFrom));
                        }
                    }
                }
            }
        }

        /// <summary>Makes a curve of single pixels as thick as a line, to the right and down.</summary>
        /// <param name="pixels">About so many pixels are looked at. Then it is time for a pause.</param>
        /// <returns>False if everything is done.</returns>
        public bool Thicken(int pixels)
        {
            for (int end = Math.Min(Size.Height, _thickened + 1 + pixels / Size.Width); _thickened < end; _thickened++)
            {
                ThickenRow(_thickened * Size.Width);
            }

            return _thickened < Size.Height;
        }

        // An empty pixel gets the tone of the closest one to the left or above, counted in steps.
        private void ThickenRow(int first)
        {
            (ushort[] tones, int[] away) = (Tones, _away);
            int most = (int)_thickness - 1, width = away.Length, left = Far;
            for (int column = 0; column < width; column++)
            {
                int i = first + column, above = away[column];
                if (tones[i] != 0)
                {
                    left = 0;
                }
                else if (Math.Min(left, above) < most)
                {
                    tones[i] = left <= above ? tones[i - 1] : tones[i - width];
                    left = Math.Min(left, above) + 1;
                }
                else
                {
                    left = Far;
                }

                away[column] = left;
            }
        }

        private void Set(double column, double row, ushort tone)
        {
            if (column >= 0 && row >= 0 && column < Size.Width && row < Size.Height)
            {
                Tones[(int)row * Size.Width + (int)column] = tone;
            }
        }

        private static ushort NumberOf(double tone) => (ushort)Math.Clamp(CopiesPicture.Tones / 2 + TonesPerUnit * tone, 1, CopiesPicture.Tones - 1);
    }
}

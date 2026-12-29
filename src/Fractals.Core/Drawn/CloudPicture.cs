using System.Numerics;
using Fractals.Core.Recipes;

namespace Fractals.Core.Drawn;

/// <summary>
/// A cloud of points: a picture that counts how often each pixel is hit. It is never finished, but at some point nobody sees any more that it gets
/// smoother.
/// </summary>
public sealed class CloudPicture : DrawnPicture
{
    // Each takes about a millisecond.
    private const int JumpsAtOnce = 10_000, LotsAtOnce = 2_000;

    // The picture of a whole cloud is smooth after so many for each pixel: a hundred million jumps, or forty million numbers c, on a computer.
    private const int JumpsPerPixel = 110, LotsPerPixel = 45;

    // In a part of it, most of them land outside. So long they may go on until as many have landed inside.
    private const int Patience = 6;

    // A loop needs no more to be seen.
    private const int JumpsInALoop = 1_000_000;

    // While there are few hits, squares of so many pixels count as one, or nothing would be seen but sand. With so many hits for each pixel, they become
    // smaller. The Buddhabrot is a glow without edges, so sand would disturb more than a blur.
    private const int Coarsest = 4;
    private const double HitsForHalf = 1, HitsForWhole = 6, MoreForAGlow = 4;

    private readonly CloudMotif _motif;
    private readonly Buddhabrot? _buddhabrot;
    private readonly HitMap _map; // for the Buddhabrot, the picture of all its paths
    private Complex _place;

    /// <summary>Begins a picture.</summary>
    /// <param name="motif">The cloud.</param>
    /// <param name="view">The part of the plane.</param>
    /// <param name="size">The size of the picture.</param>
    /// <param name="before">A picture of the same cloud, if there is one.</param>
    public CloudPicture(CloudMotif motif, View view, PictureSize size, CloudPicture? before = null) : base(view, size)
    {
        _motif = motif;
        if (before is not null && before._motif.Attractor == motif.Attractor && before.View == view && before.Size == size)
        {
            // Only the tone is another one. The hits are the same.
            (_buddhabrot, _map, _place, Loop, Count) = (before._buddhabrot, before._map, before._place, before.Loop, before.Count);
            return;
        }

        if (motif.Attractor is not { } attractor)
        {
            _buddhabrot = new Buddhabrot(view, size, new Random());
            _map = _buddhabrot.Maps[^1];
            return;
        }

        _map = new HitMap(view, size);
        bool isSame = before?._motif.Attractor == attractor;
        (_place, Loop) = isSame ? (before!._place, before.Loop) : (attractor.Arrive(Attractor.Start), attractor.Loop(Attractor.Start));
    }

    /// <summary>So often the point has jumped, or so many numbers c have been drawn.</summary>
    public long Count { get; private set; }

    /// <summary>The stops of the loop in which the point ends, or null if it goes on to new places forever.</summary>
    public IReadOnlyList<Complex>? Loop { get; }

    public override bool CanBeSeen => Count > 0;

    public override bool IsBetterThanAnOldOne => HitsPerPixel >= 0.5 || Count >= 0.2 * Enough;

    public override int Progress => (int)(Count / (_buddhabrot is null ? JumpsAtOnce : 2 * LotsAtOnce));

    // A whole cloud ends with its last hit, and a part of it, where few come by, when patience does.
    public override double Share
    {
        get
        {
            double tried = (double)Count / Enough, landed = Loop is null ? HitsPerPixel / JumpsPerPixel : 1;
            return Math.Clamp(Math.Max(_buddhabrot is null && Loop is null ? landed : Math.Min(tried, landed), Loop is null ? tried / Patience : 0), 0, 1);
        }
    }

    private int Pixels => Size.Width * Size.Height;

    private double HitsPerPixel => (double)_map.Hits / Pixels;

    // After so many, a whole cloud is smooth.
    private long Enough => Loop is null ? (_buddhabrot is null ? JumpsPerPixel : LotsPerPixel) * (long)Pixels : JumpsInALoop;

    public override bool GoOn()
    {
        if (_buddhabrot is null)
        {
            _place = _motif.Attractor!.Jump(_place, JumpsAtOnce, _map);
            Count += JumpsAtOnce;
            return Loop is null ? HitsPerPixel < JumpsPerPixel && Count < Patience * Enough : Count < Enough;
        }

        _buddhabrot.Draw(LotsAtOnce);
        Count = _buddhabrot.Drawn;
        return Count < Enough || (HitsPerPixel < JumpsPerPixel && Count < Patience * Enough);
    }

    public override Development Develop(Colouring colours)
    {
        // The dots of a loop would only become larger.
        double hits = HitsPerPixel / (_buddhabrot is null ? 1 : MoreForAGlow);
        int coarseness = Loop is not null || hits >= HitsForWhole ? 1 : hits >= HitsForHalf ? Coarsest / 2 : Coarsest;
        if (_buddhabrot is not null && colours.Palette.Equals(Palette.Classic))
        {
            // As in chapter 9: the long paths are red, and the short ones blue.
            HitMap[] maps = [.. _buddhabrot.Maps.Select(map => map.Merged(coarseness))];
            return Exposure.OfThree(red: maps[2], green: maps[1], blue: maps[0], _motif.Tone, colours.Density, colours.Shift);
        }

        return Exposure.Of(_map.Merged(coarseness), colours.Palette.ForACloud, _motif.Tone, colours.Density, colours.Shift);
    }
}

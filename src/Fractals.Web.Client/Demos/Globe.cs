using System.Numerics;
using Fractals.Core;
using Fractals.Web.Client.Interop;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Client.Demos;

/// <summary>A place on a globe, and the place with both angles doubled. A small ring around the first one shows what this does to neighbours.</summary>
/// <param name="Longitude">In degrees along the equator.</param>
/// <param name="Latitude">In degrees from the equator towards the pole.</param>
public sealed record Globe(int Longitude, int Latitude)
{
    private const int Snap = 5;

    // Twice as far, the place is still on the side that can be seen, or at the pole.
    private const int MostLongitude = 50, MostLatitude = 45;

    // In degrees as seen from the middle of the globe.
    private const double RingSize = 10;

    /// <summary>The globe has the radius 1.</summary>
    public static readonly Area Frame = new(-1.5, -1.12, 1.5, 1.12);

    private static readonly (Point3 Right, Point3 Up, Point3 Back) s_camera = Photo.CameraAt(double.DegreesToRadians(45), double.DegreesToRadians(28));

    /// <summary>All places for the ring, every five degrees.</summary>
    public static Track Track { get; } = Track.Among(
        [
            .. from latitude in Enumerable.Range(0, MostLatitude / Snap + 1)
               from longitude in Enumerable.Range(0, MostLongitude / Snap + 1)
               select Seen(At(Snap * longitude, Snap * latitude)),
        ],
        rowLength: MostLongitude / Snap + 1);

    /// <summary>Where the place is in the drawing.</summary>
    public Complex Place => Seen(At(Longitude, Latitude));

    /// <summary>Where the place with the doubled angles is.</summary>
    public Complex DoubledPlace => Seen(Mandelbulb.Raise(At(Longitude, Latitude), 2));

    /// <summary>How many times as wide the ring becomes in its middle, along the circle of latitude. Towards the pole, it always becomes twice as large.</summary>
    public double Sideways => 2 * Math.Cos(2 * double.DegreesToRadians(Latitude)) / Math.Cos(double.DegreesToRadians(Latitude));

    /// <summary>The place that belongs to one of the places of <see cref="Track"/>.</summary>
    public static Globe From(Complex place) =>
        (from latitude in Enumerable.Range(0, MostLatitude / Snap + 1)
         from longitude in Enumerable.Range(0, MostLongitude / Snap + 1)
         select new Globe(Snap * longitude, Snap * latitude)).MinBy(globe => (globe.Place - place).Magnitude)!;

    /// <summary>The small ring, and what becomes of it when both angles of all its points are doubled.</summary>
    public (Complex[] Ring, Complex[] Doubled) Rings()
    {
        // Around the place, to the east and to the north.
        Point3 middle = At(Longitude, Latitude), east = At(Longitude + 90, 0), north = At(Longitude, Latitude + 90);
        double size = double.DegreesToRadians(RingSize);
        Point3[] ring =
        [
            .. from i in Enumerable.Range(0, 72)
               let angle = Math.Tau * i / 72
               select Math.Cos(size) * middle + Math.Sin(size) * (Math.Cos(angle) * east + Math.Sin(angle) * north),
        ];
        return ([.. ring.Select(Seen)], [.. ring.Select(point => Seen(Mandelbulb.Raise(point, 2)))]);
    }

    /// <summary>The way along the equator and then up to a place with these angles.</summary>
    public static Complex[] Way(int longitude, int latitude) =>
    [
        .. Enumerable.Range(0, longitude + 1).Select(angle => Seen(At(angle, 0))),
        .. Enumerable.Range(0, latitude + 1).Select(angle => Seen(At(longitude, angle))),
    ];

    /// <summary>The equator, circles of latitude and meridians, each as far as it can be seen from the front.</summary>
    public static IEnumerable<Complex[]> Net()
    {
        foreach (int latitude in (int[])[-60, -30, 0, 30, 60])
        {
            yield return InFront(Enumerable.Range(0, 181).Select(i => At(45 - 180 + 2 * i, latitude)));
        }

        for (int longitude = 0; longitude < 360; longitude += 30)
        {
            yield return InFront(Enumerable.Range(0, 91).Select(i => At(longitude, -90 + 2 * i)));
        }

        // What can be seen of such a line is always in one piece, because all of them begin at the back or at a pole.
        static Complex[] InFront(IEnumerable<Point3> line) => [.. line.Where(point => point.Dot(s_camera.Back) > 0).Select(Seen)];
    }

    /// <summary>What becomes of the ring.</summary>
    public string Sentence(Lang lang)
    {
        string wide = lang.Times(Sideways);
        return Latitude switch
        {
            0 => lang.Pick(
                "On the equator, the ring becomes twice as high and twice as wide. It stays round.",
                "Am Äquator wird der Ring doppelt so hoch und doppelt so breit. Er bleibt rund."),
            MostLatitude => lang.Pick(
                "Here the middle of the ring lands on the pole, and there its width is 0. The ring is pinched like a bow tie.",
                "Hier landet die Mitte des Rings auf dem Pol, und dort ist seine Breite 0. Der Ring ist eingeschnürt wie eine Fliege am Hemdkragen."),
            _ => lang.Pick(
                $"Here the ring becomes twice as high, but in the middle only {wide} as wide.",
                $"Hier wird der Ring doppelt so hoch, aber in der Mitte nur {wide} so breit."),
        };
    }

    private static Point3 At(double longitude, double latitude)
    {
        (double sin, double cos) = Math.SinCos(double.DegreesToRadians(longitude));
        (double sinUp, double cosUp) = Math.SinCos(double.DegreesToRadians(latitude));
        return new(cosUp * cos, cosUp * sin, sinUp);
    }

    private static Complex Seen(Point3 point) => new(point.Dot(s_camera.Right), point.Dot(s_camera.Up));
}

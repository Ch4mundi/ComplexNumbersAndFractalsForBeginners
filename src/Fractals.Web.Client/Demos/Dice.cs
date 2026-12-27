using System.Numerics;
using Fractals.Core;
using Fractals.Web.Client.Interop;
using Fractals.Web.Client.Localization;

namespace Fractals.Web.Client.Demos;

/// <summary>Two dice that make the same two quarter turns in a different order, and two cards that do the same in the plane.</summary>
public static class Dice
{
    /// <summary>The part of the plane that shows both.</summary>
    public static readonly Area Frame = new(-4.3, -2.6, 4.3, 2.1);

    /// <summary>How far each of the two is away from the middle.</summary>
    public const double Beside = 2.15;

    /// <summary>The turns of a card, in degrees. If both were the same, there would be no order.</summary>
    public const double LargeTurn = 90, SmallTurn = 45;

    // The camera sees the front, the right side and the top.
    private static readonly (Point3 Right, Point3 Up, Point3 Back) s_camera = Photo.CameraAt(double.DegreesToRadians(-62), double.DegreesToRadians(24));

    // Opposite faces of a die add up to seven. The first of the other two directions leads to the right on the face, the second up.
    private static readonly (int Eyes, Point3 Outwards, Point3 Right, Point3 Up)[] s_faces =
    [
        (1, new(0, 0, 1), new(1, 0, 0), new(0, 1, 0)),
        (6, new(0, 0, -1), new(0, 1, 0), new(1, 0, 0)),
        (2, new(0, -1, 0), new(1, 0, 0), new(0, 0, 1)),
        (5, new(0, 1, 0), new(-1, 0, 0), new(0, 0, 1)),
        (3, new(1, 0, 0), new(0, 1, 0), new(0, 0, 1)),
        (4, new(-1, 0, 0), new(0, -1, 0), new(0, 0, 1)),
    ];

    private static readonly (double Right, double Up)[] s_corners = [(-1, -1), (1, -1), (1, 1), (-1, 1)];

    /// <summary>A face that can be seen.</summary>
    /// <param name="Eyes">Its number.</param>
    /// <param name="Corners">Its corners in the plane of the drawing.</param>
    /// <param name="Dots">The middles of its eyes.</param>
    public sealed record Face(int Eyes, Complex[] Corners, Complex[] Dots);

    /// <summary>A die in the middle of a movement.</summary>
    /// <param name="turnsFirst">Whether it turns to the left before it tips forward, or the other way around.</param>
    /// <param name="time">0 at the beginning, 1 after the first movement, 2 at the end.</param>
    /// <returns>All faces that can be seen, around 0.</returns>
    public static IReadOnlyList<Face> Faces(bool turnsFirst, double time)
    {
        return
        [
            .. from face in s_faces
               where Move(face.Outwards, turnsFirst, time).Dot(s_camera.Back) > 1e-9
               let onFace = (Func<(double Right, double Up), Complex>)(place => Seen(face.Outwards + place.Right * face.Right + place.Up * face.Up))
               select new Face(face.Eyes, [.. s_corners.Select(onFace)], [.. DotsOf(face.Eyes).Select(onFace)]),
        ];

        // Straight from the place to the camera.
        Complex Seen(Point3 place)
        {
            Point3 moved = Move(place, turnsFirst, time);
            return new(moved.Dot(s_camera.Right), moved.Dot(s_camera.Up));
        }
    }

    /// <summary>The number on top at the end.</summary>
    public static int OnTop(bool turnsFirst) => s_faces.Single(face => Move(face.Outwards, turnsFirst, 2).Z > 0.99).Eyes;

    /// <summary>The direction of a card in degrees. It points up at the beginning.</summary>
    /// <param name="largeFirst">Whether the large turn comes first.</param>
    /// <param name="time">0 at the beginning, 1 after the first turn, 2 at the end.</param>
    public static double Direction(bool largeFirst, double time)
    {
        (double first, double second) = largeFirst ? (LargeTurn, SmallTurn) : (SmallTurn, LargeTurn);
        return 90 + first * Math.Clamp(time, 0, 1) + second * Math.Clamp(time - 1, 0, 1);
    }

    /// <summary>The corners of a card and the arrow on it, around 0.</summary>
    public static (Complex[] Corners, Complex From, Complex To) Card(double direction)
    {
        Complex ahead = Complex.FromPolarCoordinates(1, double.DegreesToRadians(direction)), aside = ahead * Complex.ImaginaryOne;
        return ([1.4 * ahead + 0.95 * aside, -1.4 * ahead + 0.95 * aside, -1.4 * ahead - 0.95 * aside, 1.4 * ahead - 0.95 * aside], -0.9 * ahead, 0.9 * ahead);
    }

    /// <summary>What there is to see at the beginning and at the end.</summary>
    public static string Sentence(Lang lang, bool isInSpace, bool isDone) => (isInSpace, isDone) switch
    {
        (false, false) => lang.Pick(
            "Both cards lie the same way. Each will make a quarter turn and an eighth of a turn, but in a different order.",
            "Beide Karten liegen gleich. Jede macht gleich eine Vierteldrehung und eine Achteldrehung, aber in anderer Reihenfolge."),
        (false, true) => lang.Pick(
            "Both cards lie the same way again. The order makes no difference.",
            "Beide Karten liegen wieder gleich. Die Reihenfolge ist egal."),
        (true, false) => lang.Pick(
            "Both dice lie the same way, with the 1 on top. Each will turn once to the left and tip once forward, but in a different order.",
            "Beide Würfel liegen gleich, mit der 1 oben. Jeder dreht sich gleich einmal nach links und kippt einmal nach vorn, aber in anderer Reihenfolge."),
        (true, true) => lang.Pick(
            $"Now the {OnTop(true)} is on top of one die and the {OnTop(false)} on top of the other. The order makes a difference.",
            $"Jetzt liegt bei einem Würfel die {OnTop(true)} oben und beim anderen die {OnTop(false)}. Die Reihenfolge ist nicht egal."),
    };

    private static Point3 Move(Point3 point, bool turnsFirst, double time)
    {
        (double first, double second) = (Math.PI / 2 * Math.Clamp(time, 0, 1), Math.PI / 2 * Math.Clamp(time - 1, 0, 1));
        return turnsFirst ? Tip(Turn(point, first), second) : Turn(Tip(point, first), second);

        // Around the upright axis, to the left as seen from above.
        static Point3 Turn(Point3 p, double angle)
        {
            (double sin, double cos) = Math.SinCos(angle);
            return new(p.X * cos - p.Y * sin, p.X * sin + p.Y * cos, p.Z);
        }

        // The top comes to the front.
        static Point3 Tip(Point3 p, double angle)
        {
            (double sin, double cos) = Math.SinCos(angle);
            return new(p.X, p.Y * cos - p.Z * sin, p.Y * sin + p.Z * cos);
        }
    }

    private static (double Right, double Up)[] DotsOf(int eyes)
    {
        const double Far = 0.52;
        (double, double)[] two = [(-Far, Far), (Far, -Far)], four = [.. two, (-Far, -Far), (Far, Far)];
        return eyes switch
        {
            1 => [(0, 0)],
            2 => two,
            3 => [.. two, (0, 0)],
            4 => four,
            5 => [.. four, (0, 0)],
            _ => [.. four, (-Far, 0), (Far, 0)],
        };
    }
}

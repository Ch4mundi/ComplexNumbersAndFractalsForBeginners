#:project ../../src/Fractals.Core/Fractals.Core.csproj
#:property PublishAot=false

// Draws the small pictures of the generator and the three to rebuild from their recipes, so that nobody gets something else than what the picture has
// promised:
//
//   dotnet run tools/generator/pictures.cs <folder>
//
// It writes PAM files into the folders "generator" and "rebuild". The app uses them as WebP, which is much smaller:
//
//   for f in <folder>/generator/*.pam; do cwebp -quiet -q 80 -m 6 -sharp_yuv $f -o src/Fractals.Web/wwwroot/images/generator/$(basename $f .pam).webp; done
//
// and the same for "rebuild". Run it again after a change in ReadyMade.cs or Riddle.cs.

using System.Numerics;
using System.Text;
using Fractals.Core;
using Fractals.Core.Drawn;
using Fractals.Core.Recipes;

const int Fineness = 4; // so many points in each direction for one pixel, or the edge would flicker
string folder = args is [string given] ? given : ".";
PictureSize size = default, fine = default;
Draw("generator", new PictureSize(480, 288), ReadyMade.All.Select(picture => (picture.Key, picture.Recipe)));
Draw("rebuild", new PictureSize(960, 576), Riddle.All.Select(riddle => (riddle.Key, riddle.Recipe)));

void Draw(string name, PictureSize wanted, IEnumerable<(string Key, Recipe Recipe)> pictures)
{
    (size, fine) = (wanted, new PictureSize(Fineness * wanted.Width, Fineness * wanted.Height));
    Directory.CreateDirectory(Path.Combine(folder, name));
    foreach ((string key, Recipe recipe) in pictures)
    {
        Write(Path.Combine(folder, name, key + ".pam"), ColoursOf(recipe));
        Console.WriteLine($"{name}/{key}");
    }
}

// The colour at a place of the fine picture. Beside a body and between copies there is none: the board shines through.
Func<double, double, (byte, byte, byte)?> ColoursOf(Recipe recipe)
{
    View view = recipe.SeenIn(fine);
    switch (recipe.Motif)
    {
        case FamilyMotif { Family: var family, IsJulia: var isJulia, C: var c } motif:
            int limit = motif.Steps ?? view.StepLimit + (isJulia ? 700 : 0);
            return InPlane(point =>
            {
                (Complex start, Complex added) = isJulia ? (point, c ?? 0) : (0, point);
                return Escape.Smooth(family, start, added, limit) is { } smooth
                    ? recipe.Colours.At(recipe.Colours.HasBands ? Escape.Count(family, start, added, limit) : 0, smooth)
                    : default;
            });
        case OwnMotif motif:
            int most = motif.Steps ?? view.StepLimit + (motif.IsJulia ? 700 : 0);
            return InPlane(point => motif.Flee(point, most) is { } fled ? recipe.Colours.At(fled.Steps, fled.Smooth) : default);
        case NewtonMotif motif:
            return InPlane(point => Newton.FindWith(motif.StepLength, point, view.StepLimit, [.. motif.Solutions]) is { } found ? recipe.Colours.At(found) : default);
        case BodyMotif motif:
            Photo photo = new(motif.Body, motif.Steps, motif.Knife ?? Photo.NoKnife, view, fine);
            return (right, down) => photo.At(right, down) is { } seen ? recipe.Colours.At(seen) : null;
        case Motif motif when DrawnPicture.IsFor(motif):
            DrawnPicture drawn = DrawnPicture.Of(motif, view, fine);
            while (drawn.GoOn())
            {
            }

            var pixels = new int[fine.Width * fine.Height];
            int width = drawn.Develop(recipe.Colours, pixels).Width;
            return width != fine.Width ? throw new InvalidOperationException($"{motif.Kind} is not finished.") : (right, down) =>
            {
                int pixel = pixels[(int)down * width + (int)right];
                return pixel == 0 ? null : ((byte)pixel, (byte)(pixel >> 8), (byte)(pixel >> 16));
            };
        default:
            throw new NotSupportedException($"Nobody can draw {recipe.Motif.GetType().Name}.");
    }

    Func<double, double, (byte, byte, byte)?> InPlane(Func<Complex, (byte, byte, byte)> colourOf) => (right, down) =>
    {
        (TwoDoubles x, TwoDoubles y) = view.At(right, down, fine);
        return colourOf(new Complex(x.High, y.High));
    };
}

void Write(string path, Func<double, double, (byte Red, byte Green, byte Blue)?> colourAt)
{
    var pixels = new byte[4 * size.Width * size.Height];
    Parallel.For(0, size.Height, row =>
    {
        for (int column = 0; column < size.Width; column++)
        {
            (double red, double green, double blue, int hits) = (0, 0, 0, 0);
            for (int i = 0; i < Fineness * Fineness; i++)
            {
                if (colourAt(column * Fineness + i % Fineness + 0.5, row * Fineness + i / Fineness + 0.5) is var (r, g, b))
                {
                    (red, green, blue, hits) = (red + ToLight(r), green + ToLight(g), blue + ToLight(b), hits + 1);
                }
            }

            int first = 4 * (row * size.Width + column);
            pixels[first + 3] = (byte)(255 * hits / (Fineness * Fineness));
            if (hits > 0)
            {
                (pixels[first], pixels[first + 1], pixels[first + 2]) = (ToByte(red / hits), ToByte(green / hits), ToByte(blue / hits));
            }
        }
    });

    using FileStream file = File.Create(path);
    file.Write(Encoding.ASCII.GetBytes($"P7\nWIDTH {size.Width}\nHEIGHT {size.Height}\nDEPTH 4\nMAXVAL 255\nTUPLTYPE RGB_ALPHA\nENDHDR\n"));
    file.Write(pixels);

    // Light can be averaged, the numbers of a colour cannot.
    static double ToLight(byte value) => Math.Pow(value / 255.0, 2.2);

    static byte ToByte(double light) => (byte)Math.Round(255 * Math.Pow(light, 1 / 2.2));
}

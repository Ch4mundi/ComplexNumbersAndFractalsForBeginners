#:project ../../src/Fractals.Core/Fractals.Core.csproj
#:property PublishAot=false

// Draws the two pictures of the Mandelbrot set that chapter 7 shows as a map, in the colours of chapter 6:
//
//   dotnet run tools/map/map.cs <folder>
//
// It writes PNG files. The app uses them as WebP, which is much smaller:
//
//   cwebp -q 82 -m 6 -sharp_yuv <folder>/mandelbrot.png -o src/Fractals.Web/wwwroot/images/mandelbrot.webp
//   cwebp -q 82 -m 6 -sharp_yuv <folder>/bulbs.png -o src/Fractals.Web/wwwroot/images/bulbs.webp
//
// The parts of the plane are those of MapPicture.Whole and MapPicture.Bulbs. If one changes, both have to.

using System.Buffers.Binary;
using System.IO.Compression;
using System.Numerics;
using System.Text;
using Fractals.Core;

const int Fineness = 4; // so many points in each direction for one pixel, or the edge would flicker
const int Patience = 25_000; // as in JuliaSet: black only means "stays"

string folder = args is [string given] ? given : ".";
var colouring = new Colouring(Palette.Classic, Density: 0.3, Shift: 0.6); // Starts.Colouring

Draw("mandelbrot.png", -2.1, -1.25, 0.9, 1.25, 1440);
Draw("bulbs.png", -1.3, -0.2, 0.6, 1.1, 1520);

void Draw(string name, double left, double bottom, double right, double top, int width)
{
    double step = (right - left) / width;
    int height = (int)Math.Round((top - bottom) / step);
    var rows = new byte[height][];
    Parallel.For(0, height, row =>
    {
        rows[row] = new byte[1 + 3 * width]; // the first byte says that the row is stored as it is
        for (int column = 0; column < width; column++)
        {
            (double red, double green, double blue) = (0, 0, 0);
            for (int i = 0; i < Fineness * Fineness; i++)
            {
                Complex c = new(left + (column + (i % Fineness + 0.5) / Fineness) * step, top - (row + (i / Fineness + 0.5) / Fineness) * step);
                if (Escape.Smooth(Family.Mandelbrot, 0, c, Patience) is { } smooth)
                {
                    (byte r, byte g, byte b) = colouring.At(0, smooth);
                    (red, green, blue) = (red + ToLight(r), green + ToLight(g), blue + ToLight(b));
                }
            }

            int at = 1 + 3 * column;
            (rows[row][at], rows[row][at + 1], rows[row][at + 2]) = (ToByte(red), ToByte(green), ToByte(blue));
        }
    });

    string path = Path.Combine(folder, name);
    WritePng(path, width, height, rows);
    Console.WriteLine($"{path}: {width} x {height}");
}

// Light can be averaged, the numbers of a colour cannot.
static double ToLight(byte value) => Math.Pow(value / 255.0, 2.2);

static byte ToByte(double light) => (byte)Math.Round(255 * Math.Pow(light / (Fineness * Fineness), 1 / 2.2));

static void WritePng(string path, int width, int height, byte[][] rows)
{
    using FileStream file = File.Create(path);
    file.Write([0x89, (byte)'P', (byte)'N', (byte)'G', (byte)'\r', (byte)'\n', 0x1A, (byte)'\n']);

    var header = new byte[13];
    BinaryPrimitives.WriteInt32BigEndian(header, width);
    BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), height);
    (header[8], header[9]) = (8, 2); // eight bits each for red, green and blue
    WriteChunk(file, "IHDR", header);

    var packed = new MemoryStream();
    using (var zlib = new ZLibStream(packed, CompressionLevel.Fastest, leaveOpen: true))
    {
        foreach (byte[] row in rows)
        {
            zlib.Write(row);
        }
    }

    WriteChunk(file, "IDAT", packed.ToArray());
    WriteChunk(file, "IEND", []);
}

static void WriteChunk(FileStream file, string type, byte[] data)
{
    byte[] body = [.. Encoding.ASCII.GetBytes(type), .. data];
    Span<byte> number = stackalloc byte[4];
    BinaryPrimitives.WriteInt32BigEndian(number, data.Length);
    file.Write(number);
    file.Write(body);

    uint sum = ~0u;
    foreach (byte value in body)
    {
        sum ^= value;
        for (int bit = 0; bit < 8; bit++)
        {
            sum = (sum >> 1) ^ ((sum & 1) * 0xEDB88320u);
        }
    }

    BinaryPrimitives.WriteUInt32BigEndian(number, ~sum);
    file.Write(number);
}

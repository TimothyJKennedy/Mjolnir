using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

if (args.Length < 2)
{
    Console.Error.WriteLine("Usage: GenerateIcon <source.png> <output.ico>");
    return 1;
}

var sourcePath = Path.GetFullPath(args[0]);
var outputPath = Path.GetFullPath(args[1]);

using var source = new Bitmap(sourcePath);
using var square = PrepareSquareIcon(source);
SaveMultiResolutionIcon(outputPath, square, [16, 32, 48, 64, 128, 256]);

Console.WriteLine($"Wrote {outputPath}");
return 0;

static Bitmap PrepareSquareIcon(Bitmap source)
{
    const int canvasSize = 512;
    const float fillRatio = 0.98f;

    using var cleaned = RemoveBackground(source);
    var bounds = GetContentBounds(cleaned);
    if (bounds.Width == 0 || bounds.Height == 0)
    {
        bounds = new Rectangle(0, 0, source.Width, source.Height);
    }

    var pad = (int)Math.Ceiling(Math.Max(bounds.Width, bounds.Height) * 0.01f);
    bounds = Rectangle.Inflate(bounds, pad, pad);
    bounds.Intersect(new Rectangle(0, 0, cleaned.Width, cleaned.Height));

    using var cropped = cleaned.Clone(bounds, PixelFormat.Format32bppArgb);

    using var canvas = new Bitmap(canvasSize, canvasSize, PixelFormat.Format32bppArgb);
    using var graphics = Graphics.FromImage(canvas);
    graphics.Clear(Color.Transparent);
    graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
    graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
    graphics.SmoothingMode = SmoothingMode.HighQuality;

    var scale = Math.Min(
        canvasSize / (float)cropped.Width,
        canvasSize / (float)cropped.Height) * fillRatio;

    var drawWidth = (int)(cropped.Width * scale);
    var drawHeight = (int)(cropped.Height * scale);
    var x = (canvasSize - drawWidth) / 2;
    var y = (canvasSize - drawHeight) / 2;

    graphics.DrawImage(cropped, x, y, drawWidth, drawHeight);
    return new Bitmap(canvas);
}

static Rectangle GetContentBounds(Bitmap bitmap)
{
    var minX = bitmap.Width;
    var minY = bitmap.Height;
    var maxX = 0;
    var maxY = 0;

    for (var y = 0; y < bitmap.Height; y++)
    {
        for (var x = 0; x < bitmap.Width; x++)
        {
            if (bitmap.GetPixel(x, y).A <= 10)
            {
                continue;
            }

            if (x < minX) minX = x;
            if (y < minY) minY = y;
            if (x > maxX) maxX = x;
            if (y > maxY) maxY = y;
        }
    }

    if (maxX < minX || maxY < minY)
    {
        return Rectangle.Empty;
    }

    return Rectangle.FromLTRB(minX, minY, maxX + 1, maxY + 1);
}

static Bitmap RemoveBackground(Bitmap source)
{
    var result = new Bitmap(source.Width, source.Height, PixelFormat.Format32bppArgb);
    for (var y = 0; y < source.Height; y++)
    {
        for (var x = 0; x < source.Width; x++)
        {
            var pixel = source.GetPixel(x, y);
            if (pixel.A <= 10 || IsBackground(pixel))
            {
                result.SetPixel(x, y, Color.FromArgb(0, 0, 0, 0));
            }
            else
            {
                result.SetPixel(x, y, pixel);
            }
        }
    }

    return result;
}

static bool IsBackground(Color pixel)
{
    return pixel.R <= 18 && pixel.G <= 18 && pixel.B <= 24;
}

static void SaveMultiResolutionIcon(string path, Bitmap source, int[] sizes)
{
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);

    using var fileStream = File.Create(path);
    using var writer = new BinaryWriter(fileStream);

    var pngImages = sizes
        .Select(size => EncodePng(Resize(source, size)))
        .ToArray();

    writer.Write((ushort)0);
    writer.Write((ushort)1);
    writer.Write((ushort)pngImages.Length);

    var offset = 6 + 16 * pngImages.Length;
    foreach (var (size, png) in sizes.Zip(pngImages))
    {
        writer.Write((byte)(size >= 256 ? 0 : size));
        writer.Write((byte)(size >= 256 ? 0 : size));
        writer.Write((byte)0);
        writer.Write((byte)0);
        writer.Write((ushort)1);
        writer.Write((ushort)32);
        writer.Write(png.Length);
        writer.Write(offset);
        offset += png.Length;
    }

    foreach (var png in pngImages)
    {
        writer.Write(png);
    }
}

static byte[] EncodePng(Bitmap bitmap)
{
    using var stream = new MemoryStream();
    bitmap.Save(stream, ImageFormat.Png);
    return stream.ToArray();
}

static Bitmap Resize(Bitmap source, int size)
{
    var result = new Bitmap(size, size, PixelFormat.Format32bppArgb);
    using var graphics = Graphics.FromImage(result);
    graphics.Clear(Color.Transparent);
    graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
    graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
    graphics.DrawImage(source, 0, 0, size, size);
    return result;
}

namespace DotMosaic.Core;

/// <summary>A decoded photo: four bytes (red, green, blue, alpha) per pixel, top row first.</summary>
public sealed class RgbaImage
{
    public RgbaImage(int width, int height, byte[] pixels)
    {
        if (width <= 0 || height <= 0) throw new ArgumentException("The image is empty.");
        if (pixels.Length != width * height * 4) throw new ArgumentException("The pixel data does not match the image size.", nameof(pixels));
        (Width, Height, Pixels) = (width, height, pixels);
    }

    public int Width { get; }
    public int Height { get; }
    public byte[] Pixels { get; }
}

/// <summary>
/// Which part of the photo to use. Zoom 1 is the largest area with the board's proportions;
/// CenterX and CenterY (0 to 1) slide that area across the photo.
/// </summary>
public sealed record Crop(double Zoom = 1, double CenterX = 0.5, double CenterY = 0.5)
{
    /// <summary>The chosen area in photo pixels.</summary>
    public (double X, double Y, double Width, double Height) Area(int photoWidth, int photoHeight, double aspect)
    {
        var w = Math.Min(photoWidth, photoHeight * aspect) / Math.Max(1, Zoom);
        var h = w / aspect;
        return ((photoWidth - w) * Math.Clamp(CenterX, 0, 1), (photoHeight - h) * Math.Clamp(CenterY, 0, 1), w, h);
    }
}

/// <summary>Tone changes made before matching. Each runs from -1 to 1, and 0 changes nothing.</summary>
public sealed record Adjustments(double Brightness = 0, double Contrast = 0, double Saturation = 0);

internal static class PhotoSampler
{
    /// <summary>Averages the cropped photo down to width x height samples, over white where the photo is transparent.</summary>
    public static LinearRgb[] Sample(RgbaImage photo, Crop crop, Adjustments adjust, int width, int height)
    {
        var (cx, cy, cw, ch) = crop.Area(photo.Width, photo.Height, (double)width / height);
        var result = new LinearRgb[width * height];
        for (var y = 0; y < height; y++)
        {
            var (y0, y1) = Span(cy, ch, y, height, photo.Height);
            for (var x = 0; x < width; x++)
            {
                var (x0, x1) = Span(cx, cw, x, width, photo.Width);
                float r = 0, g = 0, b = 0;
                for (var py = y0; py < y1; py++)
                {
                    var i = (py * photo.Width + x0) * 4;
                    for (var px = x0; px < x1; px++, i += 4)
                    {
                        var c = LinearRgb.FromSrgb(photo.Pixels[i], photo.Pixels[i + 1], photo.Pixels[i + 2]);
                        var a = photo.Pixels[i + 3] / 255f;
                        r += c.R * a + 1 - a;
                        g += c.G * a + 1 - a;
                        b += c.B * a + 1 - a;
                    }
                }
                var n = 1f / ((x1 - x0) * (y1 - y0));
                result[y * width + x] = Adjust(new LinearRgb(r * n, g * n, b * n), adjust);
            }
        }
        return result;
    }

    private static (int From, int To) Span(double start, double length, int index, int count, int limit)
    {
        var from = Math.Clamp((int)Math.Floor(start + length * index / count), 0, limit - 1);
        var to = Math.Clamp((int)Math.Floor(start + length * (index + 1) / count), from + 1, limit);
        return (from, to);
    }

    private static LinearRgb Adjust(LinearRgb c, Adjustments a)
    {
        if (a is { Brightness: 0, Contrast: 0, Saturation: 0 }) return c;
        // Cube roots are close to perceived lightness, so equal slider steps look equal.
        var contrast = a.Contrast >= 0 ? 1 + 1.5 * a.Contrast : 1 + 0.9 * a.Contrast;
        double Tone(float v) => (Math.Cbrt(v) - 0.6) * contrast + 0.6 + 0.4 * a.Brightness;
        double r = Tone(c.R), g = Tone(c.G), b = Tone(c.B);
        var gray = 0.3 * r + 0.6 * g + 0.1 * b;
        var saturation = 1 + a.Saturation;
        float Back(double v)
        {
            v = Math.Clamp(gray + (v - gray) * saturation, 0, 1);
            return (float)(v * v * v);
        }
        return new LinearRgb(Back(r), Back(g), Back(b));
    }
}

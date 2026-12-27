namespace DotMosaic.Core;

/// <summary>Draws the mosaic from above, with the plate and its studs showing where dots do not cover them.</summary>
public static class PreviewRenderer
{
    public static RgbaImage Render(Mosaic mosaic, int pixelsPerStud)
    {
        var p = pixelsPerStud;
        int w = mosaic.Board.Width, h = mosaic.Board.Height;
        var pixels = new byte[w * p * h * p * 4];
        var bare = Tile(null, mosaic.Board.Color, p);
        var tiles = new Dictionary<PlacedDot, byte[]>();
        for (var row = 0; row < h; row++)
        {
            for (var column = 0; column < w; column++)
            {
                var tile = bare;
                if (mosaic[column, row] is { } dot && !tiles.TryGetValue(dot, out tile))
                    tiles[dot] = tile = Tile(dot, mosaic.Board.Color, p);
                for (var y = 0; y < p; y++)
                    Buffer.BlockCopy(tile!, y * p * 4, pixels, ((row * p + y) * w + column) * p * 4, p * 4);
            }
        }
        return new RgbaImage(w * p, h * p, pixels);
    }

    /// <summary>One stud of the picture, with soft edges, a thin dark rim and the studs drawn in.</summary>
    private static byte[] Tile(PlacedDot? dot, LegoColor plate, int p)
    {
        const int fine = 4;
        var dotColor = dot?.Color.On(plate).ToSrgb() ?? default;
        var tile = new byte[p * p * 4];
        for (var py = 0; py < p; py++)
        {
            for (var px = 0; px < p; px++)
            {
                double r = 0, g = 0, b = 0;
                for (var s = 0; s < fine * fine; s++)
                {
                    var x = (px + (s % fine + 0.5) / fine) * 20 / p - 10;
                    var z = (py + (s / fine + 0.5) / fine) * 20 / p - 10;
                    var on = dot is { } d && d.Shape.Covers(d.Rotation, x, z);
                    var (cr, cg, cb) = on ? dotColor : (plate.R, plate.G, plate.B);
                    var shade = 1.0;
                    if (on && Rim(dot!.Value, x, z)) shade = 0.82;
                    else if (on && dot!.Value.Shape == DotShapes.CheeseSlope) shade = z < 6 ? 1.06 : 0.92; // one flat face, up to a narrow ridge
                    else if (on && dot!.Value.Shape.Kind == DotKind.Slope) shade =1.06 - 0.02 * z - 0.0012 * z * z; // light from the back
                    else if (!on || dot!.Value.Shape.Kind == DotKind.Plate)
                    {
                        var radius = Math.Sqrt(x * x + z * z);
                        if (radius is > 5 and <= 6) shade = x + z > 0 ? 0.75 : 1.15;
                    }
                    r += cr * shade; g += cg * shade; b += cb * shade;
                }
                var i = (py * p + px) * 4;
                tile[i] = Byte(r); tile[i + 1] = Byte(g); tile[i + 2] = Byte(b); tile[i + 3] = 255;
            }
        }
        return tile;

        static byte Byte(double sum) => (byte)Math.Min(255, sum / (fine * fine));
    }

    private static bool Rim(PlacedDot dot, double x, double z)
    {
        const double edge = 0.7;
        bool In(double u, double v) => Math.Abs(u) <= 10 && Math.Abs(v) <= 10 && dot.Shape.Covers(dot.Rotation, u, v);
        return !In(x - edge, z) || !In(x + edge, z) || !In(x, z - edge) || !In(x, z + edge);
    }
}

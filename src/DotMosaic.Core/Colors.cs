namespace DotMosaic.Core;

public enum ColorGroup { Solid, Metallic, Transparent, Special }

/// <summary>A LEGO color, identified by its LDraw color code, which is what BrickLink Studio reads from an LDraw model.</summary>
/// <param name="Alpha">255 for opaque colors. Lower values let the plate underneath show through.</param>
public sealed record LegoColor(int Code, string Name, byte R, byte G, byte B, ColorGroup Group, byte Alpha)
{
    /// <summary>The LDraw code written to the model. It differs from <see cref="Code"/> only for colors that this app made up.</summary>
    public int ExportCode { get; init; } = Code;
    public string Hex => $"#{R:X2}{G:X2}{B:X2}";
    internal LinearRgb Linear { get; } = LinearRgb.FromSrgb(R, G, B);

    /// <summary>The color as it looks on top of a plate. For transparent colors this is an estimate.</summary>
    internal LinearRgb On(LegoColor plate) => Linear * (Alpha / 255f) + plate.Linear * (1 - Alpha / 255f);
}

/// <summary>
/// The colors that the supported parts exist in. Codes and values come from LDraw's LDConfig.ldr (2026-11-09).
/// Names are BrickLink's.
/// </summary>
public static class LegoColors
{
    /// <summary>
    /// Not a LEGO color: it stands for all white tiles with any print on them, and is exported as plain white.
    /// It is a little darker than white, as a guess at how a print looks from a distance.
    /// </summary>
    public const int PrintedWhite = 1_000_015;

    public static IReadOnlyList<LegoColor> All{ get; } =
    [
        C(15, "White", 0xF4F4F4, ColorGroup.Solid),
        C(PrintedWhite, "White with print", 0xE4E4E4, ColorGroup.Solid) with { ExportCode = 15 },
        C(503, "Very Light Gray", 0xBCB4A5, ColorGroup.Solid),
        C(151, "Very Light Bluish Gray", 0xC8C8C8, ColorGroup.Solid),
        C(7, "Light Gray", 0x8A928D, ColorGroup.Solid),
        C(71, "Light Bluish Gray", 0x969696, ColorGroup.Solid),
        C(8, "Dark Gray", 0x545955, ColorGroup.Solid),
        C(72, "Dark Bluish Gray", 0x646464, ColorGroup.Solid),
        C(0, "Black", 0x1B2A34, ColorGroup.Solid),
        C(320, "Dark Red", 0x720012, ColorGroup.Solid),
        C(4, "Red", 0xB40000, ColorGroup.Solid),
        C(402, "Reddish Orange", 0xCA4C0B, ColorGroup.Solid),
        C(353, "Coral", 0xFF6D77, ColorGroup.Solid),
        C(430, "Warm Pink", 0xF79B9B, ColorGroup.Solid),
        C(77, "Rose Pink", 0xFECCCF, ColorGroup.Solid),
        C(13, "Pink", 0xF6A9BB, ColorGroup.Solid),
        C(29, "Bright Pink", 0xFF9ECD, ColorGroup.Solid),
        C(5, "Dark Pink", 0xD3359D, ColorGroup.Solid),
        C(26, "Magenta", 0x901F76, ColorGroup.Solid),
        C(22, "Purple", 0x671F81, ColorGroup.Solid),
        C(85, "Dark Purple", 0x441A91, ColorGroup.Solid),
        C(30, "Medium Lavender", 0xA06EB9, ColorGroup.Solid),
        C(31, "Lavender", 0xCDA4DE, ColorGroup.Solid),
        C(431, "Blue Violet", 0x665EA7, ColorGroup.Solid),
        C(272, "Dark Blue", 0x19325A, ColorGroup.Solid),
        C(1, "Blue", 0x1E5AA8, ColorGroup.Solid),
        C(321, "Dark Azure", 0x469BC3, ColorGroup.Solid),
        C(322, "Medium Azure", 0x68C3E2, ColorGroup.Solid),
        C(313, "Maersk Blue", 0xABD9FF, ColorGroup.Solid),
        C(73, "Medium Blue", 0x7396C8, ColorGroup.Solid),
        C(212, "Bright Light Blue", 0x9DC3F7, ColorGroup.Solid),
        C(379, "Sand Blue", 0x70819A, ColorGroup.Solid),
        C(3, "Dark Turquoise", 0x069D9F, ColorGroup.Solid),
        C(323, "Light Aqua", 0xD3F2EA, ColorGroup.Solid),
        C(378, "Sand Green", 0x708E7C, ColorGroup.Solid),
        C(288, "Dark Green", 0x00451A, ColorGroup.Solid),
        C(2, "Green", 0x00852B, ColorGroup.Solid),
        C(10, "Bright Green", 0x58AB41, ColorGroup.Solid),
        C(27, "Lime", 0xA5CA18, ColorGroup.Solid),
        C(326, "Yellowish Green", 0xE2F99A, ColorGroup.Solid),
        C(330, "Olive Green", 0x77774E, ColorGroup.Solid),
        C(368, "Neon Yellow", 0xEDFF21, ColorGroup.Solid),
        C(226, "Bright Light Yellow", 0xFFEC6C, ColorGroup.Solid),
        C(14, "Yellow", 0xFAC80A, ColorGroup.Solid),
        C(191, "Bright Light Orange", 0xFCAC00, ColorGroup.Solid),
        C(462, "Medium Orange", 0xF58624, ColorGroup.Solid),
        C(25, "Orange", 0xD67923, ColorGroup.Solid),
        C(484, "Dark Orange", 0x91501C, ColorGroup.Solid),
        C(308, "Dark Brown", 0x352100, ColorGroup.Solid),
        C(6, "Brown", 0x543324, ColorGroup.Solid),
        C(70, "Reddish Brown", 0x5F3109, ColorGroup.Solid),
        C(84, "Medium Nougat", 0xAA7D55, ColorGroup.Solid),
        C(371, "Medium Tan", 0xCCA373, ColorGroup.Solid),
        C(92, "Nougat", 0xBB805A, ColorGroup.Solid),
        C(78, "Light Nougat", 0xFFC995, ColorGroup.Solid),
        C(28, "Dark Tan", 0x897D62, ColorGroup.Solid),
        C(19, "Tan", 0xD7BA8C, ColorGroup.Solid),
        C(297, "Pearl Gold", 0xAA7F2E, ColorGroup.Metallic),
        C(82, "Metallic Gold", 0xDBAC34, ColorGroup.Metallic),
        C(80, "Metallic Silver", 0x767676, ColorGroup.Metallic),
        C(179, "Flat Silver", 0x898788, ColorGroup.Metallic),
        C(148, "Pearl Dark Gray", 0x484D48, ColorGroup.Metallic),
        C(135, "Pearl Light Gray", 0xA0A0A0, ColorGroup.Metallic),
        C(334, "Chrome Gold", 0xDFC176, ColorGroup.Metallic),
        C(383, "Chrome Silver", 0xCECECE, ColorGroup.Metallic),
        C(60, "Chrome Antique Brass", 0x645A4C, ColorGroup.Metallic),
        C(47, "Trans-Clear", 0xFCFCFC, ColorGroup.Transparent, 128),
        C(10375, "Trans-Black", 0x212121, ColorGroup.Transparent, 128),
        C(40, "Trans-Brown", 0x635F52, ColorGroup.Transparent, 128),
        C(36, "Trans-Red", 0xC91A09, ColorGroup.Transparent, 128),
        C(57, "Trans-Orange", 0xF08F1C, ColorGroup.Transparent, 128),
        C(38, "Trans-Neon Orange", 0xFF800D, ColorGroup.Transparent, 128),
        C(46, "Trans-Yellow", 0xF5CD2F, ColorGroup.Transparent, 128),
        C(54, "Trans-Neon Yellow", 0xDAB000, ColorGroup.Transparent, 128),
        C(42, "Trans-Neon Green", 0xC0FF00, ColorGroup.Transparent, 128),
        C(35, "Trans-Bright Green", 0x56E646, ColorGroup.Transparent, 128),
        C(34, "Trans-Green", 0x237841, ColorGroup.Transparent, 128),
        C(43, "Trans-Light Blue", 0xAEE9EF, ColorGroup.Transparent, 128),
        C(41, "Trans-Medium Blue", 0x559AB7, ColorGroup.Transparent, 128),
        C(33, "Trans-Dark Blue", 0x0020A0, ColorGroup.Transparent, 128),
        C(52, "Trans-Purple", 0xA5A5CB, ColorGroup.Transparent, 128),
        C(37, "Trans-Dark Pink", 0xDF6695, ColorGroup.Transparent, 128),
        C(360, "Satin Trans-Clear", 0xFCFCFC, ColorGroup.Special, 240),
        C(363, "Satin Trans-Brown", 0x635F52, ColorGroup.Special, 200),
        C(362, "Satin Trans-Light Blue", 0xAEE9EF, ColorGroup.Special, 200),
        C(10366, "Satin Trans-Dark Blue", 0x0020A0, ColorGroup.Special, 200),
        C(365, "Satin Trans-Purple", 0x671F81, ColorGroup.Special, 200),
        C(367, "Satin Trans-Bright Green", 0x56E646, ColorGroup.Special, 200),
        C(117, "Glitter Trans-Clear", 0xEEEEEE, ColorGroup.Special, 128),
        C(114, "Glitter Trans-Dark Pink", 0xDF6695, ColorGroup.Special, 128),
        C(302, "Glitter Trans-Light Blue", 0xAEE9EF, ColorGroup.Special, 128),
        C(329, "Glow In Dark White", 0xF5F3D7, ColorGroup.Special, 245),
        C(21, "Glow in Dark Opaque", 0xE0FFB0, ColorGroup.Special, 245),
        C(294, "Glow In Dark Trans", 0xBDC6AD, ColorGroup.Special, 200),
    ];

    private static readonly Dictionary<int, LegoColor> ByCode = All.ToDictionary(c => c.Code);

    // BrickLink's "Known" colors on each part's catalog page, read once on 2026-12-27.
    private static readonly Dictionary<string, int[]> Existing = new()
    {
        ["3070b"] = [15, PrintedWhite, 7, 71, 8, 72, 0, 320, 4, 402, 353, 430, 77, 29, 5, 26, 22, 85, 30, 31, 431, 272, 1, 321, 322, 313, 73, 212, 379, 3, 323, 378, 288, 2, 10, 27, 326, 330, 368, 226, 14, 191, 25, 484, 308, 6, 70, 84, 371, 92, 78, 28, 19, 82, 80, 47, 40, 36, 57, 46, 42, 34, 43, 33],
        ["25269"] = [15, 71, 72, 0, 320, 4, 402, 353, 29, 5, 26, 85, 30, 31, 272, 1, 321, 322, 73, 212, 379, 3, 323, 378, 288, 2, 10, 27, 326, 330, 368, 226, 14, 191, 25, 484, 308, 70, 84, 371, 92, 78, 28, 19, 297, 82, 80, 148, 47, 36, 46, 42, 35, 43, 33, 37, 363, 362, 10366, 365, 367, 117, 329],
        ["98138"] = [15, PrintedWhite, 71, 72, 0, 320, 4, 402, 353, 29, 5, 26, 85, 30, 31, 272, 1, 321, 322, 73, 212, 379, 3, 323, 288, 2, 10, 27, 326, 330, 368, 226, 14, 191, 25, 484, 308, 70, 84, 92, 78, 28, 19, 297, 82, 179, 47, 10375, 40, 36, 57, 46, 35, 34, 43, 33, 52, 37, 360, 362, 10366, 365, 367, 117, 114, 302, 329],
        ["24246"] = [15, 71, 72, 0, 320, 4, 402, 353, 29, 5, 26, 85, 30, 31, 431, 272, 1, 321, 322, 73, 212, 379, 3, 323, 378, 288, 2, 10, 27, 326, 330, 226, 14, 191, 25, 484, 70, 84, 371, 92, 78, 19, 297, 179, 148, 10375, 36, 57, 34, 43],
        ["49307"] = [15, 71, 72, 0, 320, 4, 353, 29, 5, 26, 85, 30, 272, 1, 321, 322, 3, 323, 378, 288, 2, 27, 14, 191, 25, 484, 70, 84, 371, 92, 78, 28, 19, 82],
        ["54200"] = [15, 71, 72, 0, 320, 4, 402, 353, 29, 5, 26, 85, 30, 31, 272, 1, 321, 322, 73, 212, 379, 3, 323, 378, 288, 2, 10, 27, 326, 330, 368, 226, 14, 191, 25, 484, 308, 70, 84, 371, 78, 28, 19, 297, 82, 80, 179, 47, 40, 36, 57, 46, 42, 35, 34, 43, 41, 33, 52, 37, 294],
        ["3024"] = [15, 503, 7, 71, 8, 72, 0, 320, 4, 402, 353, 430, 77, 13, 29, 5, 26, 85, 30, 31, 431, 272, 1, 321, 322, 313, 73, 212, 379, 3, 323, 378, 288, 2, 10, 27, 326, 330, 368, 226, 14, 191, 462, 25, 484, 308, 6, 70, 84, 371, 92, 78, 28, 19, 297, 80, 148, 47, 10375, 40, 36, 57, 46, 42, 34, 43, 33, 362],
        ["6141"] = [15, 7, 71, 8, 72, 0, 320, 4, 29, 5, 26, 85, 30, 31, 272, 1, 322, 379, 3, 323, 378, 2, 10, 27, 326, 330, 226, 14, 191, 25, 484, 308, 6, 70, 84, 92, 78, 28, 19, 297, 80, 179, 148, 135, 334, 383, 60, 47, 40, 36, 57, 38, 46, 54, 42, 35, 34, 43, 41, 33, 52, 37, 360, 329, 21],
        ["24866"] = [15, 71, 320, 4, 402, 353, 430, 29, 5, 26, 30, 31, 272, 1, 321, 212, 323, 288, 2, 10, 27, 226, 14, 191, 25, 19, 297],
    };

    public static LegoColor Get(int code) =>
        ByCode.TryGetValue(code, out var c) ? c : throw new ArgumentException($"Unknown LEGO color code {code}.", nameof(code));

    public static bool Exists(int code) => ByCode.ContainsKey(code);

    /// <summary>The colors that a part has been made in, in the order of <see cref="All"/>.</summary>
    public static IReadOnlyList<LegoColor> For(DotShape shape) => Existing[shape.Id].Select(Get).ToList();

    private static LegoColor C(int code, string name, int rgb, ColorGroup group, byte alpha = 255) =>
        new(code, name, (byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, group, alpha);
}

/// <summary>Light intensities, where mixing two colors by area is a plain weighted average.</summary>
internal readonly record struct LinearRgb(float R, float G, float B)
{
    private static readonly float[] ToLinear = Enumerable.Range(0, 256).Select(i =>
    {
        var c = i / 255.0;
        return (float)(c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4));
    }).ToArray();

    public static LinearRgb FromSrgb(byte r, byte g, byte b) => new(ToLinear[r], ToLinear[g], ToLinear[b]);
    public static LinearRgb operator +(LinearRgb a, LinearRgb b) => new(a.R + b.R, a.G + b.G, a.B + b.B);
    public static LinearRgb operator -(LinearRgb a, LinearRgb b) => new(a.R - b.R, a.G - b.G, a.B - b.B);
    public static LinearRgb operator *(LinearRgb a, float k) => new(a.R * k, a.G * k, a.B * k);
    public (byte R, byte G, byte B) ToSrgb()
    {
        static byte Encode(float v) =>
            (byte)Math.Round(255 * Math.Clamp(v <= 0.0031308f ? 12.92 * v : 1.055 * Math.Pow(v, 1 / 2.4) - 0.055, 0, 1));
        return (Encode(R), Encode(G), Encode(B));
    }

    public LinearRgb Clamp() => new(Math.Clamp(R, 0, 1), Math.Clamp(G, 0, 1), Math.Clamp(B, 0, 1));
}

/// <summary>Oklab, a color space in which straight-line distance is close to how different two colors look.</summary>
internal readonly record struct Oklab(float L, float A, float B)
{
    public static Oklab FromLinear(LinearRgb c)
    {
        var l = MathF.Cbrt(0.4122214708f * c.R + 0.5363325363f * c.G + 0.0514459929f * c.B);
        var m = MathF.Cbrt(0.2119034982f * c.R + 0.6806995451f * c.G + 0.1073969566f * c.B);
        var s = MathF.Cbrt(0.0883024619f * c.R + 0.2817188376f * c.G + 0.6299787005f * c.B);
        return new(0.2104542553f * l + 0.7936177850f * m - 0.0040720468f * s,
                   1.9779984951f * l - 2.4285922050f * m + 0.4505937099f * s,
                   0.0259040371f * l + 0.7827717662f * m - 0.8086757660f * s);
    }

    public static Oklab operator +(Oklab a, Oklab b) => new(a.L + b.L, a.A + b.A, a.B + b.B);
    public static Oklab operator -(Oklab a, Oklab b) => new(a.L - b.L, a.A - b.A, a.B - b.B);
    public static Oklab operator *(Oklab a, float k) => new(a.L * k, a.A * k, a.B * k);
    public static float Dot(Oklab a, Oklab b) => a.L * b.L + a.A * b.A + a.B * b.B;
    public float LengthSquared => Dot(this, this);
}

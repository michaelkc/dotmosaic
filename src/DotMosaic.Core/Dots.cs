namespace DotMosaic.Core;

public enum DotKind { Tile, Slope, Plate }

/// <summary>
/// A 1x1 element. <see cref="Id"/> is also the LDraw part number. The outline is seen from above in LDraw units
/// (one stud is 20 x 20, centred on 0,0; x points right and z points down), before any rotation.
/// </summary>
public sealed class DotShape
{
    private readonly Func<double, double, bool> _outline;

    internal DotShape(string id, string name, string brickLinkId, int rotations, DotKind kind, Func<double, double, bool> outline)
        => (Id, Name, BrickLinkId, Rotations, Kind, _outline) = (id, name, brickLinkId, rotations, kind, outline);

    public string Id { get; }
    /// <summary>The part's name on BrickLink.</summary>
    public string Name { get; }
    /// <summary>The part's number on BrickLink, which can differ from LDraw's.</summary>
    public string BrickLinkId { get; }
    /// <summary>How many quarter turns look different: 1 or 4.</summary>
    public int Rotations { get; }
    public DotKind Kind { get; }
    /// <summary>
    /// How far the origin of the LDraw part lies below the top of the baseplate (y points down).
    /// Tiles and plates have it on their upper face, 8 units up. Slopes have it on their underside.
    /// </summary>
    internal int OriginY => Kind == DotKind.Slope ? 0 : -8;

    /// <summary>Whether the dot covers a point of the stud after being turned.</summary>
    public bool Covers(int rotation, double x, double z)
    {
        // The inverse of QuarterTurn, which is also what the exported model uses.
        var (c, s) = QuarterTurn(rotation);
        return _outline(c * x - s * z, s * x + c * z);
    }

    /// <summary>cos and sin of a turn about the vertical axis: x' = c*x + s*z, z' = -s*x + c*z.</summary>
    internal static (int Cos, int Sin) QuarterTurn(int rotation) => (rotation & 3) switch
    {
        0 => (1, 0), 1 => (0, 1), 2 => (-1, 0), _ => (0, -1),
    };
}

public static class DotShapes
{
    public static DotShape Square { get; } = new("3070b", "Tile 1 x 1", "3070", 1, DotKind.Tile, (_, _) => true);
    public static DotShape Quarter { get; } = new("25269", "Tile, Round 1 x 1 Quarter", "25269", 4, DotKind.Tile,
        (x, z) => Sq(x + 10) + Sq(z - 10) <= 400);
    public static DotShape Round { get; } = new("98138", "Tile, Round 1 x 1", "98138", 1, DotKind.Tile, (x, z) => Sq(x) + Sq(z) <= 100);
    public static DotShape Half { get; } = new("24246", "Tile, Round 1 x 1 Half Circle Extended", "24246", 4, DotKind.Tile,
        (x, z) => z >= 0 || Sq(x) + Sq(z) <= 100);
    /// <summary>Covers the whole stud and arches up between the front and back edges, so turning it does not change its color.</summary>
    public static DotShape CurvedSlope { get; } = new("49307", "Slope, Curved 1 x 1 x 2/3 Double", "49307", 1, DotKind.Slope, (_, _) => true);
    /// <summary>The "cheese slope". It also covers the whole stud. Its high side is at the bottom of the picture.</summary>
    public static DotShape CheeseSlope { get; } = new("54200", "Slope 30 1 x 1 x 2/3", "54200", 1, DotKind.Slope, (_, _) => true);
    public static DotShape SquarePlate { get; } = new("3024", "Plate 1 x 1", "3024", 1, DotKind.Plate, (_, _) => true);
    public static DotShape RoundPlate { get; } = new("6141", "Plate, Round 1 x 1", "6141", 1, DotKind.Plate, (x, z) => Sq(x) + Sq(z) <= 100);
    public static DotShape Flower { get; } = new("24866", "Plate, Round 1 x 1 with Flower Edge", "24866", 1, DotKind.Plate, IsFlower);

    public static IReadOnlyList<DotShape> All { get; } = [Square, Quarter, Round, Half, CurvedSlope, CheeseSlope, SquarePlate, RoundPlate, Flower];

    public static DotShape Get(string id) =>
        All.FirstOrDefault(s => s.Id == id) ?? throw new ArgumentException($"Unknown dot shape '{id}'.", nameof(id));

    private static bool IsFlower(double x, double z)
    {
        if (Sq(x) + Sq(z) <= 25) return true;
        for (var i = 0; i < 5; i++)
        {
            var (s, c) = Math.SinCos(2 * Math.PI * i / 5);
            if (Sq(x - 4.75 * s) + Sq(z - 4.75 * c) <= 28) return true; // measured on the LDraw part
        }
        return false;
    }

    private static double Sq(double v) => v * v;
}

/// <summary>One kind of dot you own. <see cref="Quantity"/> is null when you have more than you could ever need.</summary>
public sealed record DotLot(string ShapeId, int ColorCode, int? Quantity = null);

/// <summary>A baseplate that carries the dots. <see cref="Id"/> is the LDraw part number.</summary>
public sealed record BasePlate(string Id, int Studs)
{
    public static BasePlate Standard { get; } = new("3811", 32);

    /// <summary>The LEGO Classic baseplate colors: Blue (set 11025), Bright Green (11023) and Light Bluish Gray (11024).</summary>
    public static IReadOnlyList<LegoColor> Colors { get; } = [LegoColors.Get(1), LegoColors.Get(10), LegoColors.Get(71)];
}

/// <summary>The board: a grid of equal plates in one color.</summary>
public sealed record Board(BasePlate Plate, int Columns, int Rows, LegoColor Color)
{
    public int Width => Plate.Studs * Columns;
    public int Height => Plate.Studs * Rows;
}

using System.Text.Json;

namespace DotMosaic.Core;

/// <summary>Saves and loads the list of dots you own, and offers a ready-made list to start from.</summary>
public static class Inventory
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    /// <summary>The names are there for people reading the file. Only the ids and quantities are read back.</summary>
    public static string ToJson(IEnumerable<DotLot> dots) => JsonSerializer.Serialize(dots.Select(d => new
    {
        Shape = DotShapes.Get(d.ShapeId).Name, Color = LegoColors.Get(d.ColorCode).Name, d.ShapeId, d.ColorCode, d.Quantity,
    }), Options);

    /// <summary>Reads a saved list. Throws <see cref="FormatException"/> when it is not one.</summary>
    public static IReadOnlyList<DotLot> FromJson(string json)
    {
        List<DotLot?>? dots;
        try { dots = JsonSerializer.Deserialize<List<DotLot?>>(json, Options); }
        catch (JsonException e) { throw new FormatException("This file is not a saved dot list.", e); }
        if (dots is null) throw new FormatException("This file is not a saved dot list.");
        foreach (var dot in dots)
        {
            if (dot is null || DotShapes.All.All(s => s.Id != dot.ShapeId) || !LegoColors.Exists(dot.ColorCode))
                throw new FormatException("The list has a shape or color that this app does not know.");
            if (dot.Quantity < 0) throw new FormatException("The list has a negative quantity.");
        }
        return dots!;
    }

    /// <summary>The 1x1 tiles in LEGO set 41935, Lots of DOTS, from the inventory on brickset.com.</summary>
    public static IReadOnlyList<DotLot> LotsOfDots { get; } = Lots(
        ("3070b", 20, [0, 10, 26, 226, 288, 322, 85, 378, 15]), ("3070b", 30, [1, 3, 14, 353]),
        ("25269", 20, [323, 0, 25, 4, 26, 272, 31, 322, 85, 326, 15]), ("25269", 30, [1, 3, 14, 353]),
        ("98138", 20, [323, 25, 4, 272, 31]), ("98138", 30, [1, 3, 14, 353]),
        ("24246", 20, [0, 85, 15]), ("24246", 30, [1, 3, 14, 353]));

    /// <summary>Every tile and slope in every color it is known in, without limits. Plates look like tiles from above, so they are left out.</summary>
    public static IReadOnlyList<DotLot> Everything { get; } = DotShapes.All.Where(s => s.Kind != DotKind.Plate)
        .SelectMany(s => LegoColors.For(s).Where(c => c.Code != LegoColors.PrintedWhite).Select(c => new DotLot(s.Id, c.Code))).ToArray();

    private static DotLot[] Lots(params (string Shape, int Quantity, int[] Colors)[] groups) =>
        groups.SelectMany(g => g.Colors.Select(c => new DotLot(g.Shape, c, g.Quantity))).ToArray();
}

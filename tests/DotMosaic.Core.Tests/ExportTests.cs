using System.IO.Compression;
using System.Text;

namespace DotMosaic.Core.Tests;

public class ExportTests
{
    private static async Task<Mosaic> Sample()
    {
        var pixels = new byte[32 * 16 * 4];
        new Random(3).NextBytes(pixels);
        return await MosaicEngine.BuildAsync(new(new(new BasePlate("3867", 16), 2, 1, LegoColors.Get(0)), Inventory.LotsOfDots, new(32, 16, pixels)));
    }

    [Fact]
    public async Task Writes_one_line_per_part_on_the_stud_grid()
    {
        var mosaic = await Sample();
        var parts = StudioExport.ToLDraw(mosaic, "Test").Split("\r\n").Where(l => l.StartsWith("1 ")).Select(l => l.Split(' ')).ToList();

        Assert.Equal(["-160", "160"], parts.Take(2).Select(p => p[2]));
        Assert.All(parts.Take(2), p => Assert.Equal(("3867.dat", "0", "0"), (p[14], p[3], p[4])));
        Assert.Equal(mosaic.DotCount + 2, parts.Count);
        for (var i = 0; i < 512; i++)
        {
            var (p, dot) = (parts[i + 2], mosaic[i % 32, i / 32]!.Value);
            Assert.Equal((i % 32 * 20 - 310, -8, i / 32 * 20 - 150), (int.Parse(p[2]), int.Parse(p[3]), int.Parse(p[4])));
            Assert.Equal((dot.Color.Code.ToString(), dot.Shape.Id + ".dat"), (p[1], p[14]));
        }
    }

    [Fact]
    public async Task Curved_slopes_stand_on_the_plate_and_are_used_after_tiles()
    {
        var red = Enumerable.Range(0, 64).SelectMany(_ => new byte[] { 0xB4, 0, 0, 255 }).ToArray();
        DotLot[] dots = [new("49307", 4, 200), new("3070b", 4, 100)];
        var mosaic = await MosaicEngine.BuildAsync(new(new(new BasePlate("3867", 16), 1, 1, LegoColors.Get(0)), dots, new(8, 8, red)));
        var lines = StudioExport.ToLDraw(mosaic, "Test").Split("\r\n");
        // LDraw draws 49307 from y = -16 up to its origin, and tiles from their origin down to y = 8.
        Assert.Equal(156, lines.Count(l => l.EndsWith(" 49307.dat") && l.Split(' ')[3] == "0"));
        Assert.Equal(100, lines.Count(l => l.EndsWith(" 3070b.dat") && l.Split(' ')[3] == "-8"));
    }

    [Fact]
    public async Task Cheese_slopes_stand_on_the_plate()
    {
        var mosaic = await MosaicEngine.BuildAsync(new(new(new BasePlate("3867", 16), 1, 1, LegoColors.Get(1)), [new("54200", 14)], new(1, 1, [255, 200, 0, 255])));
        var lines = StudioExport.ToLDraw(mosaic, "Test").Split("\r\n");
        Assert.Equal(256, lines.Count(l => l.StartsWith("1 14 ") && l.EndsWith(" 54200.dat") && l.Split(' ')[3] == "0"));
    }

    [Fact]
    public async Task Printed_white_tiles_are_counted_apart_but_exported_as_white()
    {
        DotLot[] dots = [new("3070b", 15, 100), new("3070b", LegoColors.PrintedWhite, 156)];
        Assert.Equal(dots, Inventory.FromJson(Inventory.ToJson(dots)));
        Assert.Equal([DotShapes.Square, DotShapes.Round], DotShapes.All.Where(s => LegoColors.For(s).Any(c => c.Code == LegoColors.PrintedWhite)));

        var mosaic = await MosaicEngine.BuildAsync(new(new(new BasePlate("3867", 16), 1, 1, LegoColors.Get(1)), dots, new(1, 1, [255, 255, 255, 255])));
        Assert.Equal([100, 156], mosaic.Usage.Select(u => u.Used));
        Assert.Equal(256, StudioExport.ToLDraw(mosaic, "Test").Split("\r\n").Count(l => l.StartsWith("1 15 ") && l.EndsWith(" 3070b.dat")));
    }

    [Fact]
    public async Task Studio_file_holds_the_same_model()
    {
        var mosaic = await Sample();
        using var zip = new ZipArchive(new MemoryStream(StudioExport.ToStudioFile(mosaic, "Test")));
        using var reader = new StreamReader(zip.GetEntry("model.ldr")!.Open(), Encoding.UTF8);
        Assert.Equal(StudioExport.ToLDraw(mosaic, "Test"), reader.ReadToEnd());
        Assert.NotNull(zip.GetEntry("thumbnail.png"));
    }

    [Fact]
    public void Every_shape_has_colors_and_the_set_only_holds_dots_that_exist()
    {
        Assert.All(DotShapes.All, s => Assert.Contains(LegoColors.For(s), c => c.Name == "White"));
        Assert.All(Inventory.LotsOfDots, l => Assert.Contains(LegoColors.For(DotShapes.Get(l.ShapeId)), c => c.Code == l.ColorCode));
    }

    [Fact]
    public void Everything_holds_each_real_color_of_each_tile_and_slope_once_without_limit()
    {
        var lots = Inventory.Everything;
        Assert.Equal(lots.Count, lots.Distinct().Count());
        Assert.All(lots, l => Assert.Null(l.Quantity));
        Assert.DoesNotContain(lots, l => l.ColorCode == LegoColors.PrintedWhite || DotShapes.Get(l.ShapeId).Kind == DotKind.Plate);
        Assert.Contains(new DotLot("54200", 85), lots);
    }

    [Fact]
    public void Dot_list_survives_saving_and_bad_lists_are_refused()
    {
        Assert.Equal(Inventory.LotsOfDots, Inventory.FromJson(Inventory.ToJson(Inventory.LotsOfDots)));
        Assert.Contains("Tile, Round 1 x 1 Quarter", Inventory.ToJson(Inventory.LotsOfDots));
        // Lists saved before the names were added.
        Assert.Equal([new DotLot("25269", 4, 20), new DotLot("3070b", 15)],
            Inventory.FromJson("[{\"shapeId\":\"25269\",\"colorCode\":4,\"quantity\":20},{\"shapeId\":\"3070b\",\"colorCode\":15,\"quantity\":null}]"));
        Assert.Equal(1040, Inventory.LotsOfDots.Sum(l => l.Quantity));
        foreach (var bad in new[] { "", "null", "{}", "[null]", "[{\"shapeId\":\"x\",\"colorCode\":4}]", "[{\"shapeId\":\"3070b\",\"colorCode\":4,\"quantity\":-1}]" })
            Assert.Throws<FormatException>(() => Inventory.FromJson(bad));
    }
}

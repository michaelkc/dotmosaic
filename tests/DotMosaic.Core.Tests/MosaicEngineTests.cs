namespace DotMosaic.Core.Tests;

public class MosaicEngineTests
{
    private const int White = 15, Black = 0, Red = 4, Blue = 1;
    private static readonly Board SmallWhite = new(new BasePlate("3867", 16), 1, 1, LegoColors.Get(White));
    private static readonly MatchOptions Exact = new(Detail: 1, Dither: 0);

    private static RgbaImage Photo(int size, Func<int, int, int> color)
    {
        var pixels = new byte[size * size * 4];
        for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var c = LegoColors.Get(color(x, y));
                var i = (y * size + x) * 4;
                (pixels[i], pixels[i + 1], pixels[i + 2], pixels[i + 3]) = (c.R, c.G, c.B, 255);
            }
        return new RgbaImage(size, size, pixels);
    }

    [Fact]
    public async Task Keeps_the_photo_the_right_way_up()
    {
        var photo = Photo(160, (x, y) => y < 80 ? (x < 80 ? Red : Blue) : (x < 80 ? Black : White));
        var dots = new[] { Red, Blue, Black, White }.Select(c => new DotLot("3070b", c)).ToArray();
        var mosaic = await MosaicEngine.BuildAsync(new(SmallWhite, dots, photo) { Options = Exact });

        Assert.Equal(Red, mosaic[0, 0]!.Value.Color.Code);
        Assert.Equal(Blue, mosaic[15, 0]!.Value.Color.Code);
        Assert.Equal(Black, mosaic[0, 15]!.Value.Color.Code);
        Assert.Equal(White, mosaic[15, 15]!.Value.Color.Code);
    }

    [Theory]
    [InlineData("25269", 0)] [InlineData("25269", 1)] [InlineData("25269", 2)] [InlineData("25269", 3)]
    [InlineData("24246", 0)] [InlineData("24246", 1)] [InlineData("24246", 2)] [InlineData("24246", 3)]
    public async Task Turns_a_dot_to_fit_what_is_in_the_photo(string shape, int rotation)
    {
        var drawn = DotShapes.Get(shape);
        // Every stud of the photo shows the same black dot on a white plate, 20 pixels wide.
        var photo = Photo(320, (x, y) => drawn.Covers(rotation, x % 20 + 0.5 - 10, y % 20 + 0.5 - 10) ? Black : White);
        var dots = new DotLot[] { new("3070b", Black), new("25269", Black), new("24246", Black), new("98138", Black), new("3070b", White) };
        var mosaic = await MosaicEngine.BuildAsync(new(SmallWhite, dots, photo) { Options = Exact });

        for (var row = 0; row < 16; row++)
            for (var column = 0; column < 16; column++)
                Assert.Equal(new PlacedDot(drawn, LegoColors.Get(Black), rotation), mosaic[column, row]);
    }

    [Theory]
    [InlineData(0)] [InlineData(1)]
    public async Task Never_uses_more_dots_than_you_own_and_leaves_studs_bare_only_when_out(double dither)
    {
        var photo = Photo(160, (x, y) => (x / 7 + y / 11) % 3 == 0 ? Red : Black);
        DotLot[] dots = [new("3070b", Red, 40), new("25269", Black, 50), new("98138", Blue, 10), new("98138", Blue, 5)];
        var mosaic = await MosaicEngine.BuildAsync(new(SmallWhite, dots, photo) { Options = new(0.5, dither) });

        Assert.All(mosaic.Usage, u => Assert.Equal(u.Lot.Quantity, u.Used));
        Assert.Equal(105, mosaic.DotCount);
        Assert.Equal(256 - 105, mosaic.BareCount);
    }

    [Fact]
    public async Task Counts_on_the_plate_color_showing_through()
    {
        // Mid gray seen from a distance: black round dots on white do it better than solid black or white tiles.
        var c = LinearRgb.FromSrgb(255, 255, 255) * 0.21f;
        var gray = (byte)(255 * (1.055 * Math.Pow(c.R, 1 / 2.4) - 0.055));
        var pixels = Enumerable.Range(0, 64 * 64 * 4).Select(i => i % 4 == 3 ? (byte)255 : gray).ToArray();
        DotLot[] dots = [new("3070b", Black), new("3070b", White), new("98138", Black)];
        var onWhite = await MosaicEngine.BuildAsync(new(SmallWhite, dots, new(64, 64, pixels)) { Options = new(0, 0) });
        Assert.Equal(256, onWhite.Usage.Single(u => u.Lot.ShapeId == "98138").Used);
    }

    [Fact]
    public async Task Refuses_an_empty_dot_list() =>
        await Assert.ThrowsAsync<ArgumentException>(() => MosaicEngine.BuildAsync(new(SmallWhite, [new("3070b", Red, 0)], Photo(8, (_, _) => Red))));
}

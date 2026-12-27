using System.Runtime.InteropServices;
using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;
using System.Text.Json;
using DotMosaic.Core;

namespace DotMosaic.Web;

/// <summary>What the page asks the worker to build. The worker already has the photo.</summary>
public sealed record WorkerRequest(int Columns, int Rows, int Color, IReadOnlyList<DotLot> Dots, PhotoSettings Settings)
{
    public Board Board => new(BasePlate.Standard, Columns, Rows, LegoColors.Get(Color));
}

/// <summary>A finished mosaic in a form that travels well: each cell is an index into Usage times four plus the rotation.</summary>
public sealed record WorkerAnswer(IReadOnlyList<LotUsage> Usage, byte[] Cells)
{
    private const ushort Bare = ushort.MaxValue;

    public static WorkerAnswer From(Mosaic mosaic)
    {
        var index = mosaic.Usage.Select((u, i) => (u.Lot, i)).ToDictionary(x => (x.Lot.ShapeId, x.Lot.ColorCode), x => x.i);
        var cells = new ushort[mosaic.Board.Width * mosaic.Board.Height];
        for (var i = 0; i < cells.Length; i++)
            cells[i] = mosaic[i % mosaic.Board.Width, i / mosaic.Board.Width] is { } dot
                ? (ushort)(index[(dot.Shape.Id, dot.Color.Code)] * 4 + dot.Rotation) : Bare;
        return new(mosaic.Usage, MemoryMarshal.AsBytes(cells.AsSpan()).ToArray());
    }

    public Mosaic ToMosaic(Board board)
    {
        var dots = Usage.Select(u => (Shape: DotShapes.Get(u.Lot.ShapeId), Color: LegoColors.Get(u.Lot.ColorCode))).ToArray();
        var cells = MemoryMarshal.Cast<byte, ushort>(Cells);
        var placed = new PlacedDot?[cells.Length];
        for (var i = 0; i < placed.Length; i++)
            if (cells[i] != Bare) placed[i] = new PlacedDot(dots[cells[i] / 4].Shape, dots[cells[i] / 4].Color, cells[i] % 4);
        return new Mosaic(board, placed, Usage);
    }
}

/// <summary>
/// The side of the app that runs in a web worker, in its own copy of .NET, so that the page never waits for it.
/// js/worker.js calls these methods.
/// </summary>
[SupportedOSPlatform("browser")]
public static partial class MosaicWorker
{
    private static RgbaImage? _photo, _preview;
    private static CancellationTokenSource? _running;

    [JSExport]
    internal static void SetPhoto(int width, int height, byte[] pixels) => _photo = new RgbaImage(width, height, pixels);

    /// <summary>Returns a <see cref="WorkerAnswer"/> as JSON, or null when it was stopped.</summary>
    [JSExport]
    internal static async Task<string?> Build(string json, [JSMarshalAs<JSType.Function<JSType.Number>>] Action<double> onProgress)
    {
        using var run = _running = new CancellationTokenSource();
        try
        {
            var work = JsonSerializer.Deserialize<WorkerRequest>(json)!;
            var request = new MosaicRequest(work.Board, work.Dots, _photo!)
            {
                Crop = work.Settings.Crop, Adjustments = work.Settings.Adjustments, Options = work.Settings.Options,
            };
            var mosaic = await MosaicEngine.BuildAsync(request, async p =>
            {
                onProgress(p);
                await Task.Delay(1, run.Token); // lets a request to stop come in
            }, run.Token);
            _preview = PreviewRenderer.Render(mosaic, Math.Clamp(1200 / Math.Max(mosaic.Board.Width, mosaic.Board.Height), 10, 24));
            return JsonSerializer.Serialize(WorkerAnswer.From(mosaic));
        }
        catch (OperationCanceledException) { return null; }
        finally { if (_running == run) _running = null; }
    }

    [JSExport]
    internal static void Stop() => _running?.Cancel();

    [JSExport]
    internal static int PreviewWidth() => _preview!.Width;

    [JSExport]
    internal static byte[] PreviewPixels() => _preview!.Pixels;
}

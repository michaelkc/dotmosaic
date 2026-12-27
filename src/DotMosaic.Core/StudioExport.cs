using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.Json;

namespace DotMosaic.Core;

/// <summary>Writes the mosaic as a model for BrickLink Studio.</summary>
public static class StudioExport
{
    /// <summary>
    /// The model in LDraw text. It lies flat and faces up, with the top of the picture away from you.
    /// The plates are the first building step and every row of dots is one more.
    /// </summary>
    public static string ToLDraw(Mosaic mosaic, string name)
    {
        var title = string.Concat(name.Select(c => char.IsControl(c) ? ' ' : c)).Trim();
        if (title.Length == 0) title = "Dot mosaic";
        var board = mosaic.Board;
        var text = new StringBuilder();
        Line($"0 {title}");
        Line($"0 Name: {title}.ldr");
        Line("0 Author: Dot mosaic maker");

        // LDraw: 20 units per stud, 8 per plate height, y points down. The top of the plates is y = 0.
        double left = -board.Width * 10, back = -board.Height * 10, plate = board.Plate.Studs * 20;
        for (var row = 0; row < board.Rows; row++)
            for (var column = 0; column < board.Columns; column++)
                Part(board.Color, left + (column + 0.5) * plate, 0, back + (row + 0.5) * plate, 0, board.Plate.Id);
        Line("0 STEP");

        for (var row = 0; row < board.Height; row++)
        {
            var any = false;
            for (var column = 0; column < board.Width; column++)
            {
                if (mosaic[column, row] is not { } dot) continue;
                Part(dot.Color, left + column * 20 + 10, dot.Shape.OriginY, back + row * 20 + 10, dot.Rotation, dot.Shape.Id);
                any = true;
            }
            if (any) Line("0 STEP");
        }
        return text.ToString();

        void Line(string line) => text.Append(line).Append("\r\n");
        void Part(LegoColor color, double x, double y, double z, int rotation, string part)
        {
            var (c, s) = DotShape.QuarterTurn(rotation);
            Line(string.Create(CultureInfo.InvariantCulture, $"1 {color.ExportCode} {x} {y} {z} {c} 0 {s} 0 1 0 {-s} 0 {c} {part}.dat"));
        }
    }

    /// <summary>
    /// A Studio .io file: a zip with the LDraw model, a thumbnail and the small info file that Studio keeps beside them.
    /// Studio's own extra copies of the model are left out, because their format is not documented.
    /// </summary>
    public static byte[] ToStudioFile(Mosaic mosaic, string name)
    {
        var parts = mosaic.DotCount + mosaic.Board.Columns * mosaic.Board.Rows;
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            Add("model.ldr", Encoding.UTF8.GetBytes(ToLDraw(mosaic, name)));
            Add(".info", JsonSerializer.SerializeToUtf8Bytes(new Dictionary<string, object> { ["version"] = "2.2.1_1", ["total_parts"] = parts }));
            Add("thumbnail.png", Png.Encode(PreviewRenderer.Render(mosaic, Math.Max(2, 384 / Math.Max(mosaic.Board.Width, mosaic.Board.Height)))));
            Add("errorPartList.err", "[]"u8.ToArray());

            void Add(string entry, byte[] data)
            {
                using var stream = zip.CreateEntry(entry, CompressionLevel.Optimal).Open();
                stream.Write(data);
            }
        }
        return buffer.ToArray();
    }
}

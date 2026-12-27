namespace DotMosaic.Core;

/// <summary>How the photo is turned into dots.</summary>
/// <param name="Detail">0 to 1. Higher values turn part-covering dots so that they follow edges inside a stud.</param>
/// <param name="Dither">0 to 1. Higher values mix neighbouring colors to imitate shades you do not own.</param>
public sealed record MatchOptions(double Detail = 0.5, double Dither = 0.35);

public sealed record MosaicRequest(Board Board, IReadOnlyList<DotLot> Dots, RgbaImage Photo)
{
    public Crop Crop { get; init; } = new();
    public Adjustments Adjustments { get; init; } = new();
    public MatchOptions Options { get; init; } = new();
}

/// <summary>A dot on the board. Rotation counts quarter turns.</summary>
public readonly record struct PlacedDot(DotShape Shape, LegoColor Color, int Rotation);

public sealed record LotUsage(DotLot Lot, int Used);

/// <summary>The finished design. A cell is null when there were not enough dots, so that the bare plate shows.</summary>
public sealed class Mosaic(Board board, PlacedDot?[] cells, IReadOnlyList<LotUsage> usage)
{
    public Board Board { get; } = board;
    public IReadOnlyList<LotUsage> Usage { get; } = usage;
    public PlacedDot? this[int column, int row] => cells[row * Board.Width + column];
    public int DotCount { get; } = cells.Count(c => c is not null);
    public int BareCount { get; } = cells.Count(c => c is null);
}

/// <summary>Chooses a dot, a color and a rotation for every stud, using only the dots you own.</summary>
public static class MosaicEngine
{
    public const int MaxStudsPerSide = 144;
    private const int N = 8; // photo samples along each side of a stud
    private const float BarePenalty = 100; // far above any color error, so studs stay bare only when dots run out

    public static async Task<Mosaic> BuildAsync(MosaicRequest request, Func<double, Task>? onProgress = null, CancellationToken cancel = default)
    {
        var board = request.Board;
        int width = board.Width, height = board.Height, cells = width * height;
        if (width is < 1 or > MaxStudsPerSide || height is < 1 or > MaxStudsPerSide)
            throw new ArgumentException($"The board can be at most {MaxStudsPerSide} studs on each side.");
        // The same dot listed twice is one lot; no quantity on either means unlimited.
        var lots = request.Dots.GroupBy(d => (d.ShapeId, d.ColorCode))
            .Select(g => new DotLot(g.Key.ShapeId, g.Key.ColorCode, g.Any(d => d.Quantity is null) ? null : g.Sum(d => Math.Max(0, d.Quantity!.Value))))
            .Where(d => d.Quantity is null or > 0)
            // Where two dots look the same from above, the first wins: flat tiles go before slopes and plates.
            .OrderBy(d => DotShapes.Get(d.ShapeId).Kind).ToList();
        if (lots.Count == 0) throw new ArgumentException("Choose at least one dot first.");

        var turns = lots.Select(l => DotShapes.Get(l.ShapeId)).Distinct()
            .SelectMany(s => Enumerable.Range(0, s.Rotations).Select(r => new Turn(s, r))).ToArray();
        var kinds = lots.Select(l => new Kind(l, board.Color, turns)).ToArray();

        var samples = PhotoSampler.Sample(request.Photo, request.Crop, request.Adjustments, width * N, height * N);
        var detail = (float)Math.Clamp(request.Options.Detail, 0, 1);
        var dither = (float)Math.Clamp(request.Options.Dither, 0, 1);

        var columns = lots.Count + 1; // the last one is the bare plate
        var cost = new float[cells * columns];
        var rotation = new byte[cells * columns];
        var carried = new LinearRgb[cells];
        var plate = Oklab.FromLinear(board.Color.Linear);
        var stud = new StudSamples(turns.Length);

        for (var row = 0; row < height; row++)
        {
            for (var column = 0; column < width; column++)
            {
                var cell = row * width + column;
                stud.Load(samples, width * N, column, row, turns);
                var wanted = dither > 0 ? (stud.Mean + carried[cell] * dither).Clamp() : stud.Mean;
                stud.Shift(Oklab.FromLinear(wanted) - Oklab.FromLinear(stud.Mean));
                var target = Oklab.FromLinear(wanted);

                var best = 0;
                for (var k = 0; k < kinds.Length; k++)
                {
                    var kind = kinds[k];
                    var pattern = float.PositiveInfinity;
                    foreach (var t in kind.Turns)
                    {
                        var e = stud.PatternError(t, turns[t].Weight, kind.DotLab, plate);
                        if (e < pattern) { pattern = e; rotation[cell * columns + k] = (byte)turns[t].Rotation; }
                    }
                    var c = (kind.SeenLab - target).LengthSquared + detail * pattern;
                    cost[cell * columns + k] = c;
                    if (c < cost[cell * columns + best]) best = k;
                }
                cost[cell * columns + lots.Count] = BarePenalty + (plate - target).LengthSquared;
                if (dither > 0) Spread(carried, wanted - kinds[best].Seen, column, row, width, height);
            }
            if (onProgress is not null && row % 8 == 7) await onProgress(0.5 * (row + 1) / height);
            cancel.ThrowIfCancellationRequested();
        }

        var capacity = lots.Select(l => Math.Min(l.Quantity ?? cells, cells)).Append(cells).ToArray();
        var assigned = await new StockAssigner(cost, capacity)
            .SolveAsync(onProgress is null ? null : p => onProgress(0.5 + 0.5 * p), cancel);

        var placed = new PlacedDot?[cells];
        var used = new int[columns];
        for (var cell = 0; cell < cells; cell++)
        {
            var k = assigned[cell];
            used[k]++;
            if (k < lots.Count) placed[cell] = new PlacedDot(kinds[k].Shape, kinds[k].Color, rotation[cell * columns + k]);
        }
        return new Mosaic(board, placed, lots.Select((l, i) => new LotUsage(l, used[i])).ToList());
    }

    /// <summary>Floyd-Steinberg: hands the color error of one stud on to the neighbours that come later.</summary>
    private static void Spread(LinearRgb[] carried, LinearRgb error, int column, int row, int width, int height)
    {
        void Add(int c, int r, float share)
        {
            if (c >= 0 && c < width && r < height) carried[r * width + c] += error * share;
        }
        Add(column + 1, row, 7 / 16f);
        Add(column - 1, row + 1, 3 / 16f);
        Add(column, row + 1, 5 / 16f);
        Add(column + 1, row + 1, 1 / 16f);
    }

    /// <summary>A shape at one rotation, with how much of each photo sample it covers.</summary>
    private sealed class Turn
    {
        public Turn(DotShape shape, int rotation)
        {
            const int fine = 8;
            (Shape, Rotation) = (shape, rotation);
            for (var y = 0; y < N * fine; y++)
                for (var x = 0; x < N * fine; x++)
                    if (shape.Covers(rotation, (x + 0.5) * 20 / (N * fine) - 10, (y + 0.5) * 20 / (N * fine) - 10))
                        Mask[y / fine * N + x / fine] += 1f / (fine * fine);
            Weight = Mask.Sum() / (N * N);
        }

        public DotShape Shape { get; }
        public int Rotation { get; }
        public float[] Mask { get; } = new float[N * N];
        /// <summary>The share of the stud that is covered.</summary>
        public float Weight { get; }
    }

    /// <summary>A lot with the color it gives from a distance, where the dot and the plate around it blend.</summary>
    private sealed class Kind
    {
        public Kind(DotLot lot, LegoColor plate, Turn[] turns)
        {
            Shape = DotShapes.Get(lot.ShapeId);
            Color = LegoColors.Get(lot.ColorCode);
            Turns = Enumerable.Range(0, turns.Length).Where(i => turns[i].Shape == Shape).ToArray();
            var covered = turns[Turns[0]].Weight;
            var dot = Color.On(plate);
            DotLab = Oklab.FromLinear(dot);
            Seen = dot * covered + plate.Linear * (1 - covered);
            SeenLab = Oklab.FromLinear(Seen);
        }

        public DotShape Shape { get; }
        public LegoColor Color { get; }
        public int[] Turns { get; }
        /// <summary>The dot itself, with the plate shining through if it is transparent.</summary>
        public Oklab DotLab { get; }
        public LinearRgb Seen { get; }
        public Oklab SeenLab { get; }
    }

    /// <summary>
    /// The photo under one stud, summed so that the error of any two-color pattern takes a few multiplications
    /// instead of a pass over all samples. All sums are averages over the stud.
    /// </summary>
    private sealed class StudSamples(int turns)
    {
        private readonly Oklab[] _covered = new Oklab[turns];
        private readonly float[] _weights = new float[turns];
        private Oklab _all;
        private float _squares;

        public LinearRgb Mean { get; private set; }

        public void Load(LinearRgb[] samples, int stride, int column, int row, Turn[] masks)
        {
            Mean = default;
            _all = default;
            _squares = 0;
            Array.Clear(_covered);
            const float share = 1f / (N * N);
            for (var y = 0; y < N; y++)
            {
                for (var x = 0; x < N; x++)
                {
                    var sample = samples[(row * N + y) * stride + column * N + x];
                    var lab = Oklab.FromLinear(sample);
                    Mean += sample * share;
                    _all += lab * share;
                    _squares += lab.LengthSquared * share;
                    for (var t = 0; t < masks.Length; t++)
                    {
                        var m = masks[t].Mask[y * N + x];
                        if (m > 0) _covered[t] += lab * (m * share);
                    }
                }
            }
            for (var t = 0; t < masks.Length; t++) _weights[t] = masks[t].Weight;
        }

        /// <summary>Adds the same amount to every sample.</summary>
        public void Shift(Oklab by)
        {
            _squares += 2 * Oklab.Dot(by, _all) + by.LengthSquared;
            _all += by;
            for (var t = 0; t < _covered.Length; t++) _covered[t] += by * _weights[t];
        }

        /// <summary>Mean squared difference between the photo and a dot on the plate, sample by sample.</summary>
        public float PatternError(int turn, float weight, Oklab dot, Oklab plate) =>
            _squares - 2 * (Oklab.Dot(dot, _covered[turn]) + Oklab.Dot(plate, _all - _covered[turn]))
            + weight * dot.LengthSquared + (1 - weight) * plate.LengthSquared;
    }
}

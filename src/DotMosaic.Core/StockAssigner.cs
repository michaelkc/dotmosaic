using System.Diagnostics;

namespace DotMosaic.Core;

/// <summary>
/// Gives every cell one lot so that the summed cost is the lowest possible while no lot is used more often than its capacity.
/// Every cell starts with its cheapest lot. Lots used too often then hand over cells along the cheapest chain of swaps
/// that ends in a lot with room (successive shortest paths for the transportation problem).
/// </summary>
internal sealed class StockAssigner
{
    private readonly float[] _cost;
    private readonly int[] _capacity;
    private readonly int _lots, _cells;
    private readonly int[] _assigned, _slot;
    private readonly List<int>[] _members;
    // For each pair of lots: the cheapest cell to move from one to the other, and what that move adds to the total.
    private readonly float[] _moveCost;
    private readonly int[] _moveCell;

    /// <param name="cost">Cost of each lot for each cell, as cost[cell * lots + lot].</param>
    /// <param name="capacity">Most uses of each lot. At least one lot must have room for every cell.</param>
    public StockAssigner(float[] cost, int[] capacity)
    {
        _cost = cost;
        _capacity = capacity;
        _lots = capacity.Length;
        _cells = cost.Length / _lots;
        if (capacity.Sum(c => (long)c) < _cells) throw new ArgumentException("There is not enough capacity for every cell.", nameof(capacity));
        _assigned = new int[_cells];
        _slot = new int[_cells];
        _members = Enumerable.Range(0, _lots).Select(_ => new List<int>()).ToArray();
        _moveCost = new float[_lots * _lots];
        _moveCell = new int[_lots * _lots];
    }

    public async Task<int[]> SolveAsync(Func<double, Task>? onProgress = null, CancellationToken cancel = default)
    {
        for (var cell = 0; cell < _cells; cell++)
        {
            var best = 0;
            for (var lot = 1; lot < _lots; lot++)
                if (_cost[cell * _lots + lot] < _cost[cell * _lots + best]) best = lot;
            Insert(cell, best);
        }

        var excess = Enumerable.Range(0, _lots).Sum(l => Math.Max(0, _members[l].Count - _capacity[l]));
        if (excess == 0) return _assigned;
        for (var lot = 0; lot < _lots; lot++) RescanMoves(lot, onlyCell: -1);

        var clock = Stopwatch.StartNew();
        for (var done = 0; done < excess; done++)
        {
            MoveOneAlongCheapestChain();
            if (clock.ElapsedMilliseconds < 80) continue;
            cancel.ThrowIfCancellationRequested();
            if (onProgress is not null) await onProgress((double)done / excess);
            clock.Restart();
        }
        return _assigned;
    }

    private void MoveOneAlongCheapestChain()
    {
        var distance = new float[_lots];
        var from = new int[_lots];
        var queued = new bool[_lots];
        var queue = new Queue<int>();
        for (var lot = 0; lot < _lots; lot++)
        {
            from[lot] = -1;
            if (_members[lot].Count > _capacity[lot]) { queue.Enqueue(lot); queued[lot] = true; }
            else distance[lot] = float.PositiveInfinity;
        }

        while (queue.TryDequeue(out var a))
        {
            queued[a] = false;
            var row = a * _lots;
            for (var b = 0; b < _lots; b++)
            {
                // The small margin keeps rounding from turning a zero-cost loop into an endless one.
                var d = distance[a] + _moveCost[row + b];
                if (!(d < distance[b] - 1e-6f) || OnChain(a, b)) continue;
                distance[b] = d;
                from[b] = a;
                if (!queued[b]) { queue.Enqueue(b); queued[b] = true; }
            }
        }

        var end = -1;
        for (var lot = 0; lot < _lots; lot++)
            if (_members[lot].Count < _capacity[lot] && (end < 0 || distance[lot] < distance[end])) end = lot;

        var moves = new List<(int Cell, int From, int To)>();
        for (var b = end; from[b] >= 0; b = from[b]) moves.Add((_moveCell[from[b] * _lots + b], from[b], b));
        foreach (var (cell, a, _) in moves) Remove(cell, a);
        foreach (var (cell, _, b) in moves) Insert(cell, b);
        foreach (var (cell, a, _) in moves) RescanMoves(a, cell);
        foreach (var (cell, _, b) in moves) OfferMoves(cell, b);

        bool OnChain(int start, int target)
        {
            for (var n = start; n >= 0; n = from[n]) if (n == target) return true;
            return false;
        }
    }

    private void Insert(int cell, int lot)
    {
        _assigned[cell] = lot;
        _slot[cell] = _members[lot].Count;
        _members[lot].Add(cell);
    }

    private void Remove(int cell, int lot)
    {
        var list = _members[lot];
        var last = list[^1];
        list[_slot[cell]] = last;
        _slot[last] = _slot[cell];
        list.RemoveAt(list.Count - 1);
    }

    /// <summary>Finds the cheapest moves out of a lot again: all of them, or only those that used a cell that has left.</summary>
    private void RescanMoves(int lot, int onlyCell)
    {
        for (var b = 0; b < _lots; b++)
        {
            var i = lot * _lots + b;
            if (onlyCell >= 0 && _moveCell[i] != onlyCell) continue;
            _moveCost[i] = float.PositiveInfinity;
            _moveCell[i] = -1;
            if (b == lot) continue;
            foreach (var cell in _members[lot]) Offer(cell, lot, b);
        }
    }

    private void OfferMoves(int cell, int lot)
    {
        for (var b = 0; b < _lots; b++) if (b != lot) Offer(cell, lot, b);
    }

    private void Offer(int cell, int lot, int target)
    {
        var d = _cost[cell * _lots + target] - _cost[cell * _lots + lot];
        var i = lot * _lots + target;
        if (d < _moveCost[i]) (_moveCost[i], _moveCell[i]) = (d, cell);
    }
}

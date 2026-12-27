namespace DotMosaic.Core.Tests;

public class StockAssignerTests
{
    [Fact]
    public async Task Finds_the_lowest_total_cost_that_the_stock_allows()
    {
        var random = new Random(1);
        for (var round = 0; round < 300; round++)
        {
            int cells = random.Next(1, 7), lots = random.Next(2, 5);
            var cost = Enumerable.Range(0, cells * lots).Select(_ => random.Next(0, 20) / 4f).ToArray();
            var capacity = Enumerable.Range(0, lots).Select(_ => random.Next(0, 4)).ToArray();
            capacity[^1] = cells;

            var result = await new StockAssigner(cost, capacity).SolveAsync();

            for (var lot = 0; lot < lots; lot++) Assert.True(result.Count(l => l == lot) <= capacity[lot]);
            Assert.Equal(Cheapest(cost, capacity, 0), result.Select((lot, cell) => cost[cell * lots + lot]).Sum(), 3);
        }
    }

    private static float Cheapest(float[] cost, int[] left, int cell)
    {
        if (cell * left.Length == cost.Length) return 0;
        var best = float.PositiveInfinity;
        for (var lot = 0; lot < left.Length; lot++)
        {
            if (left[lot] == 0) continue;
            left[lot]--;
            best = Math.Min(best, cost[cell * left.Length + lot] + Cheapest(cost, left, cell + 1));
            left[lot]++;
        }
        return best;
    }
}

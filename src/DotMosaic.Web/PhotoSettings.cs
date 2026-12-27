using DotMosaic.Core;

namespace DotMosaic.Web;

public sealed record PhotoSettings
{
    public Crop Crop { get; init; } = new();
    public Adjustments Adjustments { get; init; } = new();
    public MatchOptions Options { get; init; } = new();
}

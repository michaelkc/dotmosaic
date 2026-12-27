using DotMosaic.Core;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace DotMosaic.Web;

/// <summary>The few things only the browser can do: decode photos, draw on a canvas, save files and remember settings.</summary>
public sealed class BrowserBridge(IJSRuntime js) : IAsyncDisposable
{
    private IJSObjectReference? _module;

    public sealed record Photo(string Url, RgbaImage Image);
    private sealed record Decoded(string Url, int Width, int Height);

    private async ValueTask<IJSObjectReference> Module() =>
        _module ??= await js.InvokeAsync<IJSObjectReference>("import", "./js/browser.js");

    /// <summary>Decodes the first image in a file input, or a pasted or dropped one that is waiting. Null when there is none.</summary>
    public async Task<Photo?> TakePhotoAsync(ElementReference input)
    {
        var module = await Module();
        if (await module.InvokeAsync<Decoded?>("decodePhoto", input) is not { } photo) return null;
        var pixels = await module.InvokeAsync<byte[]>("takePixels");
        return new Photo(photo.Url, new RgbaImage(photo.Width, photo.Height, pixels));
    }

    public async Task WatchPasteAndDropAsync(ElementReference input) => await (await Module()).InvokeVoidAsync("watchPasteAndDrop", input);

    public async Task DrawAsync(ElementReference canvas, RgbaImage image) =>
        await (await Module()).InvokeVoidAsync("draw", canvas, image.Width, image.Height, image.Pixels);

    public async Task<double[]> StartDragAsync(ElementReference element, long pointerId) =>
        await (await Module()).InvokeAsync<double[]>("startDrag", element, pointerId);

    public async Task SaveFileAsync(string name, byte[] data) => await (await Module()).InvokeVoidAsync("saveFile", name, data);

    public async Task<string?> LoadAsync(string key) => await (await Module()).InvokeAsync<string?>("load", key);
    public async Task StoreAsync(string key, string value) => await (await Module()).InvokeVoidAsync("store", key, value);

    public async ValueTask DisposeAsync()
    {
        if (_module is not null) await _module.DisposeAsync();
    }
}

using System.Text.Json;
using DotMosaic.Core;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace DotMosaic.Web;

/// <summary>The few things only the browser can do: decode photos, run the engine in a worker, draw on a canvas, save files and remember settings.</summary>
public sealed class BrowserBridge(IJSRuntime js) : IAsyncDisposable
{
    private IJSObjectReference? _module;

    /// <summary>A photo to show on the page. The worker holds its pixels.</summary>
    public sealed record Photo(string Url, int Width, int Height);

    private async ValueTask<IJSObjectReference> Module() =>
        _module ??= await js.InvokeAsync<IJSObjectReference>("import", "./js/browser.js");

    /// <summary>Decodes the first image in a file input, or a pasted or dropped one that is waiting. Null when there is none.</summary>
    public async Task<Photo?> TakePhotoAsync(ElementReference input) => await (await Module()).InvokeAsync<Photo?>("decodePhoto", input);

    /// <summary>Builds a mosaic of the last photo in the worker, so that the page stays free.</summary>
    public async Task<Mosaic> BuildAsync(WorkerRequest request, Action<double> onProgress, CancellationToken cancel)
    {
        var module = await Module();
        cancel.ThrowIfCancellationRequested();
        using var page = DotNetObjectReference.Create(new ProgressListener(onProgress));
        await using var stop = cancel.Register(() => _ = module.InvokeVoidAsync("stop").AsTask());
        var answer = await module.InvokeAsync<string?>("build", CancellationToken.None, JsonSerializer.Serialize(request), page);
        cancel.ThrowIfCancellationRequested();
        return answer is null ? throw new OperationCanceledException() : JsonSerializer.Deserialize<WorkerAnswer>(answer)!.ToMosaic(request.Board);
    }

    private sealed class ProgressListener(Action<double> onProgress)
    {
        [JSInvokable]
        public void OnProgress(double progress) => onProgress(progress);
    }

    public async Task WatchPasteAndDropAsync(ElementReference input) => await (await Module()).InvokeVoidAsync("watchPasteAndDrop", input);

    /// <summary>Draws the picture of the mosaic that was built last.</summary>
    public async Task DrawPreviewAsync(ElementReference canvas) => await (await Module()).InvokeVoidAsync("drawPreview", canvas);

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

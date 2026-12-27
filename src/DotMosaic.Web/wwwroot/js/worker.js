// Runs the mosaic engine away from the page. The name of this worker is the address of the .NET runtime to load.
self.dotnetSidecar = true; // without this, .NET sees the onmessage below, takes this for one of its own threads and waits forever

const ready = (async () => {
  const { dotnet } = await import(self.name);
  const runtime = await dotnet.create();
  const exports = await runtime.getAssemblyExports("DotMosaic.Web.dll");
  return exports.DotMosaic.Web.MosaicWorker;
})();

// Messages are handled in the order they were sent, also while .NET is still loading.
self.onmessage = async ({ data }) => {
  try {
    const engine = await ready;
    if (data.type === "photo") engine.SetPhoto(data.width, data.height, data.pixels);
    if (data.type === "stop") engine.Stop();
    if (data.type === "build") {
      const answer = await engine.Build(data.request, progress => self.postMessage({ id: data.id, progress }));
      if (answer === null) return self.postMessage({ id: data.id, answer });
      const pixels = engine.PreviewPixels();
      self.postMessage({ id: data.id, answer, width: engine.PreviewWidth(), pixels }, [pixels.buffer]);
    }
  } catch (error) {
    self.postMessage({ id: data.id, error: String(error) });
  }
};

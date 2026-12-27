const maxSide = 2000; // plenty for 144 studs at 8 samples each
let photoUrl = null;

// The import map of the page knows the real file name of the .NET runtime. Workers have no import map, so it is passed on.
const worker = new Worker(new URL("./worker.js", import.meta.url), {
  type: "module",
  name: import.meta.resolve(new URL("_framework/dotnet.js", document.baseURI).href),
});
const builds = new Map();
let lastBuild = 0;
let preview = null;

worker.onmessage = ({ data }) => {
  const build = builds.get(data.id);
  if (!build) return;
  if (data.progress !== undefined) return void build.page.invokeMethodAsync("OnProgress", data.progress);
  builds.delete(data.id);
  if (data.error) return build.reject(new Error(data.error));
  if (data.pixels) preview = data;
  build.resolve(data.answer);
};
worker.onerror = event => {
  for (const build of builds.values()) build.reject(new Error(event.message ?? "The worker could not start."));
  builds.clear();
};

// Resolves to the answer of the worker, or to null when the build was stopped.
export function build(request, page) {
  const id = ++lastBuild;
  return new Promise((resolve, reject) => {
    builds.set(id, { resolve, reject, page });
    worker.postMessage({ type: "build", id, request });
  });
}

export function stop() {
  worker.postMessage({ type: "stop" });
}

export async function decodePhoto(input) {
  const file = input.files[0];
  if (!file) return null;
  let bitmap;
  try {
    bitmap = await createImageBitmap(file); // applies the photo's own rotation
  } finally {
    input.value = ""; // lets the same file be chosen again
  }
  const scale = Math.min(1, maxSide / Math.max(bitmap.width, bitmap.height));
  const canvas = document.createElement("canvas");
  canvas.width = Math.max(1, Math.round(bitmap.width * scale));
  canvas.height = Math.max(1, Math.round(bitmap.height * scale));
  const context = canvas.getContext("2d", { willReadFrequently: true });
  context.imageSmoothingQuality = "high";
  context.drawImage(bitmap, 0, 0, canvas.width, canvas.height);
  bitmap.close();
  const pixels = new Uint8Array(context.getImageData(0, 0, canvas.width, canvas.height).data.buffer);
  worker.postMessage({ type: "photo", width: canvas.width, height: canvas.height, pixels }, [pixels.buffer]);
  if (photoUrl) URL.revokeObjectURL(photoUrl);
  photoUrl = URL.createObjectURL(file);
  return { url: photoUrl, width: canvas.width, height: canvas.height };
}

// Hands pasted and dropped images to the file input, so there is one way in.
export function watchPasteAndDrop(input) {
  const accept = (event, data) => {
    const file = [...(data?.files ?? [])].find(f => f.type.startsWith("image/"));
    if (!file) return;
    event.preventDefault();
    if (input.disabled) return;
    const transfer = new DataTransfer();
    transfer.items.add(file);
    input.files = transfer.files;
    input.dispatchEvent(new Event("change", { bubbles: true }));
  };
  document.addEventListener("paste", e => accept(e, e.clipboardData));
  document.addEventListener("dragover", e => { if (e.dataTransfer?.types.includes("Files")) e.preventDefault(); });
  document.addEventListener("drop", e => { e.preventDefault(); accept(e, e.dataTransfer); });
}

// Draws the picture that came with the last answer.
export function drawPreview(canvas) {
  const image = new ImageData(new Uint8ClampedArray(preview.pixels.buffer), preview.width);
  canvas.width = image.width;
  canvas.height = image.height;
  canvas.getContext("2d").putImageData(image, 0, 0);
}

export function startDrag(element, pointerId) {
  element.setPointerCapture(pointerId);
  return [element.clientWidth, element.clientHeight];
}

export function saveFile(name, data) {
  const link = document.createElement("a");
  link.href = URL.createObjectURL(new Blob([data], { type: "application/octet-stream" }));
  link.download = name;
  link.click();
  setTimeout(() => URL.revokeObjectURL(link.href), 60000);
}

// Storage can be switched off in the browser; the app then just forgets between visits.
export function load(key) {
  try { return localStorage.getItem(key); } catch { return null; }
}
export function store(key, value) {
  try { localStorage.setItem(key, value); } catch { }
}

const maxSide = 2000; // plenty for 144 studs at 8 samples each
let pixels = null;
let photoUrl = null;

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
  pixels = new Uint8Array(context.getImageData(0, 0, canvas.width, canvas.height).data.buffer);
  if (photoUrl) URL.revokeObjectURL(photoUrl);
  photoUrl = URL.createObjectURL(file);
  return { url: photoUrl, width: canvas.width, height: canvas.height };
}

export function takePixels() {
  const taken = pixels;
  pixels = null;
  return taken;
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

export function draw(canvas, width, height, rgba) {
  canvas.width = width;
  canvas.height = height;
  const data = new Uint8ClampedArray(rgba.buffer, rgba.byteOffset, rgba.byteLength);
  canvas.getContext("2d").putImageData(new ImageData(data, width, height), 0, 0);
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

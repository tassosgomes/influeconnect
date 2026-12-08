import { minimumSide, type PhotoDimensions } from "./photo-crop.mts";

export const formats = ["image/jpeg", "image/png", "image/webp"].join(",");
export type SelectedPhoto = PhotoDimensions & { url: string; file: File };

export async function preparePhoto(file: File): Promise<SelectedPhoto> {
  if (!formats.split(",").includes(file.type) || file.size === 0) {
    throw new Error("Escolha uma foto JPG, PNG ou WebP válida.");
  }

  if (file.size > 5 * 1024 * 1024) throw new Error("A foto precisa ter até 5 MB.");

  const url = URL.createObjectURL(file);
  const image = new Image();
  image.src = url;
  try {
    await image.decode();
  } catch {
    URL.revokeObjectURL(url);
    throw new Error("Escolha uma foto JPG, PNG ou WebP válida.");
  }

  const width = image.naturalWidth;
  const height = image.naturalHeight;
  if (Math.min(width, height) < minimumSide || width * height > 50_000_000) {
    URL.revokeObjectURL(url);
    throw new Error(Math.min(width, height) < minimumSide
      ? "A foto precisa ter pelo menos 400 × 400 pixels."
      : "A foto precisa ter até 50 megapixels.");
  }

  return { file, url, width, height };
}

export function uploadPhoto(
  file: File, url: string, headers: Record<string, string>, onProgress: (percent: number) => void,
): Promise<boolean> {
  return new Promise((resolve) => {
    const request = new XMLHttpRequest();
    request.upload.onprogress = (event) => {
      if (event.lengthComputable) onProgress(Math.floor(event.loaded / event.total * 100));
    };
    request.onload = () => resolve(request.status >= 200 && request.status < 300);
    request.onerror = request.onabort = request.ontimeout = () => resolve(false);
    request.open("PUT", url);
    request.timeout = 120_000;
    for (const [key, value] of Object.entries(headers)) {
      if (key.toLowerCase() !== "content-length") request.setRequestHeader(key, value);
    }
    request.send(file);
  });
}

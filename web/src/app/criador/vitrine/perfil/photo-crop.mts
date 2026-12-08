export type PhotoDimensions = { width: number; height: number };
export type PhotoCrop = { x: number; y: number; size: number };

export const minimumSide = 400;

const clamp = (value: number, low: number, high: number) => Math.min(high, Math.max(low, Math.round(value)));

export function fitCrop(image: PhotoDimensions, crop: PhotoCrop): PhotoCrop {
  const size = clamp(crop.size, minimumSide, Math.min(image.width, image.height));
  return {
    x: clamp(crop.x, 0, image.width - size),
    y: clamp(crop.y, 0, image.height - size),
    size,
  };
}

export function initialCrop(image: PhotoDimensions): PhotoCrop {
  const size = Math.min(image.width, image.height);
  return fitCrop(image, { x: (image.width - size) / 2, y: (image.height - size) / 2, size });
}

export function zoomCrop(image: PhotoDimensions, crop: PhotoCrop, change: number): PhotoCrop {
  const size = clamp(crop.size + change, minimumSide, Math.min(image.width, image.height));
  const shift = (crop.size - size) / 2;
  return fitCrop(image, { x: crop.x + shift, y: crop.y + shift, size });
}

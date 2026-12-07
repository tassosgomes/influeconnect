import assert from "node:assert/strict";
import { test } from "node:test";
import { fitCrop, initialCrop, zoomCrop } from "./photo-crop.mts";

const portrait = { width: 800, height: 1200 };

test("centers the initial square using oriented image dimensions", () => {
  assert.deepEqual(initialCrop(portrait), { x: 0, y: 200, size: 800 });
});

test("keeps a dragged and zoomed square inside the image", () => {
  assert.deepEqual(fitCrop(portrait, { x: -20, y: 1200, size: 500 }), { x: 0, y: 700, size: 500 });
  assert.deepEqual(zoomCrop(portrait, initialCrop(portrait), -600), { x: 200, y: 400, size: 400 });
});

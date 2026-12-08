import { properties } from "./grapheme-properties.mts";

const Break = {
  CR: 1, LF: 2, Control: 3, Extend: 4, ZWJ: 5, RegionalIndicator: 6, Prepend: 7,
  SpacingMark: 8, L: 9, V: 10, T: 11, LV: 12, LVT: 13,
};

const breakMask = 15;
const indicMask = 48;
const indicConsonant = 16;
const indicExtend = 32;
const indicLinker = 48;
const extendedPictographic = 64;

// UAX #29 extended grapheme boundaries, pinned to the same Unicode data as the API.
export function countGraphemes(text: string): number {
  let count = 0;
  let previous = Break.Control;
  let oddRegionalRun = false;
  let pictographPrefix = false;
  let afterEmojiJoiner = false;
  let indicSequence = 0;

  for (const character of text) {
    const flags = readProperties(character.codePointAt(0)!);
    const current = flags & breakMask;
    const indic = flags & indicMask;
    const pictograph = (flags & extendedPictographic) !== 0;
    const joinsPrevious = (indicSequence === indicLinker && indic === indicConsonant) ||
      (afterEmojiJoiner && pictograph) || (oddRegionalRun && current === Break.RegionalIndicator);

    if (hasBoundary(previous, current, joinsPrevious)) count++;

    if (indic === indicConsonant) indicSequence = indicConsonant;
    else if (indic === indicLinker && indicSequence !== 0) indicSequence = indicLinker;
    else if (indic !== indicExtend) indicSequence = 0;
    afterEmojiJoiner = pictographPrefix && current === Break.ZWJ;
    pictographPrefix = pictograph || (pictographPrefix && current === Break.Extend);
    oddRegionalRun = current === Break.RegionalIndicator && !oddRegionalRun;
    previous = current;
  }

  return count;
}

function hasBoundary(previous: number, current: number, joinsPrevious: boolean): boolean {
  // Rule order matters, especially controls before combining marks.
  if (previous === Break.CR && current === Break.LF) return false;
  if (isControl(previous) || isControl(current)) return true;
  if (previous === Break.L && [Break.L, Break.V, Break.LV, Break.LVT].includes(current)) return false;
  if ((previous === Break.LV || previous === Break.V) && (current === Break.V || current === Break.T)) return false;
  if ((previous === Break.LVT || previous === Break.T) && current === Break.T) return false;
  if (current === Break.Extend || current === Break.ZWJ || current === Break.SpacingMark || previous === Break.Prepend) return false;
  return !joinsPrevious;
}

function isControl(value: number) {
  return value === Break.CR || value === Break.LF || value === Break.Control;
}

function readProperties(codePoint: number): number {
  if (codePoint >= 0xac00 && codePoint <= 0xd7a3) {
    return (codePoint - 0xac00) % 28 === 0 ? Break.LV : Break.LVT;
  }

  let low = 0;
  let high = properties.length / 3 - 1;
  while (low <= high) {
    const middle = Math.floor((low + high) / 2);
    const offset = middle * 3;
    if (codePoint < properties[offset]) high = middle - 1;
    else if (codePoint > properties[offset + 1]) low = middle + 1;
    else return properties[offset + 2];
  }
  return 0;
}

import { countGraphemes } from "./grapheme-count.mts";

const unicodeWhitespace = /\p{White_Space}/u;

function trimUnicodeWhitespace(value: string): string {
  let start = 0;
  let end = value.length;
  while (start < end && unicodeWhitespace.test(value[start])) start++;
  while (end > start && unicodeWhitespace.test(value[end - 1])) end--;
  return value.slice(start, end);
}

export function countProfileCharacters(value: string): number {
  // Match .NET's Unicode whitespace rules, including NEXT LINE and excluding BOM.
  return countGraphemes(trimUnicodeWhitespace(value));
}

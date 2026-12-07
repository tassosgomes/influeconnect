import { countGraphemes } from "./grapheme-count.mts";

export function countProfileCharacters(value: string): number {
  // Match .NET's Unicode whitespace rules, including NEXT LINE and excluding BOM.
  return countGraphemes(value.replace(/^\p{White_Space}+|\p{White_Space}+$/gu, ""));
}

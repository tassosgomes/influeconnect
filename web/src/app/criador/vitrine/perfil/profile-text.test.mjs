import assert from "node:assert/strict";
import test from "node:test";
import { countProfileCharacters } from "./profile-text.mts";

for (const size of [1, 2, 19, 20, 60, 61, 300, 301]) {
  test(`counts ${size} graphemes after trimming the profile text`, () => {
    const emoji = "👩🏽‍💻";
    assert.equal(countProfileCharacters(` \t${emoji.repeat(size)}\u0085\n`), size);
  });
}

test("counts combining accents, flag pairs and ordinary spaces", () => {
  assert.equal(countProfileCharacters("  cafe\u0301 🇧🇷  "), 6);
});

test("trims Unicode whitespace without treating the BOM as whitespace", () => {
  assert.equal(countProfileCharacters("\u00A0\u0085 "), 0);
  assert.equal(countProfileCharacters("\uFEFFa\uFEFF"), 3);
});

test("counts Indic conjuncts, decomposed Hangul and emoji joined by ZWJ", () => {
  assert.equal(countProfileCharacters("क्ष각👩🏽‍💻"), 3);
});

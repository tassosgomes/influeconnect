import assert from "node:assert/strict";
import { createHash } from "node:crypto";
import { readFileSync } from "node:fs";
import test from "node:test";
import { properties } from "./grapheme-properties.mts";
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
  const allWhitespace = [
    0x0009, 0x000a, 0x000b, 0x000c, 0x000d, 0x0020, 0x0085, 0x00a0, 0x1680,
    0x2000, 0x2001, 0x2002, 0x2003, 0x2004, 0x2005, 0x2006, 0x2007, 0x2008,
    0x2009, 0x200a, 0x2028, 0x2029, 0x202f, 0x205f, 0x3000,
  ].map((code) => String.fromCodePoint(code)).join("");
  assert.equal(countProfileCharacters(allWhitespace), 0);
  assert.equal(countProfileCharacters(`${allWhitespace}a${allWhitespace}`), 1);
  assert.equal(countProfileCharacters("\u00A0\u0085 "), 0);
  assert.equal(countProfileCharacters("\uFEFFa\uFEFF"), 3);
});

test("trims long text with internal spaces in linear time", () => {
  const spaces = " ".repeat(100_000);
  const start = performance.now();
  assert.equal(countProfileCharacters(`\u0085${spaces}a${spaces}b${spaces}\u3000`), 100_002);
  assert.ok(performance.now() - start < 500, "trimming must stay linear on long internal spaces");
});

test("counts Indic conjuncts, decomposed Hangul and emoji joined by ZWJ", () => {
  assert.equal(countProfileCharacters("क्ष각👩🏽‍💻"), 3);
});

test("decodes the compact Unicode 17.0.0 property table identically into a Uint32Array", () => {
  assert.ok(properties instanceof Uint32Array);
  assert.equal(properties.length, 2499);

  const bytes = Buffer.allocUnsafe(properties.length * 4);
  let previousEnd = -1;
  for (let i = 0; i < properties.length; i += 3) {
    const start = properties[i];
    const end = properties[i + 1];
    const flags = properties[i + 2];
    assert.ok(start > previousEnd && start <= end && end <= 0x10ffff);
    assert.ok(flags > 0 && flags <= 127);
    previousEnd = end;
    bytes.writeUInt32LE(start, i * 4);
    bytes.writeUInt32LE(end, (i + 1) * 4);
    bytes.writeUInt32LE(flags, (i + 2) * 4);
  }

  const digest = createHash("sha256").update(bytes).digest("hex");
  assert.equal(digest, "db02a7e154bd95573240662ff0ba76a44e8e9850cfb2bd8af11450483519d9dd");

  const source = readFileSync(new URL("./grapheme-properties.mts", import.meta.url), "utf8");
  assert.ok(source.split("\n").length <= 100);
});

import assert from "node:assert/strict";
import test from "node:test";
import { formatPackagePrice, parsePackagePrice } from "./package-price.mts";

test("converts Brazilian prices to exact integer cents", () => {
  for (const [input, expected] of [
    ["150", 15000], ["150,00", 15000], ["R$ 1.500,00", 150000],
    [" R$\u00a01.500,05 ", 150005], ["0,01", 1], ["1,5", 150],
    ["1.000.000,00", 100000000], ["1000000", 100000000],
  ]) {
    assert.equal(parsePackagePrice(input), expected, input);
  }
});

test("rejects blank, zero, negative, out-of-range and malformed prices", () => {
  for (const input of [
    "", " ", "0", "R$ 0", "0,00", "-150", "+150", "1.000.000,01",
    "1.50", "150.00", "15,000", "1,500.00", "1e2", "1 500", "150x", ",50", "1,",
  ]) {
    assert.equal(parsePackagePrice(input), null, input);
  }
});

test("formats BRL and omits only zero cents", () => {
  assert.equal(formatPackagePrice(150000), "R$\u00a01.500");
  assert.equal(formatPackagePrice(150005), "R$\u00a01.500,05");
  assert.equal(parsePackagePrice(formatPackagePrice(1)), 1);
});

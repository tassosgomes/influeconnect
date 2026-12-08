import assert from "node:assert/strict";
import { test } from "node:test";
import { formatFollowers, parseFollowers } from "./network-fields.mts";

test("pt-BR follower counts round-trip across the valid input range", () => {
  for (const count of [0, 870, 8_720, 12_430, 1_000_000_000]) {
    assert.equal(parseFollowers(formatFollowers(count)), count);
    assert.equal(parseFollowers(String(count)), count);
  }
  assert.equal(formatFollowers(12_430), "12.430");
});

test("follower inputs with invalid syntax or outside the contract are rejected", () => {
  for (const value of ["", "-1", "1,5", "1.5", "1e3", "87 pessoas", "1000000001"]) {
    assert.equal(parseFollowers(value), null, value);
  }
});

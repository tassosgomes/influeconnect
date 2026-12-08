import assert from "node:assert/strict";
import { registerHooks } from "node:module";
import test from "node:test";

const mock = {
  state: undefined,
  initialized: false,
  deps: null,
  cleanup: null,
  loader: null,
};
globalThis.__useMunicipalitiesTest = mock;

const hooks = registerHooks({
  resolve(specifier, ctx, next) {
    if (specifier === "react" || specifier === "./region-actions") {
      return { shortCircuit: true, url: `um:${specifier}` };
    }
    return next(specifier, ctx);
  },
  load(url, ctx, next) {
    if (url === "um:react") {
      return {
        shortCircuit: true,
        format: "module",
        source: `
          const m = globalThis.__useMunicipalitiesTest;
          export function useState(init) {
            if (!m.initialized) { m.state = init; m.initialized = true; }
            return [m.state, (v) => { m.state = v; }];
          }
          export function useEffect(fn, deps) {
            const changed = !m.deps || deps.some((d, i) => !Object.is(d, m.deps[i]));
            if (changed) { m.cleanup?.(); m.deps = deps; m.cleanup = fn() ?? null; }
          }
        `,
      };
    }
    if (url === "um:./region-actions") {
      return {
        shortCircuit: true,
        format: "module",
        source: `export function loadMunicipalities(code) { return globalThis.__useMunicipalitiesTest.loader(code); }`,
      };
    }
    return next(url, ctx);
  },
});

test.after(() => {
  hooks.deregister();
  delete globalThis.__useMunicipalitiesTest;
});

const { useMunicipalities } = await import("./use-municipalities.ts");

function resetHook(loader) {
  mock.cleanup?.();
  mock.state = undefined;
  mock.initialized = false;
  mock.deps = null;
  mock.cleanup = null;
  mock.loader = loader;
}

const settle = () => new Promise((resolve) => setImmediate(resolve));

test("shows error on rejection and reloads after retry", async () => {
  let calls = 0;
  resetHook((code) => {
    calls++;
    return calls === 1
      ? Promise.reject(new Error("network down"))
      : Promise.resolve([{ code: "3304557", name: `Rio (${code})` }]);
  });

  let view = useMunicipalities("RJ", null);
  assert.equal(view.loading, true);
  assert.equal(view.error, false);

  await settle();
  view = useMunicipalities("RJ", null);
  assert.equal(view.loading, false);
  assert.equal(view.error, true);
  assert.equal(view.data, null);

  view.retry();
  view = useMunicipalities("RJ", null);
  assert.equal(view.loading, true);

  await settle();
  view = useMunicipalities("RJ", null);
  assert.equal(view.error, false);
  assert.deepEqual(view.data, [{ code: "3304557", name: "Rio (RJ)" }]);
  assert.equal(calls, 2);
});

test("ignores stale resolved and rejected responses after switching state", async () => {
  const pending = new Map();
  resetHook((code) => new Promise((resolve, reject) => { pending.set(code, { resolve, reject }); }));

  useMunicipalities("RJ", null);
  useMunicipalities("SP", null);

  pending.get("SP").resolve([{ code: "3550308", name: "São Paulo" }]);
  await settle();

  pending.get("RJ").reject(new Error("late failure"));
  await settle();

  let view = useMunicipalities("SP", null);
  assert.equal(view.error, false);
  assert.deepEqual(view.data, [{ code: "3550308", name: "São Paulo" }]);

  useMunicipalities("BA", null);
  useMunicipalities("MG", null);
  pending.get("MG").resolve([{ code: "3106200", name: "Belo Horizonte" }]);
  await settle();

  pending.get("BA").resolve([{ code: "2927408", name: "Salvador" }]);
  await settle();

  view = useMunicipalities("MG", null);
  assert.equal(view.error, false);
  assert.deepEqual(view.data, [{ code: "3106200", name: "Belo Horizonte" }]);
});

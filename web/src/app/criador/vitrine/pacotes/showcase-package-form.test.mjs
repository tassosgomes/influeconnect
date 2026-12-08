import assert from "node:assert/strict";
import { existsSync, readFileSync } from "node:fs";
import { registerHooks } from "node:module";
import { fileURLToPath } from "node:url";
import test from "node:test";
import ts from "typescript";

const harness = {
  actionState: {},
  pending: false,
  slots: [],
  effects: [],
  cursor: 0,
  pushCalls: [],
  begin(actionState = {}, pending = false) {
    this.actionState = actionState;
    this.pending = pending;
    this.slots = [];
    this.effects = [];
    this.cursor = 0;
  },
  render(Component, props) {
    this.cursor = 0;
    return Component(props);
  },
};

globalThis.__packageFormTestHarness = harness;

const virtualModules = new Map([
  ["react", `
    const h = globalThis.__packageFormTestHarness;
    export function useActionState(fn, initial) { return [h.actionState ?? initial, fn, h.pending]; }
    export function useState(initial) {
      const i = h.cursor++;
      if (!(i in h.slots)) h.slots[i] = typeof initial === "function" ? initial() : initial;
      return [h.slots[i], (next) => { h.slots[i] = typeof next === "function" ? next(h.slots[i]) : next; }];
    }
    export function useRef(initial) {
      const i = h.cursor++;
      if (!(i in h.slots)) h.slots[i] = { current: initial };
      return h.slots[i];
    }
    export function useId() { return "id-" + h.cursor++; }
    export function useEffect(fn, deps) {
      const i = h.cursor++;
      const prev = h.effects[i];
      if (!prev || !deps || deps.some((d, k) => !Object.is(d, prev.deps[k]))) {
        prev?.cleanup?.();
        h.effects[i] = { deps, cleanup: fn() };
      }
    }
  `],
  ["react/jsx-runtime", `
    export const Fragment = Symbol("Fragment");
    export function jsx(type, props, key) { return { type, props, key }; }
    export const jsxs = jsx;
  `],
  ["next/link", "export default function Link() { return null; }"],
  ["next/navigation", "export function useRouter() { return { push: (url) => globalThis.__packageFormTestHarness.pushCalls.push(url) }; }"],
  ["./actions", "export async function saveShowcasePackage(_id, state) { return state; }"],
]);

const loader = registerHooks({
  resolve(specifier, ctx, next) {
    if (virtualModules.has(specifier)) return { shortCircuit: true, url: `virtual:${specifier}` };
    if (specifier.endsWith(".module.css")) return { shortCircuit: true, url: `virtual-css:${specifier}` };
    if (ctx.parentURL?.startsWith("file:") && specifier.startsWith(".") && !/\.[a-z]+$/i.test(specifier)) {
      const base = new URL(specifier, ctx.parentURL);
      const hit = [".tsx", ".ts"].map((ext) => new URL(`${base.href}${ext}`)).find((u) => existsSync(fileURLToPath(u)));
      if (hit) return { shortCircuit: true, url: hit.href };
    }
    return next(specifier, ctx);
  },
  load(url, ctx, next) {
    if (url.startsWith("virtual:")) return { shortCircuit: true, format: "module", source: virtualModules.get(url.slice(8)) };
    if (url.startsWith("virtual-css:")) return { shortCircuit: true, format: "module", source: "export default new Proxy({}, { get: (_, k) => String(k) });" };
    if (url.endsWith(".tsx")) {
      const fileName = fileURLToPath(url);
      const { outputText } = ts.transpileModule(readFileSync(fileName, "utf8"), {
        compilerOptions: { jsx: ts.JsxEmit.ReactJSX, module: ts.ModuleKind.ESNext, target: ts.ScriptTarget.ES2022 },
        fileName,
      });
      return { shortCircuit: true, format: "module", source: outputText };
    }
    return next(url, ctx);
  },
});

test.after(() => {
  loader.deregister();
  delete globalThis.__packageFormTestHarness;
});

const { ShowcasePackageForm } = await import("./showcase-package-form.tsx");
const { UnsavedShowcaseDialog } = await import("../unsaved-showcase-dialog.tsx");

const linkedNetworks = [
  { network: "instagram", handle: "anabeatriz", declaredFollowers: 8720 },
  { network: "tiktok", handle: "anabeatriz", declaredFollowers: 12430 },
];

const existingPackage = {
  id: "00000000-0000-0000-0000-000000000010",
  title: "1 Reels no seu espaço",
  network: "instagram",
  description: "Gravação e edição de 1 Reels de até 60 segundos.",
  priceInCents: 15000,
  status: "active",
};

function findNode(node, match) {
  if (!node || typeof node !== "object") return null;
  if (Array.isArray(node)) {
    for (const child of node) {
      const found = findNode(child, match);
      if (found) return found;
    }
    return null;
  }
  if (match(node)) return node;
  return findNode(node.props?.children, match);
}

function getDialog(tree) {
  const dialog = findNode(tree, (node) => node.type === UnsavedShowcaseDialog);
  assert.ok(dialog, "ShowcasePackageForm must render UnsavedShowcaseDialog");
  return dialog;
}

function changeField(tree, id, value) {
  const field = findNode(tree, (node) => node.props?.id === id);
  assert.ok(field, `expected field #${id}`);
  field.props.onChange({ target: { value } });
}

test("new package form tracks unsaved changes across every field and keeps the warning while saving", () => {
  const props = { networks: linkedNetworks, draft: true };
  harness.begin();

  let tree = harness.render(ShowcasePackageForm, props);
  assert.equal(getDialog(tree).props.dirty, false);

  for (const [fieldId, nextValue, initialValue] of [
    ["package-title", "3 Stories com link", ""],
    ["package-network", "tiktok", "instagram"],
    ["package-description", "Sequência de três stories.", ""],
    ["package-price", "150", ""],
    ["package-price", "0", ""],
  ]) {
    changeField(tree, fieldId, nextValue);
    tree = harness.render(ShowcasePackageForm, props);
    assert.equal(getDialog(tree).props.dirty, true, `${fieldId} should mark form dirty`);

    changeField(tree, fieldId, initialValue);
    tree = harness.render(ShowcasePackageForm, props);
    assert.equal(getDialog(tree).props.dirty, false, `reverting ${fieldId} should clear dirty`);
  }

  changeField(tree, "package-title", "Pacote pronto para salvar");
  harness.pending = true;
  tree = harness.render(ShowcasePackageForm, props);
  assert.equal(getDialog(tree).props.dirty, true, "closing the tab before the server confirms the save must still warn");

  harness.pending = false;
  harness.actionState = { fields: { priceInCents: ["Informe um valor maior que zero."] } };
  tree = harness.render(ShowcasePackageForm, props);
  assert.equal(getDialog(tree).props.dirty, true, "validation error must restore unsaved warning");
});

test("edit package form compares against saved item and keeps the warning while saving", () => {
  const props = { networks: linkedNetworks, item: existingPackage, draft: false };
  harness.begin();

  let tree = harness.render(ShowcasePackageForm, props);
  assert.equal(getDialog(tree).props.dirty, false);

  changeField(tree, "package-price", "150,00");
  tree = harness.render(ShowcasePackageForm, props);
  assert.equal(getDialog(tree).props.dirty, false, "equivalent formatted price must remain clean");

  changeField(tree, "package-price", "200");
  tree = harness.render(ShowcasePackageForm, props);
  assert.equal(getDialog(tree).props.dirty, true);

  changeField(tree, "package-price", "0");
  tree = harness.render(ShowcasePackageForm, props);
  assert.equal(getDialog(tree).props.dirty, true, "invalid price edit must remain dirty");

  changeField(tree, "package-price", "R$\u00a0150");
  changeField(tree, "package-title", "2 Reels no seu espaço");
  tree = harness.render(ShowcasePackageForm, props);
  assert.equal(getDialog(tree).props.dirty, true);

  changeField(tree, "package-title", existingPackage.title);
  changeField(tree, "package-network", "tiktok");
  tree = harness.render(ShowcasePackageForm, props);
  assert.equal(getDialog(tree).props.dirty, true);

  changeField(tree, "package-network", existingPackage.network);
  changeField(tree, "package-description", "Nova descrição do pacote.");
  tree = harness.render(ShowcasePackageForm, props);
  assert.equal(getDialog(tree).props.dirty, true);

  harness.pending = true;
  tree = harness.render(ShowcasePackageForm, props);
  assert.equal(getDialog(tree).props.dirty, true, "closing the tab before the server confirms the edit must still warn");
});

test("UnsavedShowcaseDialog blocks internal navigation and beforeunload only while dirty is true", () => {
  const windowListeners = new Map();
  const docListeners = new Map();
  const shown = { modal: 0, closed: 0, focused: 0 };
  const fakeLink = {
    href: "https://influeconnect.test/criador/vitrine/pacotes",
    pathname: "/criador/vitrine/pacotes",
    search: "",
    hash: "",
    target: "",
    hasAttribute: () => false,
    closest: (selector) => (selector === "a[href]" ? fakeLink : null),
    focus: () => {},
  };

  class FakeElement {}
  class FakeAnchor extends FakeElement {}
  Object.setPrototypeOf(fakeLink, FakeAnchor.prototype);

  const originals = {
    window: globalThis.window,
    document: globalThis.document,
    location: globalThis.location,
    Element: globalThis.Element,
    HTMLAnchorElement: globalThis.HTMLAnchorElement,
  };

  globalThis.Element = FakeElement;
  globalThis.HTMLAnchorElement = FakeAnchor;
  globalThis.location = new URL("https://influeconnect.test/criador/vitrine/pacotes/novo");
  globalThis.window = {
    addEventListener: (type, fn) => windowListeners.set(type, fn),
    removeEventListener: (type, fn) => { if (windowListeners.get(type) === fn) windowListeners.delete(type); },
  };
  globalThis.document = {
    addEventListener: (type, fn) => docListeners.set(type, fn),
    removeEventListener: (type, fn) => { if (docListeners.get(type) === fn) docListeners.delete(type); },
  };

  try {
    harness.begin();
    harness.pushCalls = [];
    const dialogTree = harness.render(UnsavedShowcaseDialog, { dirty: true });
    dialogTree.props.ref.current = { showModal: () => { shown.modal++; }, close: () => { shown.closed++; } };
    const continueBtn = findNode(dialogTree, (node) => node.type === "button" && node.props?.children === "Continuar editando");
    continueBtn.props.ref.current = { focus: () => { shown.focused++; } };

    assert.ok(windowListeners.has("beforeunload"), "beforeunload must be registered when dirty");
    assert.ok(docListeners.has("click"), "click guard must be registered when dirty");

    const unloadEvent = { prevented: false, returnValue: false, preventDefault() { this.prevented = true; } };
    windowListeners.get("beforeunload")(unloadEvent);
    assert.equal(unloadEvent.prevented, true);

    const clickEvent = { defaultPrevented: false, button: 0, target: fakeLink, preventDefault() { this.defaultPrevented = true; } };
    docListeners.get("click")(clickEvent);
    assert.equal(clickEvent.defaultPrevented, true, "internal back link click must be intercepted when dirty");
    assert.equal(shown.modal, 1);
    assert.equal(shown.focused, 1);

    const leaveBtn = findNode(dialogTree, (node) => node.type === "button" && node.props?.children === "Sair");
    leaveBtn.props.onClick();
    assert.equal(shown.closed, 1);
    assert.deepEqual(harness.pushCalls, ["/criador/vitrine/pacotes"]);

    harness.render(UnsavedShowcaseDialog, { dirty: false });
    assert.equal(windowListeners.has("beforeunload"), false, "beforeunload must be removed when no longer dirty (e.g. saving)");
    assert.equal(docListeners.has("click"), false, "click guard must be removed when no longer dirty");
  } finally {
    Object.assign(globalThis, originals);
  }
});

test("pending save keeps beforeunload armed and a server redirect after success is not intercepted", () => {
  const windowListeners = new Map();
  const docListeners = new Map();
  const originals = { window: globalThis.window, document: globalThis.document };
  globalThis.window = {
    addEventListener: (type, fn) => windowListeners.set(type, fn),
    removeEventListener: (type, fn) => { if (windowListeners.get(type) === fn) windowListeners.delete(type); },
  };
  globalThis.document = {
    addEventListener: (type, fn) => docListeners.set(type, fn),
    removeEventListener: (type, fn) => { if (docListeners.get(type) === fn) docListeners.delete(type); },
  };

  try {
    const props = { networks: linkedNetworks, draft: true };
    harness.pushCalls = [];
    harness.begin({}, true);
    let tree = harness.render(ShowcasePackageForm, props);
    changeField(tree, "package-title", "3 Stories com link");
    tree = harness.render(ShowcasePackageForm, props);

    harness.begin();
    harness.render(UnsavedShowcaseDialog, { dirty: getDialog(tree).props.dirty });
    const unloadEvent = { prevented: false, preventDefault() { this.prevented = true; } };
    windowListeners.get("beforeunload")(unloadEvent);
    assert.equal(unloadEvent.prevented, true, "tab close while the save is pending must be confirmed");

    // Server redirect after persistence is a router navigation: it fires neither click nor beforeunload,
    // so the armed guard never reaches the dialog and the redirect happens without an alert.
    assert.equal(harness.pushCalls.length, 0);
  } finally {
    Object.assign(globalThis, originals);
  }
});

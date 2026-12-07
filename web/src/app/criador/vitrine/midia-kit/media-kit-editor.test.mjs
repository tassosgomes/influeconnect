import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { registerHooks } from "node:module";
import { fileURLToPath } from "node:url";
import test from "node:test";
import ts from "typescript";

const state = { slots: [], cursor: 0, pushed: [], savedCalls: [], nextResult: null };
globalThis.__mediaKitEditorTest = state;

const stubs = {
  react: `
    const s = globalThis.__mediaKitEditorTest;
    export function useState(init) {
      const i = s.cursor++;
      if (!(i in s.slots)) s.slots[i] = typeof init === "function" ? init() : init;
      return [s.slots[i], v => { s.slots[i] = typeof v === "function" ? v(s.slots[i]) : v; }];
    }
    export function useRef(init) {
      const i = s.cursor++;
      if (!(i in s.slots)) s.slots[i] = { current: init };
      return s.slots[i];
    }
    export function useEffect() {}
  `,
  "react/jsx-runtime": `
    export const Fragment = Symbol("Fragment");
    export const jsx = (type, props, key) => ({ type, props, key });
    export const jsxs = jsx;
  `,
  "next/link": `export default function Link() { return null; }`,
  "next/navigation": `export const useRouter = () => ({ push: p => globalThis.__mediaKitEditorTest.pushed.push(p) });`,
  "../../creator-frame": `export const CreatorFrame = ({ children }) => children;`,
  "../unsaved-showcase-dialog": `export const UnsavedShowcaseDialog = () => null;`,
  "./audience-editor": `export const AudienceEditor = () => null;`,
  "./work-editor": `export const WorkEditor = () => null;`,
  "./work-row": `export const WorkRow = () => null;`,
  "./actions": `
    export async function saveShowcaseMediaKit(works, audience) {
      const s = globalThis.__mediaKitEditorTest;
      s.savedCalls.push({ works, audience });
      return s.nextResult;
    }
  `,
};

const hooks = registerHooks({
  resolve(specifier, ctx, next) {
    if (specifier in stubs) return { shortCircuit: true, url: `mk:${specifier}` };
    if (specifier.endsWith(".module.css")) return { shortCircuit: true, url: `mkcss:${specifier}` };
    if (ctx.parentURL?.startsWith("file:") && specifier.startsWith(".") && !/\.[a-z]+$/i.test(specifier)) {
      for (const ext of [".ts", ".tsx"]) {
        try { return next(specifier + ext, ctx); } catch { /* continue */ }
      }
    }
    return next(specifier, ctx);
  },
  load(url, ctx, next) {
    if (url.startsWith("mk:")) return { shortCircuit: true, format: "module", source: stubs[url.slice(3)] };
    if (url.startsWith("mkcss:")) return { shortCircuit: true, format: "module", source: "export default {};" };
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
  hooks.deregister();
  delete globalThis.__mediaKitEditorTest;
});

const { MediaKitEditor } = await import("./media-kit-editor.tsx");

const sampleMediaKit = {
  works: [
    { title: "Café da manhã", url: "https://instagram.com/reel/exemplo", network: "instagram" },
    { title: "Feira da Glória", url: "https://tiktok.com/@anabia.come/video/exemplo", network: "tiktok" },
  ],
  audience: {
    ageRanges: ["18-24"],
    predominantGender: "women",
    municipalities: [{ code: "3304557", name: "Rio de Janeiro", stateCode: "RJ" }],
  },
};

function renderEditor(props) {
  state.slots = [];
  state.cursor = 0;
  state.pushed = [];
  state.savedCalls = [];
  return MediaKitEditor(props);
}

function findElement(node, predicate) {
  if (!node || typeof node !== "object") return null;
  if (Array.isArray(node)) {
    for (const item of node) {
      const hit = findElement(item, predicate);
      if (hit) return hit;
    }
    return null;
  }
  if (predicate(node)) return node;
  return findElement(node.props?.children, predicate);
}

const findPrimaryCta = tree => findElement(tree, n => n.type === "button" && n.props?.className === "button");

async function flush() {
  await new Promise(resolve => setImmediate(resolve));
}

test("draftMode displays 'Salvar e ver prévia' and navigates to /criador/vitrine/previa after saving", async () => {
  state.nextResult = { value: sampleMediaKit, returnToPanel: false };
  const tree = renderEditor({ initial: sampleMediaKit, states: null, draftMode: true });
  const cta = findPrimaryCta(tree);
  assert.ok(cta);
  assert.equal(cta.props.children, "Salvar e ver prévia");

  cta.props.onClick();
  await flush();

  assert.equal(state.savedCalls.length, 1);
  assert.deepEqual(state.pushed, ["/criador/vitrine/previa"]);
});

test("draftMode does not navigate when saving fails", async () => {
  state.nextResult = { error: "Falha ao salvar." };
  const tree = renderEditor({ initial: sampleMediaKit, states: null, draftMode: true });
  const cta = findPrimaryCta(tree);

  cta.props.onClick();
  await flush();

  assert.equal(state.savedCalls.length, 1);
  assert.deepEqual(state.pushed, []);
});

test("draftMode stays on media kit when moving or removing a work", async () => {
  state.nextResult = { value: sampleMediaKit, returnToPanel: false };
  const tree = renderEditor({ initial: sampleMediaKit, states: null, draftMode: true });
  const firstRow = findElement(tree, n => typeof n.props?.onMove === "function");
  assert.ok(firstRow);

  firstRow.props.onMove(1);
  await flush();

  assert.equal(state.savedCalls.length, 1);
  assert.deepEqual(state.pushed, []);
});

test("non-draft mode keeps 'Salvar' label and returns to /criador/vitrine after saving", async () => {
  state.nextResult = { value: sampleMediaKit, returnToPanel: true };
  const tree = renderEditor({ initial: sampleMediaKit, states: null, draftMode: false });
  const cta = findPrimaryCta(tree);
  assert.ok(cta);
  assert.equal(cta.props.children, "Salvar");

  cta.props.onClick();
  await flush();

  assert.equal(state.savedCalls.length, 1);
  assert.deepEqual(state.pushed, ["/criador/vitrine"]);
});

test("draftMode honors returnToPanel when showcase is no longer draft on the server", async () => {
  state.nextResult = { value: sampleMediaKit, returnToPanel: true };
  const tree = renderEditor({ initial: sampleMediaKit, states: null, draftMode: true });
  const cta = findPrimaryCta(tree);

  cta.props.onClick();
  await flush();

  assert.deepEqual(state.pushed, ["/criador/vitrine"]);
});

import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { registerHooks } from "node:module";
import { fileURLToPath } from "node:url";
import test from "node:test";
import React from "react";
import { renderToStaticMarkup } from "react-dom/server";
import ts from "typescript";

const stubExports = {
  "next/link": `export default function Link({ children, href, ...props }) { return null; }`,
  "./actions": `export async function saveShowcaseProfile(state) { return state; }`,
  "./photo-editor": `export function PhotoEditor() { return null; }`,
  "./photo-file": `export const formats = "image/jpeg,image/png,image/webp"; export async function preparePhoto() { throw new Error("stub"); }`,
  "../unsaved-showcase-dialog": `export function UnsavedShowcaseDialog() { return null; }`,
};

const hooks = registerHooks({
  resolve(specifier, context, nextResolve) {
    if (specifier in stubExports) {
      return { shortCircuit: true, url: `stub:${specifier}` };
    }
    if (specifier.endsWith(".module.css")) {
      return { shortCircuit: true, url: `css:${specifier}` };
    }
    if (context.parentURL?.startsWith("file:") && specifier.startsWith(".") && !/\.[a-z]+$/i.test(specifier)) {
      for (const ext of [".tsx", ".ts"]) {
        try {
          return nextResolve(specifier + ext, context);
        } catch {
          // try next extension
        }
      }
    }
    return nextResolve(specifier, context);
  },
  load(url, context, nextLoad) {
    if (url.startsWith("stub:")) {
      return { shortCircuit: true, format: "module", source: stubExports[url.slice(5)] };
    }
    if (url.startsWith("css:")) {
      const prefix = url.slice(4).replace(/[^a-z0-9]/gi, "_");
      return {
        shortCircuit: true,
        format: "module",
        source: `export default new Proxy({}, { get: (_, name) => "${prefix}__" + String(name) });`,
      };
    }
    if (url.endsWith(".tsx")) {
      const source = readFileSync(fileURLToPath(url), "utf8");
      const { outputText } = ts.transpileModule(source, {
        compilerOptions: {
          jsx: ts.JsxEmit.ReactJSX,
          module: ts.ModuleKind.ESNext,
          target: ts.ScriptTarget.ES2022,
        },
        fileName: fileURLToPath(url),
      });
      return { shortCircuit: true, format: "module", source: outputText };
    }
    return nextLoad(url, context);
  },
});

test.after(() => hooks.deregister());

const { ShowcaseProfileForm } = await import("./showcase-profile-form.tsx");

function buildShowcase(status, withPhoto = true) {
  return {
    id: "00000000-0000-0000-0000-000000000001",
    status,
    publicName: "Ana Beatriz Souza",
    bio: "Como e conto onde a cidade come bem. Padarias, botecos e feiras do Rio.",
    photo: withPhoto ? { url: "https://storage.local/avatar.webp", width: 800, height: 800 } : null,
    networks: [],
    positioning: null,
    packages: [],
    mediaKit: null,
    pauseReason: null,
    firstPublishedAt: status === "published" ? "2026-12-07T00:00:00Z" : null,
    publishedAt: status === "published" ? "2026-12-07T00:00:00Z" : null,
    missingItems: [],
  };
}

for (const status of ["draft", "paused", "published"]) {
  test(`renders the 96px circular photo picker layout identically in ${status} status`, () => {
    const html = renderToStaticMarkup(React.createElement(ShowcaseProfileForm, { showcase: buildShowcase(status, true) }));
    assert.match(html, /class="__showcase_profile_module_css__photoPicker"/);
    assert.match(html, /<img[^>]*width="96"[^>]*height="96"/);
    assert.doesNotMatch(html, /width="72"/);
    assert.match(html, /Trocar foto/);
  });
}

test("renders the circular 96px photo placeholder when no photo is set in draft status", () => {
  const html = renderToStaticMarkup(React.createElement(ShowcaseProfileForm, { showcase: buildShowcase("draft", false) }));
  assert.match(html, /class="__showcase_profile_module_css__photoPicker"/);
  assert.match(html, /class="__showcase_profile_module_css__photoPlaceholder"/);
  assert.match(html, /Escolher foto/);
});

test("profile CSS defines the 2-column circular 96px picker and beige pill button", () => {
  const css = readFileSync(new URL("./showcase-profile.module.css", import.meta.url), "utf8");
  assert.match(css, /\.photoPicker\s*\{[^}]*grid-template-columns:\s*auto\s+minmax\(0,\s*1fr\)/s);
  assert.match(css, /\.photoPicker\s+img\s*\{[^}]*border-radius:\s*50%/s);
  assert.match(css, /\.photoPlaceholder\s*\{[^}]*width:\s*6rem;[^}]*border-radius:\s*50%/s);
  assert.match(css, /\.photoPicker\s+button:global\(\.auth-link\)\s*\{[^}]*background:\s*#f4e3d0/s);
});

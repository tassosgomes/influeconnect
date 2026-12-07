import assert from "node:assert/strict";
import test from "node:test";
import type { Showcase, ShowcasePackage } from "../../showcase-api";
import { emptyAudience } from "../midia-kit/media-kit.ts";
import { buildShowcasePreview } from "./preview.ts";

const updatedAt = "2026-12-07T12:00:00Z";
const empty: Showcase = {
  status: "draft", publicName: null, bio: null, photo: null,
  missing: ["publicName", "photo", "bio", "network", "baseCity", "mainNiche", "activePackage"],
  networks: [], size: null, followersInRange: false, baseCity: null, niches: [], mainNicheId: null,
  packages: [], mediaKit: { works: [], audience: null },
};
const active: ShowcasePackage = {
  id: "active", title: "Um vídeo", network: "tiktok", description: "Vídeo com edição", priceInCents: 15005, status: "active",
};
const paused: ShowcasePackage = { ...active, id: "paused", title: "Três vídeos", status: "paused" };
const instagram = { network: "instagram", declaredFollowers: 100, handle: "exemplo", updatedAt } as const;
const tiktok = { ...instagram, network: "tiktok", declaredFollowers: 900 } as const;
const primary = { id: "food", name: "Gastronomia" };
const secondary = { id: "travel", name: "Viagem e turismo" };
const city = { code: "3304557", name: "Rio de Janeiro", stateCode: "RJ" };

test("retains active packages and their exact price while excluding paused packages", () => {
  const { content } = buildShowcasePreview({ ...empty, packages: [paused, active] });
  assert.deepEqual(content.packages, [active]);
  assert.equal(buildShowcasePreview({ ...empty, packages: [paused] }).content.packages, null);
});

test("omits every empty section, including an audience with no answers", () => {
  const { content } = buildShowcasePreview({ ...empty, mediaKit: { works: [], audience: emptyAudience } });
  assert.deepEqual(content, { profile: null, networks: null, packages: null, works: null, audience: null });
});

test("sorts networks by declared count without changing the API order or deriving size", () => {
  const networks = [instagram, tiktok];
  const { content } = buildShowcasePreview({ ...empty, networks, size: "micro", followersInRange: true });
  assert.deepEqual(content.networks, { links: [tiktok, instagram], size: "micro" });
  assert.deepEqual(networks, [instagram, tiktok]);
});

test("moves the main niche first and preserves the order of the secondary niches", () => {
  const third = { id: "local", name: "Vida na cidade" };
  const niches = [third, secondary, primary];
  const { content } = buildShowcasePreview({ ...empty, niches, mainNicheId: primary.id });
  assert.deepEqual(content.profile?.niches, [primary, third, secondary]);
  assert.deepEqual(niches, [third, secondary, primary]);
});

test("describes precisely what the API reports missing and links to the first incomplete step", () => {
  const { content, missing } = buildShowcasePreview({
    ...empty,
    publicName: "Ana",
    networks: [tiktok],
    missing: ["activePackage", "baseCity", "mainNiche"],
  });
  assert.equal(content.profile?.publicName, "Ana");
  assert.equal(content.networks?.size, null);
  assert.equal(missing?.count, 2);
  assert.deepEqual(missing?.labels, ["cidade-base", "nicho principal", "ao menos um pacote ativo"]);
  assert.equal(missing?.next.href, "/criador/vitrine/cidade-nichos");
});

test("retains the full profile and media kit with no completeness warning", () => {
  const photo = { url: "https://storage.example.test/photo", updatedAt };
  const mediaKit = {
    works: [
      { title: "Segundo trabalho", url: "https://www.tiktok.com/@exemplo/video/123", network: "tiktok" },
      { title: "Primeiro trabalho", url: "https://www.instagram.com/reel/abc/", network: "instagram" },
    ],
    audience: { ...emptyAudience, municipalities: [city] },
  } satisfies Showcase["mediaKit"];
  const { content, missing } = buildShowcasePreview({
    ...empty, publicName: "Ana", bio: "Vida na cidade", photo, baseCity: city,
    niches: [primary], mainNicheId: primary.id, networks: [instagram],
    packages: [active], mediaKit, missing: [],
  });
  assert.equal(missing, null);
  assert.deepEqual(content.profile, { publicName: "Ana", bio: "Vida na cidade", photo, baseCity: city, niches: [primary] });
  assert.deepEqual(content.works, mediaKit.works);
  assert.deepEqual(content.audience, mediaKit.audience);
});

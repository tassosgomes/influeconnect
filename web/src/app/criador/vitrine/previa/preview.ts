import type { MissingItem, Showcase } from "../../showcase-api";
import { pendingShowcaseSteps } from "../showcase-steps.ts";

const missingLabels: Record<MissingItem, string> = {
  publicName: "nome público",
  photo: "foto",
  bio: "bio",
  network: "ao menos uma rede",
  baseCity: "cidade-base",
  mainNiche: "nicho principal",
  activePackage: "ao menos um pacote ativo",
};

export function buildShowcasePreview(showcase: Showcase) {
  const { photo, publicName, bio, baseCity, mainNicheId, mediaKit, size } = showcase;
  const niches = [...showcase.niches].sort((a, b) => Number(b.id === mainNicheId) - Number(a.id === mainNicheId));
  const networks = [...showcase.networks].sort((a, b) => b.declaredFollowers - a.declaredFollowers);
  const packages = showcase.packages.filter(({ status }) => status === "active");
  const { works, audience } = mediaKit;
  const pending = pendingShowcaseSteps(showcase.missing);

  return {
    content: {
      profile: photo || publicName || bio || baseCity || niches.length ? { photo, publicName, bio, baseCity, niches } : null,
      networks: networks.length ? { links: networks, size } : null,
      packages: packages.length ? packages : null,
      works: works.length ? works : null,
      audience: audience && (audience.ageRanges.length || audience.predominantGender || audience.municipalities.length)
        ? audience : null,
    },
    missing: pending.length ? {
      count: pending.length,
      labels: pending.flatMap(({ required }) => required.filter((field) => showcase.missing.includes(field)).map((field) => missingLabels[field])),
      next: pending[0],
    } : null,
  };
}

export type ShowcasePreviewContent = ReturnType<typeof buildShowcasePreview>["content"];

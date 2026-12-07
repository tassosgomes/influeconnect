import type { MissingItem } from "../showcase-api";
import { networksPath, packagesPath, positioningPath, profilePath } from "../showcase-paths.ts";

type ShowcaseStep = {
  title: string;
  next: string;
  required: MissingItem[];
  pending: string;
  complete: string;
  href: string;
};

export const showcaseSteps: ShowcaseStep[] = [
  { title: "Perfil", next: "perfil", required: ["publicName", "photo", "bio"], pending: "Falta preencher", complete: "Nome, foto e bio", href: profilePath },
  { title: "Redes", next: "redes", required: ["network"], pending: "Falta vincular ao menos uma", complete: "Rede vinculada", href: networksPath },
  { title: "Cidade e nichos", next: "cidade e nichos", required: ["baseCity", "mainNiche"], pending: "Falta preencher", complete: "Cidade-base e nicho principal", href: positioningPath },
  { title: "Pacotes", next: "pacotes", required: ["activePackage"], pending: "Falta criar ao menos um", complete: "Ao menos um pacote ativo", href: packagesPath },
];

export function pendingShowcaseSteps(missing: readonly MissingItem[]) {
  return showcaseSteps.filter((step) => step.required.some((field) => missing.includes(field)));
}

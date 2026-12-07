import type { MissingItem } from "../showcase-api";
import { networksPath, packagesPath, positioningPath, profilePath } from "../showcase-paths.ts";

export const followerRangeHelp = "Para publicar, sua maior rede deve ter de 1.000 a 100.000 seguidores.";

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

const missingCopy: Record<MissingItem, { title: string; detail: string; action: string }> = {
  publicName: { title: "Nome público", detail: "Preencha seu nome público", action: "Preencher nome" },
  photo: { title: "Foto de perfil", detail: "Escolha uma foto", action: "Escolher foto" },
  bio: { title: "Sua bio", detail: "Conte um pouco sobre você", action: "Escrever bio" },
  network: { title: "Uma rede social", detail: "Vincule ao menos uma rede", action: "Vincular rede" },
  baseCity: { title: "Cidade-base", detail: "Informe onde você atua", action: "Escolher cidade" },
  mainNiche: { title: "Nicho principal", detail: "Escolha seu nicho principal", action: "Escolher nicho" },
  activePackage: { title: "Um pacote com preço", detail: "Crie ao menos um", action: "Criar pacote" },
};

export function missingShowcaseItems(missing: readonly MissingItem[]) {
  return missing.flatMap((field) => {
    const step = showcaseSteps.find(({ required }) => required.includes(field));
    return step ? [{ field, href: step.href, ...missingCopy[field] }] : [];
  });
}

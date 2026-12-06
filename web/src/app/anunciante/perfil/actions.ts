"use server";

import { revalidatePath } from "next/cache";
import { redirect } from "next/navigation";
import { accountsApi, termsAcceptanceRequired, type AccountProblem } from "../../accounts-api";
import { clearSession, readSession, termsAcceptancePath } from "../../current-session";
import type { AdvertiserProfile, RegionOption } from "./advertiser-profile";
import { loadCatalog } from "./profile-catalog";

export type ProfileFormState =
  | { kind: "idle" }
  | { kind: "saved"; profile: AdvertiserProfile }
  | { kind: "error"; message: string };

const unavailable = "Não foi possível salvar seu perfil agora. Tente novamente.";

export async function loadMunicipalities(stateCode: string) {
  return typeof stateCode === "string" && /^[A-Z]{2}$/.test(stateCode)
    ? loadCatalog<RegionOption>(`/regions/states/${stateCode}/municipalities`)
    : null;
}

export async function saveAdvertiserProfile(_previous: ProfileFormState, form: FormData): Promise<ProfileFormState> {
  const session = await readSession();
  if (!session) redirect("/entrar");

  const scope = form.get("scope");
  const targetRegion = {
    scope,
    ...(scope !== "national" && { stateCode: form.get("stateCode") }),
    ...(scope === "municipality" && { municipalityCode: form.get("municipalityCode") }),
  };

  const response = await accountsApi("/accounts/me/advertiser-profile", {
    segmentId: form.get("segmentId"),
    targetRegion,
  }, { method: "PUT", accessToken: session.accessToken }).catch(() => null);

  if (!response) return { kind: "error", message: unavailable };
  if (response.status === 401) {
    await clearSession();
    redirect("/entrar");
  }

  if (response.ok) {
    const profile = await response.json().catch(() => null) as AdvertiserProfile | null;
    if (!profile) return { kind: "error", message: unavailable };
    revalidatePath("/anunciante/perfil");
    return { kind: "saved", profile };
  }

  const problem = await response.json().catch(() => ({})) as AccountProblem;
  switch (problem.code) {
    case termsAcceptanceRequired:
      redirect(termsAcceptancePath);
    case "ACCOUNTS_SEGMENT_NOT_AVAILABLE":
      return { kind: "error", message: "Esse segmento está indisponível. Escolha outro da lista." };
    case "ACCOUNTS_REGION_INVALID":
      return { kind: "error", message: "Confira a região alvo e selecione um município da UF escolhida, se for o caso." };
    case "ACCOUNTS_NOT_ADVERTISER":
      return { kind: "error", message: "Apenas contas de anunciante podem editar este perfil." };
    case "ACCOUNTS_ACCOUNT_SUSPENDED":
      return { kind: "error", message: "Sua conta está suspensa. Fale com contato@influeconnect.com.br." };
    case "ACCOUNTS_VALIDATION_ERROR":
      return { kind: "error", message: "Preencha o segmento e a região alvo e tente novamente." };
    default:
      return { kind: "error", message: unavailable };
  }
}

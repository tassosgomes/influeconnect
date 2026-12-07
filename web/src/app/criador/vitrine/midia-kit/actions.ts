"use server";

import { revalidatePath } from "next/cache";
import { redirect } from "next/navigation";
import { accountsApi } from "../../../accounts-api";
import { clearSession, readSession } from "../../../current-session";
import { readShowcaseProblem, showcasePath, showcaseResource, welcomePath, type Showcase } from "../../showcase-api";
import type { Audience, MediaKit, WorkInput } from "./media-kit";

type Failure = { error: string; fields?: Record<string, string[]>; unsupportedLink?: true };
type Result = Failure | { value: MediaKit; returnToPanel: boolean };

const unavailable = "Não foi possível salvar o mídia kit. Tente novamente.";

export async function saveShowcaseMediaKit(works: WorkInput[], audience: Audience | null): Promise<Result> {
  const session = await readSession();
  if (!session) redirect("/entrar");

  const response = await accountsApi(`${showcaseResource}/media-kit`, {
    works,
    audience: audience && {
      ageRanges: audience.ageRanges,
      predominantGender: audience.predominantGender,
      municipalityCodes: audience.municipalities.map(city => city.code),
    },
  }, { method: "PUT", accessToken: session.accessToken }).catch(() => null);

  if (!response) return { error: unavailable };
  if (response.status === 401) {
    await clearSession();
    redirect("/entrar");
  }
  if (response.ok) {
    const saved = await response.json().catch(() => null) as Showcase | null;
    if (!saved?.mediaKit) return { error: unavailable };
    revalidatePath(showcasePath);
    return { value: saved.mediaKit, returnToPanel: saved.status !== "draft" };
  }

  const problem = await readShowcaseProblem(response);
  switch (problem?.code) {
    case "CREATORS_SHOWCASE_NOT_FOUND":
      redirect(welcomePath);
    case "CREATORS_WORK_URL_NOT_SUPPORTED":
      return { error: "Use o link de uma publicação.", fields: problem.errors, unsupportedLink: true };
    case "CREATORS_CONTACT_INFO_NOT_ALLOWED":
      return { error: "Retire os dados de contato do título.", fields: problem.errors };
    case "CREATORS_VALIDATION_ERROR":
      return { error: problem.errors?.works?.[0] ?? "Confira os campos do mídia kit.", fields: problem.errors };
    case "CREATORS_MUNICIPALITY_NOT_FOUND":
      return { error: "Uma cidade está indisponível. Escolha outra da lista." };
    case "CREATORS_FORBIDDEN":
      return { error: "Apenas contas de criador podem editar a vitrine." };
    case "ACCOUNTS_ACCOUNT_SUSPENDED":
      return { error: "Sua conta está suspensa. Fale com contato@influeconnect.com.br." };
    default:
      return { error: unavailable };
  }
}

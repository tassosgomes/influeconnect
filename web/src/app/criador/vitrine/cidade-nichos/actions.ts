"use server";

import { revalidatePath } from "next/cache";
import { redirect } from "next/navigation";
import { accountsApi } from "../../../accounts-api";
import { clearSession, readSession } from "../../../current-session";
import { packagesPath, readShowcaseProblem, showcasePath, showcaseResource, welcomePath, type Showcase } from "../../showcase-api";

type PositioningField = "municipalityCode" | "nicheIds" | "mainNicheId";
export type PositioningFormState = { error?: string; field?: PositioningField };

const unavailable = "Não foi possível salvar sua cidade e seus nichos. Tente novamente.";

export async function saveShowcasePositioning(
  _previous: PositioningFormState, form: FormData,
): Promise<PositioningFormState> {
  const session = await readSession();
  if (!session) redirect("/entrar");

  const response = await accountsApi(`${showcaseResource}/positioning`, {
    municipalityCode: form.get("municipalityCode"),
    nicheIds: form.getAll("nicheIds"),
    mainNicheId: form.get("mainNicheId") || undefined,
  }, { method: "PUT", accessToken: session.accessToken }).catch(() => null);

  if (!response) return { error: unavailable };
  if (response.status === 401) {
    await clearSession();
    redirect("/entrar");
  }

  if (response.ok) {
    const saved = await response.json().catch(() => null) as Showcase | null;
    if (!saved) return { error: unavailable };
    revalidatePath(showcasePath);
    redirect(saved.status === "draft" ? packagesPath : showcasePath);
  }

  const problem = await readShowcaseProblem(response);
  switch (problem?.code) {
    case "CREATORS_SHOWCASE_NOT_FOUND":
      redirect(welcomePath);
    case "CREATORS_MUNICIPALITY_NOT_FOUND":
      return { error: "Essa cidade está indisponível. Escolha outra da lista.", field: "municipalityCode" };
    case "CREATORS_NICHE_NOT_AVAILABLE":
      return { error: "Um dos nichos está indisponível. Escolha outro da lista.", field: "nicheIds" };
    case "CREATORS_MAIN_NICHE_REQUIRED":
      return { error: "Escolha o nicho principal.", field: "mainNicheId" };
    case "CREATORS_VALIDATION_ERROR": {
      const field = (["municipalityCode", "nicheIds", "mainNicheId"] as const).find((name) => problem.errors?.[name]);
      return { error: (field && problem.errors?.[field]?.[0]) || "Confira a cidade e os nichos escolhidos.", field };
    }
    case "CREATORS_FORBIDDEN":
      return { error: "Apenas contas de criador podem editar a vitrine." };
    case "ACCOUNTS_ACCOUNT_SUSPENDED":
      return { error: "Sua conta está suspensa. Fale com contato@influeconnect.com.br." };
    default:
      return { error: unavailable };
  }
}

"use server";

import { revalidatePath } from "next/cache";
import { redirect } from "next/navigation";
import { accountsApi } from "../../../accounts-api";
import { clearSession, readSession } from "../../../current-session";
import {
  networksPath, profilePath, readShowcaseProblem, showcasePath, showcaseResource, welcomePath, type Showcase,
} from "../../showcase-api";

export type ProfileField = "publicName" | "bio";
export type ProfileFormState =
  | { kind: "idle" }
  | { kind: "error"; message: string; fields?: Partial<Record<ProfileField, string[]>>; contact?: true };

const unavailable = "Não foi possível salvar seu perfil. Tente novamente.";

export async function saveShowcaseProfile(_previous: ProfileFormState, form: FormData): Promise<ProfileFormState> {
  const session = await readSession();
  if (!session) redirect("/entrar");

  const response = await accountsApi(`${showcaseResource}/profile`, {
    publicName: form.get("publicName"),
    bio: form.get("bio"),
  }, { method: "PUT", accessToken: session.accessToken }).catch(() => null);

  if (!response) return { kind: "error", message: unavailable };
  if (response.status === 401) {
    await clearSession();
    redirect("/entrar");
  }

  if (response.ok) {
    const saved = await response.json().catch(() => null) as Showcase | null;
    if (!saved) return { kind: "error", message: unavailable };
    revalidatePath(showcasePath);
    revalidatePath(profilePath);
    redirect(saved.status === "draft" ? networksPath : showcasePath);
  }

  const problem = await readShowcaseProblem(response);
  switch (problem?.code) {
    case "CREATORS_SHOWCASE_NOT_FOUND":
      redirect(welcomePath);
    case "CREATORS_CONTACT_INFO_NOT_ALLOWED": {
      const field = problem.errors?.publicName ? "do nome público" : "da bio";
      const message = problem.errors?.publicName && problem.errors.bio
        ? "Tire os dados de contato do nome público e da bio."
        : `Tire os dados de contato ${field}.`;
      return { kind: "error", message, fields: problem.errors, contact: true };
    }
    case "CREATORS_VALIDATION_ERROR":
      return { kind: "error", message: "Confira os campos indicados e tente novamente.", fields: problem.errors };
    case "ACCOUNTS_ACCOUNT_SUSPENDED":
      return { kind: "error", message: "Sua conta está suspensa. Fale com contato@influeconnect.com.br." };
    case "CREATORS_FORBIDDEN":
      return { kind: "error", message: "Apenas contas de criador podem editar a vitrine." };
    default:
      return { kind: "error", message: unavailable };
  }
}

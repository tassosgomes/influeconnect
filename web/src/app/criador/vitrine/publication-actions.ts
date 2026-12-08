"use server";

import { revalidatePath } from "next/cache";
import { redirect } from "next/navigation";
import { accountsApi } from "../../accounts-api";
import { clearSession, readSession } from "../../current-session";
import { readShowcaseProblem, showcaseResource } from "../showcase-api";
import { networksPath, packagesPath, previewPath, publishedConfirmationPath, showcasePath, welcomePath } from "../showcase-paths";

export type PublicationEditor = "networks" | "packages";

export async function publishShowcase(): Promise<string> {
  return changePublication("publish");
}

export async function pauseShowcase(): Promise<string> {
  return changePublication("pause");
}

export async function pauseShowcaseHere(editor: PublicationEditor): Promise<string> {
  return changePublication("pause", editor === "networks" ? networksPath : packagesPath);
}

async function changePublication(action: "publish" | "pause", returnTo?: string): Promise<string> {
  const session = await readSession();
  if (!session) redirect("/entrar");

  const response = await accountsApi(`${showcaseResource}/${action}`, undefined, {
    method: "POST", accessToken: session.accessToken,
  }).catch(() => null);

  if (response?.status === 401) {
    await clearSession();
    redirect("/entrar");
  }
  if (response?.ok) {
    revalidatePath(showcasePath);
    revalidatePath(previewPath);
    if (returnTo) {
      revalidatePath(packagesPath);
      revalidatePath(networksPath);
      return "";
    }
    redirect(action === "publish" ? publishedConfirmationPath : showcasePath);
  }

  const problem = response && await readShowcaseProblem(response);
  switch (problem?.code) {
    case "CREATORS_SHOWCASE_NOT_FOUND":
      redirect(welcomePath);
    case "ACCOUNTS_EMAIL_NOT_CONFIRMED":
    case "CREATORS_SHOWCASE_INCOMPLETE":
    case "CREATORS_FOLLOWERS_OUT_OF_RANGE":
    case "CREATORS_SHOWCASE_NOT_PUBLISHED":
      revalidatePath(showcasePath);
      if (returnTo) {
        revalidatePath(returnTo);
        return "";
      }
      redirect(showcasePath);
    case "ACCOUNTS_ACCOUNT_SUSPENDED":
      return "Sua conta está suspensa. Fale com contato@influeconnect.com.br.";
    default:
      return action === "publish" ? "Não foi possível publicar sua vitrine. Tente novamente."
        : "Não foi possível pausar sua vitrine. Tente novamente.";
  }
}

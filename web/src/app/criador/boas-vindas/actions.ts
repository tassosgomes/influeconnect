"use server";

import { redirect } from "next/navigation";
import { accountsApi } from "../../accounts-api";
import { clearSession, readSession } from "../../current-session";
import { readShowcaseProblem, showcasePath, showcaseResource } from "../showcase-api";

export async function startShowcase(): Promise<string | undefined> {
  const session = await readSession();
  if (!session) redirect("/entrar");

  const response = await accountsApi(showcaseResource, undefined, {
    method: "POST", accessToken: session.accessToken,
  }).catch(() => null);

  if (response?.status === 201) redirect(showcasePath);
  if (response?.status === 401) {
    await clearSession();
    redirect("/entrar");
  }

  if (response) {
    const problem = await readShowcaseProblem(response);
    if (response.status === 409 && problem?.code === "CREATORS_SHOWCASE_ALREADY_EXISTS") redirect(showcasePath);
    if (problem?.code === "ACCOUNTS_ACCOUNT_SUSPENDED") {
      return "Sua conta está suspensa. Fale com contato@influeconnect.com.br.";
    }
    if (problem?.code === "CREATORS_FORBIDDEN") {
      return "Apenas contas de criador podem montar uma vitrine.";
    }
  }

  return "Não foi possível começar sua vitrine. Tente novamente.";
}

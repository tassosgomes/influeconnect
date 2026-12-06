"use server";

import { redirect } from "next/navigation";
import { accountsApi, termsAcceptanceRequired, type AccountProblem } from "./accounts-api";
import { clearSession, readSession, termsAcceptancePath } from "./current-session";
import { refreshSession } from "./refresh-session";

export async function signOut(): Promise<string | undefined> {
  let session = await readSession();
  if (session && Date.parse(session.accessTokenExpiresAt) <= Date.now()) {
    session = await refreshSession(session.refreshToken);
  }

  if (session) {
    try {
      const response = await accountsApi("/auth/logout", { refreshToken: session.refreshToken }, {
        accessToken: session.accessToken,
      });
      if (response.status >= 500) {
        return "Não foi possível sair. Tente novamente.";
      }
    } catch {
      return "Não foi possível sair. Tente novamente.";
    }
  }

  await clearSession();
  redirect("/entrar");
}

export async function resendEmailConfirmation(): Promise<string> {
  const session = await readSession();
  if (!session) {
    redirect("/entrar");
  }

  let response: Response;
  try {
    response = await accountsApi("/accounts/me/email-confirmation-requests", undefined, {
      accessToken: session.accessToken, method: "POST",
    });
  } catch {
    return "Não foi possível enviar agora. Tente novamente.";
  }
  if (response.status === 401) {
    await clearSession();
    redirect("/entrar");
  }
  if (response.status === 403) {
    const problem = await response.json().catch(() => null) as AccountProblem | null;
    if (problem?.code === termsAcceptanceRequired) redirect(termsAcceptancePath);
    return "Sua conta está suspensa. Fale com contato@influeconnect.com.br.";
  }
  if (response.status === 429) {
    return "Muitas solicitações. Aguarde um pouco e tente novamente.";
  }
  return response.status === 202
    ? "Enviamos um novo link. Confira seu e-mail."
    : "Não foi possível enviar agora. Tente novamente.";
}

"use server";

import { redirect } from "next/navigation";
import { accountsApi, type AccountProblem } from "../accounts-api";
import { accountDestination, getCurrentAccount, saveSession, type CurrentAccount } from "../current-session";
import type { Session } from "../session-cookie";

export type LoginState = {
  kind: "idle" | "error" | "suspended";
  message?: string;
};

const unavailable: LoginState = { kind: "error", message: "Não foi possível entrar agora. Tente novamente." };

export async function login(_previous: LoginState, form: FormData): Promise<LoginState> {
  let destination: string;
  try {
    const response = await accountsApi("/auth/login", { email: form.get("email"), password: form.get("password") });
    if (!response.ok) {
      return loginProblem(response);
    }

    const result = await response.json() as { type: "mfaChallenge" } | { type: "session"; session: Session };
    if (result.type === "mfaChallenge") {
      return { kind: "error", message: "O acesso de administrador exige a verificação em duas etapas." };
    }

    const accountResponse = await getCurrentAccount(result.session.accessToken);
    if (!accountResponse.ok) {
      return loginProblem(accountResponse);
    }

    const account = await accountResponse.json() as CurrentAccount;
    destination = accountDestination(account);
    await saveSession(result.session);
  } catch {
    return unavailable;
  }

  redirect(destination);
}

async function loginProblem(response: Response): Promise<LoginState> {
  const problem = await response.json().catch(() => ({})) as AccountProblem;
  switch (problem.code) {
    case "ACCOUNTS_INVALID_CREDENTIALS":
      return { kind: "error", message: "E-mail ou senha incorretos." };
    case "ACCOUNTS_TOO_MANY_ATTEMPTS": {
      const seconds = Number(response.headers.get("Retry-After"));
      const minutes = Math.max(1, Math.ceil(seconds / 60));
      const wait = minutes === 1 ? "1 minuto" : `${minutes} minutos`;
      return { kind: "error", message: `Muitas tentativas. Tente novamente em ${wait}.` };
    }
    case "ACCOUNTS_ACCOUNT_SUSPENDED":
      return { kind: "suspended" };
    case "ACCOUNTS_VALIDATION_ERROR":
      return { kind: "error", message: "Confira o e-mail e a senha e tente novamente." };
    default:
      return unavailable;
  }
}

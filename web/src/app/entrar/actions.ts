"use server";

import { redirect } from "next/navigation";
import { accountsApi, type AccountProblem } from "../accounts-api";
import { completeLogin } from "../complete-login";

export type LoginState =
  | { kind: "idle" }
  | { kind: "error"; message: string }
  | { kind: "blocked"; wait: string }
  | { kind: "suspended" };

const unavailable: LoginState = { kind: "error", message: "Não foi possível entrar agora. Tente novamente." };

export async function login(_previous: LoginState, form: FormData): Promise<LoginState> {
  let destination: string;
  try {
    const response = await accountsApi("/auth/login", { email: form.get("email"), password: form.get("password") });
    if (!response.ok) {
      return loginProblem(response);
    }

    const result = await completeLogin(response);
    if (result.kind === "accountProblem") {
      return loginProblem(result.response);
    }
    destination = result.destination;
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
      const minutes = Number.isFinite(seconds) ? Math.max(1, Math.ceil(seconds / 60)) : 1;
      const wait = minutes === 1 ? "1 minuto" : `${minutes} minutos`;
      return { kind: "blocked", wait };
    }
    case "ACCOUNTS_ACCOUNT_SUSPENDED":
      return { kind: "suspended" };
    case "ACCOUNTS_VALIDATION_ERROR":
      return { kind: "error", message: "Confira o e-mail e a senha e tente novamente." };
    default:
      return unavailable;
  }
}

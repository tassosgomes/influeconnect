"use server";

import { redirect } from "next/navigation";
import { accountsApi, type AccountProblem, type CurrentTerms } from "./accounts-api";
import { completeLogin, mfaRequired } from "./complete-login";
import { getCurrentTerms } from "./current-terms";

type GoogleLoginState =
  | { kind: "signup"; terms: CurrentTerms; message?: string }
  | { kind: "suspended" }
  | { kind: "error" | "restart"; message: string };

const unavailable = { kind: "error", message: "Não foi possível entrar com Google agora. Tente novamente." } as const;

export async function googleLogin(form: FormData): Promise<GoogleLoginState> {
  const idToken = form.get("idToken");
  const isSignup = form.has("role");
  if (typeof idToken !== "string" || !idToken) {
    return { kind: "restart", message: "Entre com Google novamente." };
  }
  if (isSignup && form.get("acceptTerms") !== "on") {
    return { kind: "error", message: "Aceite os termos vigentes para criar sua conta." };
  }

  let destination: string;
  try {
    const signup = isSignup ? {
      role: form.get("role"),
      isAdult: form.get("isAdult") === "on",
      acceptedTermsVersion: form.get("acceptedTermsVersion"),
    } : undefined;
    const response = await accountsApi("/auth/google-login", { idToken, signup });
    if (!response.ok) {
      return googleProblem(response);
    }

    const login = await completeLogin(response);
    if (login.kind === "mfa") {
      return { kind: "restart", message: mfaRequired };
    }
    if (login.kind === "accountProblem") {
      return googleProblem(login.response);
    }
    destination = login.destination;
  } catch {
    return unavailable;
  }

  redirect(destination);
}

async function googleProblem(response: Response): Promise<GoogleLoginState> {
  const problem = await response.json().catch(() => ({})) as AccountProblem;
  switch (problem.code) {
    case "ACCOUNTS_GOOGLE_SIGNUP_REQUIRED":
    case "ACCOUNTS_TERMS_VERSION_OUTDATED": {
      const terms = await getCurrentTerms();
      if (!terms) {
        return { kind: "error", message: "Os termos estão indisponíveis agora. Tente novamente em instantes." };
      }
      const message = problem.code === "ACCOUNTS_TERMS_VERSION_OUTDATED"
        ? "Os termos foram atualizados. Leia e aceite a versão vigente." : undefined;
      return { kind: "signup", terms, message };
    }
    case "ACCOUNTS_ADULT_DECLARATION_REQUIRED":
      return { kind: "error", message: "Confirme que você tem 18 anos ou mais." };
    case "ACCOUNTS_VALIDATION_ERROR":
      return { kind: "error", message: "Revise os dados do cadastro e tente novamente." };
    case "ACCOUNTS_GOOGLE_TOKEN_INVALID":
      return { kind: "restart", message: "Não foi possível validar seu acesso com Google. Entre com Google novamente." };
    case "ACCOUNTS_ACCOUNT_SUSPENDED":
      return { kind: "suspended" };
    default:
      return unavailable;
  }
}

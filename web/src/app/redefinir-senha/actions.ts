"use server";

import { accountsApi, type AccountProblem } from "../accounts-api";

type ResetState =
  | { kind: "idle" | "success" | "invalid" }
  | { kind: "error"; message: string; passwordInvalid: boolean };

const invalidPassword: ResetState = {
  kind: "error",
  message: "Use de 8 a 128 caracteres e escolha uma senha diferente do seu e-mail.",
  passwordInvalid: true,
};

const unavailable: ResetState = {
  kind: "error",
  message: "Não conseguimos redefinir a senha agora. Tente novamente em instantes.",
  passwordInvalid: false,
};

export async function resetPassword(token: string, _: ResetState, formData: FormData): Promise<ResetState> {
  const newPassword = formData.get("newPassword");
  if (typeof newPassword !== "string") {
    return invalidPassword;
  }

  try {
    const response = await accountsApi("/auth/password-resets", { token, newPassword });
    if (response.status === 204) {
      return { kind: "success" };
    }

    if (response.status === 422) {
      const problem = await response.json() as AccountProblem;
      if (problem.code === "ACCOUNTS_TOKEN_INVALID_OR_EXPIRED") return { kind: "invalid" };
      if (problem.code === "ACCOUNTS_PASSWORD_POLICY") return invalidPassword;
    }

    return unavailable;
  } catch {
    return unavailable;
  }
}

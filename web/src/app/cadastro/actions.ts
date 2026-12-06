"use server";

import { accountsApi, type AccountProblem } from "../accounts-api";

type Field = "role" | "name" | "email" | "password" | "isAdult" | "acceptedTermsVersion";

export type RegistrationState = {
  kind: "idle" | "sent" | "error";
  message?: string;
  errors?: Partial<Record<Field, string>>;
};

const fieldMessages: Record<Field, string> = {
  role: "Escolha Anunciante ou Criador.",
  name: "Informe um nome com 2 a 120 caracteres.",
  email: "Informe um e-mail válido.",
  password: "Informe uma senha de até 128 caracteres.",
  isAdult: "Confirme que você tem 18 anos ou mais.",
  acceptedTermsVersion: "Aceite os termos vigentes para criar sua conta.",
};

export async function registerAccount(
  _previous: RegistrationState,
  form: FormData,
): Promise<RegistrationState> {
  if (form.get("acceptTerms") !== "on") {
    return { kind: "error", errors: { acceptedTermsVersion: fieldMessages.acceptedTermsVersion } };
  }

  try {
    const response = await accountsApi("/accounts", {
      role: form.get("role"),
      name: form.get("name"),
      email: form.get("email"),
      password: form.get("password"),
      isAdult: form.get("isAdult") === "on",
      acceptedTermsVersion: form.get("acceptedTermsVersion"),
    });

    if (response.status === 202) {
      return { kind: "sent" };
    }

    if (response.status === 400 || response.status === 422) {
      return registrationProblem(await response.json() as AccountProblem);
    }
  } catch {
    // Keep transport errors and submitted data out of logs and client state.
  }

  return { kind: "error", message: "Não foi possível enviar seu cadastro. Tente novamente em instantes." };
}

function registrationProblem(problem: AccountProblem): RegistrationState {
  switch (problem.code) {
    case "ACCOUNTS_ADULT_DECLARATION_REQUIRED":
      return { kind: "error", errors: { isAdult: fieldMessages.isAdult } };
    case "ACCOUNTS_TERMS_VERSION_OUTDATED":
      return { kind: "error", message: "Os termos foram atualizados. Recarregue a página e leia a versão vigente." };
    case "ACCOUNTS_PASSWORD_POLICY":
      return { kind: "error", errors: { password: "Use pelo menos 8 caracteres e uma senha diferente do seu e-mail." } };
    default: {
      const errors: RegistrationState["errors"] = {};
      for (const field of Object.keys(fieldMessages) as Field[]) {
        if (problem.errors?.[field]) {
          errors[field] = fieldMessages[field];
        }
      }
      return {
        kind: "error",
        message: "Revise os dados do cadastro e tente novamente.",
        errors,
      };
    }
  }
}

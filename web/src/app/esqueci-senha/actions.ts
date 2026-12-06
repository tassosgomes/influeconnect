"use server";

import { accountsApi } from "../accounts-api";

type RequestState = { kind: "idle" } | { kind: "sent" } | { kind: "error"; message: string };

const unavailable: RequestState = {
  kind: "error",
  message: "Não conseguimos receber o pedido agora. Tente novamente em instantes.",
};

export async function requestPasswordReset(_: RequestState, formData: FormData): Promise<RequestState> {
  const email = formData.get("email");
  if (typeof email !== "string" || !email.trim()) {
    return { kind: "error", message: "Informe seu e-mail." };
  }

  try {
    const response = await accountsApi("/auth/password-reset-requests", { email: email.trim() });
    switch (response.status) {
      case 202:
        return { kind: "sent" };
      case 400:
        return { kind: "error", message: "Confira seu e-mail e tente novamente." };
      case 429:
        return { kind: "error", message: "Muitas tentativas. Aguarde um pouco e tente novamente." };
      default:
        return unavailable;
    }
  } catch {
    return unavailable;
  }
}

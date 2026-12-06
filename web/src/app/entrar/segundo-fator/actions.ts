"use server";

import { redirect } from "next/navigation";
import { accountsApi, type AccountProblem } from "../../accounts-api";
import { completeSession } from "../../complete-login";
import { clearPendingMfa, readPendingMfa } from "../../pending-mfa";
import type { Session } from "../../session-cookie";

export type VerifyState = {
  kind: "idle" | "invalid" | "error" | "expired";
  message?: string;
};

const expired: VerifyState = { kind: "expired", message: "Sua verificação expirou. Entre de novo para continuar." };
const unavailable: VerifyState = { kind: "error", message: "Não foi possível verificar o código agora. Tente de novo." };

export async function verifyMfa(_previous: VerifyState, form: FormData): Promise<VerifyState> {
  const code = form.get("code");
  const challenge = await readPendingMfa();
  if (!challenge) return expired;
  if (typeof code !== "string" || !/^[0-9]{6}$/.test(code)) {
    return { kind: "invalid", message: "Digite os seis números que aparecem no autenticador." };
  }

  let destination: string;
  try {
    const response = await accountsApi("/auth/mfa/verify", { challengeToken: challenge.challengeToken, code });
    if (!response.ok) {
      const problem = await response.json().catch(() => ({})) as AccountProblem;
      if (problem.code === "ACCOUNTS_TOKEN_INVALID_OR_EXPIRED") {
        await clearPendingMfa();
        return expired;
      }
      if (problem.code === "ACCOUNTS_MFA_CODE_INVALID") {
        return { kind: "invalid", message: "Código incorreto. Confira o código atual no autenticador e tente de novo." };
      }
      if (response.status === 429) {
        return { kind: "error", message: "Muitas tentativas. Aguarde um momento e tente de novo." };
      }
      return unavailable;
    }

    await clearPendingMfa();
    const result = await completeSession(await response.json() as Session);
    if (result.kind === "accountProblem") return expired;
    destination = result.destination;
  } catch {
    return unavailable;
  }

  redirect(destination);
}

"use server";

import { revalidatePath } from "next/cache";
import { redirect } from "next/navigation";
import { accountsApi, termsAcceptanceRequired, type AccountProblem } from "../../../accounts-api";
import { clearSession, readSession, termsAcceptancePath } from "../../../current-session";
import { accountsApiPath, accountsPath } from "../admin-accounts";

export type AccountActionState = { reasonError?: string; error?: string; confirmation?: string };

const actionErrors: Record<string, string> = {
  ACCOUNTS_CANNOT_SUSPEND_SELF: "Você não pode suspender sua própria conta.",
  ACCOUNTS_ALREADY_SUSPENDED: "Esta conta já está suspensa. Recarregue a página para ver a situação atual.",
  ACCOUNTS_NOT_SUSPENDED: "Esta conta já está ativa. Recarregue a página para ver a situação atual.",
  ACCOUNTS_NOT_FOUND: "A conta não foi encontrada.",
  ACCOUNTS_ACCOUNT_SUSPENDED: "Sua conta foi suspensa.",
  ACCOUNTS_FORBIDDEN: "Você não tem permissão para alterar esta conta.",
};

export async function updateAccountStatus(
  accountId: string,
  _previous: AccountActionState,
  data: FormData,
): Promise<AccountActionState> {
  const session = await readSession();
  if (!session) redirect("/entrar");

  const action = data.get("action");
  if (action !== "suspend" && action !== "reactivate") {
    return { error: "Ação inválida. Recarregue a página e tente novamente." };
  }

  const reason = String(data.get("reason") ?? "").trim();
  const reasonError = "Informe um motivo entre 5 e 500 caracteres.";
  if (reason.length < 5 || reason.length > 500) return { reasonError };

  const response = await accountsApi(`${accountsApiPath}/${encodeURIComponent(accountId)}/${action}`,
    { reason }, { accessToken: session.accessToken }).catch(() => null);
  if (response?.status === 401) {
    await clearSession();
    redirect("/entrar");
  }
  if (!response?.ok) {
    const problem = await response?.json().catch(() => null) as AccountProblem | undefined;
    if (problem?.code === termsAcceptanceRequired) redirect(termsAcceptancePath);
    if (problem?.errors?.reason) return { reasonError };
    return { error: actionErrors[problem?.code ?? ""] ?? "Não foi possível alterar a conta. Tente novamente." };
  }

  revalidatePath(accountsPath);
  revalidatePath(`${accountsPath}/${accountId}`);
  return { confirmation: action === "suspend" ? "Conta suspensa." : "Conta reativada." };
}

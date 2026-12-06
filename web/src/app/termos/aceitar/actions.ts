"use server";

import { redirect } from "next/navigation";
import { accountsApi, type AccountProblem } from "../../accounts-api";
import { accountDestination, clearSession, getCurrentAccount, readSession, termsAcceptancePath, type CurrentAccount } from "../../current-session";

const unavailable = "Não foi possível registrar seu aceite agora. Tente novamente.";

export async function acceptTerms(version: string): Promise<string> {
  const session = await readSession();
  if (!session) redirect("/entrar");

  const response = await accountsApi("/accounts/me/terms-acceptances", { version }, {
    accessToken: session.accessToken,
  }).catch(() => null);

  if (response?.status === 401) {
    await clearSession();
    redirect("/entrar");
  }
  if (response?.status === 403) redirect(termsAcceptancePath);
  if (response?.status === 422) {
    const problem = await response.json().catch(() => null) as AccountProblem | null;
    if (problem?.code === "ACCOUNTS_TERMS_VERSION_OUTDATED") redirect(`${termsAcceptancePath}?updated=1`);
  }
  if (response?.status !== 204) return unavailable;

  const accountResponse = await getCurrentAccount(session.accessToken).catch(() => null);
  if (accountResponse?.status === 401) {
    await clearSession();
    redirect("/entrar");
  }
  if (!accountResponse?.ok) redirect(termsAcceptancePath);

  const account = await accountResponse.json() as CurrentAccount;
  redirect(accountDestination(account));
}

import { redirect } from "next/navigation";
import type { ReactNode } from "react";
import { accountDestination, getCurrentAccount, readSession, redirectExpiredSession, type CurrentAccount } from "./current-session";
import { EmailConfirmationBanner } from "./email-confirmation-banner";
import type { Session } from "./session-cookie";
import { SuspensionNotice } from "./suspension-notice";

export async function AccountArea({ role, renderAccount }: {
  role: "advertiser" | "creator";
  renderAccount: (account: CurrentAccount, session: Session) => ReactNode | Promise<ReactNode>;
}) {
  const session = await readSession();
  if (!session) {
    redirect("/entrar");
  }

  const response = await getCurrentAccount(session.accessToken).catch(() => null);
  if (response?.status === 401) {
    redirectExpiredSession(session);
  }

  if (!response?.ok) {
    const suspended = response?.status === 403;
    return (
      <main className="shell">
        <h1>{suspended ? "Conta suspensa" : "Conta indisponível"}</h1>
        <p>{suspended ? <SuspensionNotice /> : "Não foi possível carregar sua conta. Recarregue a página para tentar novamente."}</p>
      </main>
    );
  }

  const account = await response.json() as CurrentAccount;
  if (!account.terms.upToDate || account.role !== role) {
    redirect(accountDestination(account));
  }

  const content = await renderAccount(account, session);
  if (role === "creator") return content;

  return (
    <main className="shell account-area">
      <h1>Seu perfil de anunciante</h1>
      {!account.emailConfirmed && <EmailConfirmationBanner />}
      {content}
    </main>
  );
}

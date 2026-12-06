import type { Metadata } from "next";
import Link from "next/link";
import { redirect } from "next/navigation";
import { accountDestination, getCurrentAccount, readSession, redirectExpiredSession, type CurrentAccount } from "../../current-session";
import { getCurrentTerms } from "../../current-terms";
import { SuspensionNotice } from "../../suspension-notice";
import { termsDocuments } from "../terms-documents";
import { AcceptTermsForm } from "./accept-terms-form";

export const metadata: Metadata = { title: "Aceitar os termos de uso" };

export default async function AcceptTermsPage({ searchParams }: { searchParams: Promise<{ updated?: string }> }) {
  const session = await readSession();
  if (!session) redirect("/entrar");

  const accountResponse = await getCurrentAccount(session.accessToken).catch(() => null);
  if (accountResponse?.status === 401) redirectExpiredSession(session);
  if (accountResponse?.status === 403) {
    return <main className="shell"><h1>Conta suspensa</h1><p><SuspensionNotice /></p></main>;
  }
  if (!accountResponse?.ok) {
    return <main className="shell"><h1>Conta indisponível</h1><p>Recarregue a página para tentar novamente.</p></main>;
  }

  const account = await accountResponse.json() as CurrentAccount;
  if (account.terms.upToDate) redirect(accountDestination(account));

  const terms = await getCurrentTerms();
  const document = terms && termsDocuments.get(terms.version);
  const { updated } = await searchParams;

  return (
    <main className="shell">
      <h1>Os termos de uso mudaram</h1>
      {terms && document ? (
        <>
          <section className="surface message" aria-label="Nova versão dos termos">
            {updated === "1" && <p className="notice" role="status">Uma nova versão foi publicada. Leia os termos vigentes antes de aceitar.</p>}
            <p>Leia e aceite a nova versão para continuar usando a InflueConnect.</p>
            <p>
              <Link className="text-action auth-link" href={`/termos/${encodeURIComponent(terms.version)}`} target="_blank" rel="noreferrer">
                Ler os termos de {document.publishedLabel} (abre em nova aba)
              </Link>
            </p>
            <p>Se preferir sair, use o botão Sair no topo da página.</p>
          </section>
          <AcceptTermsForm version={terms.version} />
        </>
      ) : (
        <p className="error-summary" role="alert">Os termos estão indisponíveis. Recarregue a página para tentar novamente.</p>
      )}
    </main>
  );
}

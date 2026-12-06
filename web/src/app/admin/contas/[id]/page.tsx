import type { Metadata } from "next";
import Link from "next/link";
import { notFound, redirect } from "next/navigation";
import { accountsApi } from "../../../accounts-api";
import { getCurrentAccount, readSession, redirectExpiredSession, type CurrentAccount } from "../../../current-session";
import { AccountStatus } from "../account-status";
import {
  accountsApiPath, accountsPath, actionLabels, formatAccountDateTime, roleLabels, type AdminAccountDetail,
} from "../admin-accounts";
import styles from "../admin-accounts.module.css";
import { AccountActionForm } from "./account-action-form";

export const metadata: Metadata = { title: "Detalhe da conta" };

export default async function AdminAccountPage({ params }: { params: Promise<{ id: string }> }) {
  const session = await readSession();
  if (!session) redirect("/entrar");

  const { id } = await params;
  const [response, current] = await Promise.all([
    accountsApi(`${accountsApiPath}/${encodeURIComponent(id)}`, undefined, { accessToken: session.accessToken })
      .catch(() => null),
    getCurrentAccount(session.accessToken).catch(() => null),
  ]);
  if (response?.status === 401 || current?.status === 401) redirectExpiredSession(session);
  if (response?.status === 404) notFound();

  const back = <Link href={accountsPath} className={`text-action ${styles.back}`}>Voltar para contas</Link>;
  if (!response?.ok || !current?.ok) {
    return (
      <main className={styles.shell}>
        {back}
        <h1>Conta indisponível</h1>
        <p className="error-summary" role="alert">Não foi possível abrir a conta. Recarregue a página para tentar novamente.</p>
      </main>
    );
  }

  const account = await response.json() as AdminAccountDetail;
  const actor = await current.json() as CurrentAccount;
  const ownAccount = actor.id === account.id;
  const suspended = account.status === "suspended";

  return (
    <main className={styles.shell}>
      {back}
      <header className={styles.detailHeading}>
        <div>
          <h1>{account.name}</h1>
          <p>{account.email}</p>
        </div>
        <AccountStatus status={account.status} />
      </header>
      <div className={styles.detail}>
        <section className={styles.panel} aria-labelledby="account-data">
          <h2 id="account-data">Dados da conta</h2>
          <dl className={styles.facts}>
            <div><dt>Papel</dt><dd>{roleLabels[account.role]}</dd></div>
            <div><dt>Cadastro</dt><dd><time dateTime={account.createdAt}>{formatAccountDateTime(account.createdAt)}</time></dd></div>
            <div><dt>Confirmação de e-mail</dt><dd>{account.emailConfirmed ? "Confirmado" : "Pendente"}</dd></div>
            <div><dt>Formas de entrada</dt><dd>
              {account.loginMethods.map((method) => method === "password" ? "Senha" : "Google").join(", ") || "Nenhuma configurada"}
            </dd></div>
            <div><dt>Versão dos termos aceita</dt><dd>{account.terms.acceptedVersion} em{" "}
              <time dateTime={account.terms.acceptedAt}>{formatAccountDateTime(account.terms.acceptedAt)}</time>
            </dd></div>
            <div><dt>Termos atuais</dt><dd>{account.terms.currentVersion} · {account.terms.upToDate ? "Em dia" : "Aceite pendente"}</dd></div>
          </dl>
        </section>
        <section className={styles.panel} aria-labelledby="account-action">
          <h2 id="account-action">{suspended ? "Reativar conta" : "Suspender conta"}</h2>
          {ownAccount ? <p>Você não pode suspender sua própria conta.</p>
            : <AccountActionForm accountId={account.id} suspended={suspended} />}
        </section>
      </div>
      <section className={styles.panel} aria-labelledby="account-history">
        <h2 id="account-history">Histórico de ações</h2>
        {account.adminActions.length === 0 ? <p>Nenhuma ação administrativa registrada.</p> : (
          <ol className={styles.history}>
            {account.adminActions.map((entry, index) => (
              <li key={`${entry.performedAt}-${index}`}>
                <div className={styles.historyHeader}>
                  <h3>{actionLabels[entry.action]}</h3>
                  <time dateTime={entry.performedAt}>{formatAccountDateTime(entry.performedAt)}</time>
                </div>
                <p className={styles.reason}>{entry.reason}</p>
                <p className={styles.author}>Por{" "}
                  {entry.performedBy === actor.id ? "você" : (
                    <Link className="text-action" href={`${accountsPath}/${entry.performedBy}`}>{entry.performedBy}</Link>
                  )}
                </p>
              </li>
            ))}
          </ol>
        )}
      </section>
    </main>
  );
}

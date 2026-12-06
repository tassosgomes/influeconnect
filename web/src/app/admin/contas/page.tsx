import type { Metadata } from "next";
import Link from "next/link";
import { redirect } from "next/navigation";
import { accountsApi } from "../../accounts-api";
import { readSession, redirectExpiredSession } from "../../current-session";
import { AccountStatus } from "./account-status";
import {
  accountsApiPath, accountsPath, formatAccountDate, roleLabels, statusLabels, type AdminAccountsPageData,
} from "./admin-accounts";
import styles from "./admin-accounts.module.css";

export const metadata: Metadata = { title: "Administração de contas" };

type Search = Record<string, string | string[] | undefined>;

export default async function AdminAccountsPage({ searchParams }: { searchParams: Promise<Search> }) {
  const session = await readSession();
  if (!session) redirect("/entrar");

  const search = await searchParams;
  const query = new URLSearchParams();
  for (const field of ["email", "role", "status", "_page", "_size"]) {
    const value = search[field];
    if (typeof value === "string" && value) query.set(field, value);
  }
  const response = await accountsApi(`${accountsApiPath}?${query}`, undefined, { accessToken: session.accessToken })
    .catch(() => null);
  if (response?.status === 401) redirectExpiredSession(session);
  const result = response?.ok ? await response.json() as AdminAccountsPageData : null;
  const size = result?.pagination.size ?? 10;
  const sizeOptions = [...new Set([10, 25, 50, 100, size])].sort((a, b) => a - b);

  function pageLink(page: number) {
    const next = new URLSearchParams(query);
    next.set("_page", String(page));
    return `${accountsPath}?${next}`;
  }

  return (
    <main className={styles.shell}>
      <header className={styles.heading}>
        <h1>Administração de contas</h1>
      </header>
      <form action={accountsPath} className={styles.filters}>
        <div className="field">
          <label htmlFor="filter-email">E-mail</label>
          <input id="filter-email" name="email" type="search" maxLength={254} defaultValue={query.get("email") ?? ""} />
        </div>
        <div className="field">
          <label htmlFor="filter-role">Papel</label>
          <select id="filter-role" name="role" defaultValue={query.get("role") ?? ""}>
            <option value="">Todos</option>
            {Object.entries(roleLabels).map(([value, label]) => <option key={value} value={value}>{label}</option>)}
          </select>
        </div>
        <div className="field">
          <label htmlFor="filter-status">Situação</label>
          <select id="filter-status" name="status" defaultValue={query.get("status") ?? ""}>
            <option value="">Todas</option>
            {Object.entries(statusLabels).map(([value, label]) => <option key={value} value={value}>{label}</option>)}
          </select>
        </div>
        <div className="field">
          <label htmlFor="filter-size">Por página</label>
          <select id="filter-size" name="_size" defaultValue={size}>
            {sizeOptions.map((value) => <option key={value} value={value}>{value}</option>)}
          </select>
        </div>
        <button type="submit" className="button">Filtrar</button>
      </form>
      {!result ? (
        <p className="error-summary" role="alert">
          {response?.status === 400
            ? "Revise os filtros e tente novamente."
            : "Não foi possível consultar as contas. Recarregue a página para tentar novamente."}
        </p>
      ) : (
        <section className={styles.results} aria-label="Resultados da consulta">
          {result.data.length === 0 ? (
            <p className={styles.empty}>
              {result.pagination.total ? "Esta página não tem contas. " : "Nenhuma conta encontrada com esses filtros. "}
              {result.pagination.total
                ? <Link className="text-action" href={pageLink(1)}>Voltar à primeira página</Link>
                : query.size > 0 && <Link className="text-action" href={accountsPath}>Limpar filtros</Link>}
            </p>
          ) : (
            <>
              <table className={styles.table} aria-label="Contas">
                <thead>
                  <tr>
                    <th scope="col">Conta</th>
                    <th scope="col" className={styles.desktopOnly}>Papel</th>
                    <th scope="col">Situação</th>
                    <th scope="col" className={styles.desktopOnly}>Cadastro</th>
                  </tr>
                </thead>
                <tbody>
                  {result.data.map((account) => (
                    <tr key={account.id}>
                      <th scope="row">
                        <Link className={`text-action ${styles.accountLink}`} href={`${accountsPath}/${account.id}`}>
                          {account.name}
                        </Link>
                        <span className={styles.accountEmail}>{account.email}</span>
                        <span className={styles.mobileRole}>{roleLabels[account.role]}</span>
                      </th>
                      <td className={styles.desktopOnly}>{roleLabels[account.role]}</td>
                      <td><AccountStatus status={account.status} /></td>
                      <td className={styles.desktopOnly}>
                        <time dateTime={account.createdAt}>{formatAccountDate(account.createdAt)}</time>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
              <nav className={styles.pagination} aria-label="Paginação das contas">
                <span>Página {result.pagination.page} de {result.pagination.totalPages} · {result.pagination.total} {result.pagination.total === 1 ? "conta" : "contas"}</span>
                <div>
                  {result.pagination.page > 1 && (
                    <Link className="text-action" href={pageLink(result.pagination.page - 1)}>Anterior</Link>
                  )}
                  {result.pagination.page < result.pagination.totalPages && (
                    <Link className="text-action" href={pageLink(result.pagination.page + 1)}>Próxima</Link>
                  )}
                </div>
              </nav>
            </>
          )}
        </section>
      )}
    </main>
  );
}

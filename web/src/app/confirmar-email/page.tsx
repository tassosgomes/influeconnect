import type { Metadata } from "next";
import Link from "next/link";
import { accountsApi, type AccountProblem } from "../accounts-api";

export const metadata: Metadata = { title: "Confirmação de e-mail", robots: { index: false } };

async function confirmEmail(token: string | string[] | undefined) {
  if (typeof token !== "string" || !token || token.length > 256) {
    return "invalid";
  }

  try {
    const response = await accountsApi("/accounts/email-confirmations", { token });
    if (response.status === 204) {
      return "confirmed";
    }
    if (response.status === 422 || response.status === 400) {
      const problem = await response.json() as AccountProblem;
      if (problem.code === "ACCOUNTS_TOKEN_INVALID_OR_EXPIRED" || problem.code === "ACCOUNTS_VALIDATION_ERROR") {
        return "invalid";
      }
    }
  } catch {
    // The link stays usable if the service was unavailable.
  }

  return "unavailable";
}

export default async function ConfirmEmailPage({
  searchParams,
}: {
  searchParams: Promise<{ token?: string | string[] }>;
}) {
  const { token } = await searchParams;
  const result = await confirmEmail(token);
  return (
    <main className="shell">
      <div className="surface message">
        {result === "confirmed" && (
          <>
            <h1>E-mail confirmado</h1>
            <p>Você já pode entrar na sua conta.</p>
          </>
        )}
        {result === "invalid" && (
          <>
            <h1>Este link não vale mais</h1>
            <p>Entre na sua conta para pedir um novo link, caso ainda precise confirmar seu e-mail.</p>
          </>
        )}
        {result === "unavailable" && (
          <>
            <h1>Não conseguimos confirmar agora</h1>
            <p>Abra o link do e-mail novamente em alguns instantes.</p>
          </>
        )}
        {result !== "unavailable" && <Link className="button" href="/entrar">Ir para entrar</Link>}
      </div>
    </main>
  );
}

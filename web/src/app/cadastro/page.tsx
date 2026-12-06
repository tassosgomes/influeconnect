import type { Metadata } from "next";
import { accountsApi, type CurrentTerms } from "../accounts-api";
import { RegistrationForm } from "./registration-form";

export const metadata: Metadata = { title: "Crie sua conta" };

async function currentTerms(): Promise<CurrentTerms | null> {
  try {
    const response = await accountsApi("/terms/current");
    return response.ok ? await response.json() as CurrentTerms : null;
  } catch {
    return null;
  }
}

export default async function RegistrationPage() {
  const terms = await currentTerms();
  return (
    <main className="shell">
      <h1>Crie sua conta</h1>
      {terms ? <RegistrationForm terms={terms} /> : (
        <div className="surface message">
          <p>Os termos estão indisponíveis agora. Tente novamente em instantes.</p>
          <form action="/cadastro">
            <button className="button" type="submit">Tentar novamente</button>
          </form>
        </div>
      )}
    </main>
  );
}

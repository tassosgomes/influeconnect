import type { Metadata } from "next";
import { getCurrentTerms } from "../current-terms";
import { GoogleAccess } from "../google-access";
import { getGoogleClientId } from "../google-config";
import { RegistrationForm } from "./registration-form";

export const metadata: Metadata = { title: "Crie sua conta" };

export default async function RegistrationPage() {
  const terms = await getCurrentTerms();
  const clientId = getGoogleClientId();
  const registration = terms ? <RegistrationForm terms={terms} /> : (
    <div className="surface message">
      <p>Os termos estão indisponíveis agora. Tente novamente em instantes.</p>
      <form action="/cadastro">
        <button className="button" type="submit">Tentar novamente</button>
      </form>
    </div>
  );
  return (
    <main className="shell">
      <h1>Crie sua conta</h1>
      {clientId ? <GoogleAccess clientId={clientId}>{registration}</GoogleAccess> : registration}
    </main>
  );
}

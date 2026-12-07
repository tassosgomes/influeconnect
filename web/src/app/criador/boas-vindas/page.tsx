import type { Metadata } from "next";
import { redirect } from "next/navigation";
import { AccountArea } from "../../account-area";
import { EmailConfirmationBanner } from "../../email-confirmation-banner";
import { CreatorFrame, ShowcaseLoadError } from "../creator-frame";
import { getMyShowcase, showcasePath } from "../showcase-api";
import { StartShowcaseForm } from "./start-showcase-form";

export const metadata: Metadata = { title: "Boas-vindas" };

export default function CreatorWelcomePage() {
  return <AccountArea role="creator" renderAccount={async (account, session) => {
    const result = await getMyShowcase(session);
    if (result.kind === "found") redirect(showcasePath);

    if (result.kind === "failed") {
      return <CreatorFrame><ShowcaseLoadError message={result.message} /></CreatorFrame>;
    }

    const firstName = account.name.trim().split(/\s+/, 1)[0];
    return (
      <CreatorFrame>
        <h1>Oi, {firstName}! Vamos montar sua vitrine</h1>
        <p>É nela que o anunciante decide falar com você.</p>
        <section className="creator-card creator-checklist" aria-labelledby="showcase-checklist">
          <h2 id="showcase-checklist">Tenha à mão</h2>
          <ul>
            <li>Uma foto sua</li>
            <li>O @ e o número de seguidores</li>
            <li>O que você oferece e quanto cobra</li>
          </ul>
          <p>Você pode parar no meio. O que salvar fica guardado.</p>
        </section>
        {!account.emailConfirmed && <EmailConfirmationBanner />}
        <StartShowcaseForm />
      </CreatorFrame>
    );
  }} />;
}

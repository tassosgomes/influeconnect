import type { Metadata } from "next";
import Link from "next/link";
import { redirect } from "next/navigation";
import { AccountArea } from "../../../account-area";
import { CreatorFrame, ShowcaseLoadError } from "../../creator-frame";
import { getMyShowcase } from "../../showcase-api";
import { previewPath, showcasePath, welcomePath } from "../../showcase-paths";
import { ShowcaseBottomLink } from "../publication-controls";
import styles from "../publication.module.css";

export const metadata: Metadata = { title: "Vitrine publicada" };

export default function ShowcasePublishedPage() {
  return <AccountArea role="creator" renderAccount={async (_account, session) => {
    const result = await getMyShowcase(session);
    if (result.kind === "missing") redirect(welcomePath);
    if (result.kind === "failed") return <CreatorFrame><ShowcaseLoadError message={result.message} /></CreatorFrame>;
    if (result.showcase.status !== "published") redirect(showcasePath);

    return (
      <CreatorFrame>
        <h1>Sua vitrine está publicada</h1>
        <p>Ela está pronta para os próximos passos.</p>
        <section className={`creator-card ${styles.confirmationCard}`}>
          <h2>O que acontece agora</h2>
          <p>Anunciantes ainda não veem as vitrines. A busca está sendo preparada.</p>
          <p>Antes disso vem a conferência dos seguidores. Até lá, seus números aparecem como &quot;declarado&quot;.</p>
        </section>
        <div className="creator-panel-preview">
          <Link className="text-action auth-link" href={previewPath}>Ver minha vitrine</Link>
        </div>
        <ShowcaseBottomLink href={showcasePath} label="Ir para minha vitrine" />
      </CreatorFrame>
    );
  }} />;
}

import type { Metadata } from "next";
import Link from "next/link";
import { redirect } from "next/navigation";
import { AccountArea } from "../../../account-area";
import { EmailConfirmationBanner } from "../../../email-confirmation-banner";
import { CreatorFrame, ShowcaseLoadError } from "../../creator-frame";
import { getMyShowcase, welcomePath } from "../../showcase-api";
import { networksPath, showcasePath } from "../../showcase-paths";
import { PublishShowcaseButton, ShowcaseBottomLink } from "../publication-controls";
import { followerRangeHelp, missingShowcaseItems } from "../showcase-steps";
import { buildShowcasePreview } from "./preview";
import { ShowcasePreview } from "./showcase-preview";
import styles from "./showcase-preview.module.css";

export const metadata: Metadata = { title: "Prévia da vitrine" };

const missingList = new Intl.ListFormat("pt-BR");

export default function CreatorShowcasePreviewPage() {
  return <AccountArea role="creator" renderAccount={async (account, session) => {
    const result = await getMyShowcase(session);
    if (result.kind === "missing") redirect(welcomePath);
    if (result.kind === "failed") {
      return <CreatorFrame step="Prévia"><ShowcaseLoadError message={result.message} /></CreatorFrame>;
    }

    const showcase = result.showcase;
    const { content, missing } = buildShowcasePreview(showcase);
    const items = missingShowcaseItems(showcase.missing);
    const next = items[0];
    return (
      <CreatorFrame step="Prévia">
        <div className={styles.page}>
          {!content.profile?.publicName && <h1 className="creator-sr-only">Prévia da vitrine</h1>}
          <div className={`${styles.notice} ${missing ? styles.warning : ""}`}>
            <NoticeIcon warning={Boolean(missing)} />
            {missing ? (
              <div>
                <strong>{items.length === 1 ? "Falta 1 item" : `Faltam ${items.length} itens`} para publicar</strong>
                <p>Ainda {items.length === 1 ? "falta" : "faltam"} {missingList.format(missing.labels)}.</p>
                <ul className={styles.missingLinks}>
                  {items.map(item => <li key={item.field}>
                    <Link className="text-action auth-link" href={item.href}>{item.action}</Link>
                  </li>)}
                </ul>
              </div>
            ) : (
              <div>
                <strong>Só você vê esta página</strong>
                <p>É assim que o anunciante vai ver sua vitrine.</p>
              </div>
            )}
          </div>
          {!account.emailConfirmed && <EmailConfirmationBanner publicationEmail={account.email} />}
          {showcase.status !== "published" && !missing && !showcase.followersInRange && (
            <div className={`${styles.notice} ${styles.warning}`}>
              <NoticeIcon warning />
              <div>
                <strong>Seus seguidores estão fora da faixa</strong>
                <p>{followerRangeHelp}</p>
              </div>
            </div>
          )}
          <ShowcasePreview content={content} />
          {showcase.status === "published" ? <ShowcaseBottomLink href={showcasePath} label="Editar vitrine" />
            : next ? <ShowcaseBottomLink href={next.href} label={next.action} />
            : !account.emailConfirmed ? <ShowcaseBottomLink href={showcasePath} label="Voltar à minha vitrine" />
            : showcase.followersInRange ? <PublishShowcaseButton paused={showcase.status === "paused"} />
            : <ShowcaseBottomLink href={networksPath} label="Revisar redes" />}
        </div>
      </CreatorFrame>
    );
  }} />;
}

function NoticeIcon({ warning }: { warning: boolean }) {
  return (
    <svg aria-hidden="true" width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
      {warning ? <path d="M10.3 4.7 2.7 18a2 2 0 0 0 1.7 3h15.2a2 2 0 0 0 1.7-3L13.7 4.7a2 2 0 0 0-3.4 0ZM12 9v4m0 4h.01" /> : (
        <>
          <circle cx="12" cy="12" r="10" />
          <path d="M12 11v5m0-8h.01" />
        </>
      )}
    </svg>
  );
}

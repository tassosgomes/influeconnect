import type { Metadata } from "next";
import Link from "next/link";
import { redirect } from "next/navigation";
import { AccountArea } from "../../../account-area";
import { CreatorFrame, ShowcaseLoadError } from "../../creator-frame";
import { getMyShowcase, welcomePath } from "../../showcase-api";
import { buildShowcasePreview } from "./preview";
import { ShowcasePreview } from "./showcase-preview";
import styles from "./showcase-preview.module.css";

export const metadata: Metadata = { title: "Prévia da vitrine" };

const missingList = new Intl.ListFormat("pt-BR");

export default function CreatorShowcasePreviewPage() {
  return <AccountArea role="creator" renderAccount={async (_account, session) => {
    const result = await getMyShowcase(session);
    if (result.kind === "missing") redirect(welcomePath);
    if (result.kind === "failed") {
      return <CreatorFrame step="Prévia"><ShowcaseLoadError message={result.message} /></CreatorFrame>;
    }

    const { content, missing } = buildShowcasePreview(result.showcase);
    return (
      <CreatorFrame step="Prévia">
        <div className={styles.page}>
          {!content.profile?.publicName && <h1 className="creator-sr-only">Prévia da vitrine</h1>}
          <div className={`${styles.notice} ${missing ? styles.warning : ""}`}>
            <NoticeIcon warning={Boolean(missing)} />
            {missing ? (
              <div>
                <strong>{missing.count === 1 ? "Falta 1 item" : `Faltam ${missing.count} itens`} para publicar</strong>
                <p>Ainda falta {missingList.format(missing.labels)}.</p>
                <Link className="text-action auth-link" href={missing.next.href}>Completar agora</Link>
              </div>
            ) : (
              <div>
                <strong>Só você vê esta página</strong>
                <p>É assim que o anunciante vai ver sua vitrine.</p>
              </div>
            )}
          </div>
          <ShowcasePreview content={content} />
          {missing && (
            <div className="creator-action">
              <div className="creator-action-inner">
                <Link className="button" href={missing.next.href}>Continuar: {missing.next.next}</Link>
              </div>
            </div>
          )}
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

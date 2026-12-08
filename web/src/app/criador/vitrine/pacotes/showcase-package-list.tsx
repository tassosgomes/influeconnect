"use client";

import Link from "next/link";
import { startTransition, useActionState, useEffect, useRef, useState } from "react";
import type { Showcase, ShowcasePackage } from "../../showcase-api";
import { mediaKitPath, packagesPath, showcasePath } from "../../showcase-paths";
import { networkLabels } from "../network-fields.mts";
import { NetworkIcon } from "../network-icon";
import { PublicationDialogActions, usePauseForPublishedMinimum } from "../pause-for-published-minimum";
import { ShowcaseDialog } from "../showcase-dialog";
import dialogStyles from "../unsaved-showcase.module.css";
import { changeShowcasePackage, type PackageActionState } from "./actions";
import { formatPackagePrice } from "./package-price.mts";
import styles from "./showcase-packages.module.css";

const newPackagePath = `${packagesPath}/novo`;

export function ShowcasePackageList({ packages, status }: { packages: ShowcasePackage[]; status: Showcase["status"] }) {
  const [state, action, pending] = useActionState(changeShowcasePackage, {} as PackageActionState);
  const [deleting, setDeleting] = useState<{ item: ShowcasePackage; openedAfter: PackageActionState } | null>(null);
  const [dismissedMinimum, setDismissedMinimum] = useState<PackageActionState>();
  const minimum = state.publishedMinimum && state !== dismissedMinimum;
  const pause = usePauseForPublishedMinimum("packages");
  const heading = useRef<HTMLHeadingElement>(null);
  const dialog = useRef<HTMLDialogElement>(null);
  const trigger = useRef<HTMLElement | null>(null);
  const back = useRef<HTMLButtonElement>(null);
  const empty = packages.length === 0;

  useEffect(() => {
    if (deleting || minimum) {
      if (!dialog.current?.open) dialog.current?.showModal();
      back.current?.focus();
    }
  }, [deleting, minimum]);

  useEffect(() => {
    if (state.updated === "delete") dialog.current?.close();
  }, [state]);

  function closeDialog() {
    setDeleting(null);
    setDismissedMinimum(state);
    pause.clearError();
    const destination = trigger.current?.isConnected ? trigger.current : heading.current;
    destination?.focus();
  }

  function change(id: string, operation: "pause" | "reactivate" | "delete") {
    const form = new FormData();
    form.set("packageId", id);
    form.set("operation", operation);
    startTransition(() => action(form));
  }

  return (
    <>
      <h1 ref={heading} tabIndex={-1}>O que você oferece?</h1>
      <p className={styles.intro}>
        {empty ? "Crie ao menos um pacote para publicar."
          : status === "draft" ? "Até 10 pacotes, com preços de referência. Combine o valor final com o anunciante."
          : "Você pode ter até 10 pacotes. O valor final é combinado direto com o anunciante."}
      </p>
      {state.error && !deleting && <p className={styles.error} role="alert">{state.error}</p>}
      <p role="status" className="creator-sr-only">
        {state.updated && { pause: "Pacote pausado.", reactivate: "Pacote reativado.", delete: "Pacote excluído." }[state.updated]}
      </p>
      {empty ? (
        <div className={styles.empty}>
          <h2>Comece pelo que você mais faz</h2>
          <p>Pode ser 1 Reels, 3 Stories ou um vídeo no TikTok. O preço é uma referência, e o valor final é combinado direto com o anunciante.</p>
        </div>
      ) : (
        <>
          <ul className={styles.list} aria-label="Pacotes da vitrine">
            {packages.map((item) => (
              <PackageRow key={item.id} item={item} pending={pending}
                onChange={(operation, source) => { trigger.current = source; change(item.id, operation); }}
                onDelete={(source) => { trigger.current = source; setDeleting({ item, openedAfter: state }); }} />
            ))}
          </ul>
          {packages.length < 10 && (
            <Link className={styles.add} href={newPackagePath}>
              <svg aria-hidden="true" width="18" height="18" viewBox="0 0 18 18" fill="none" stroke="currentColor" strokeWidth="2">
                <path d="M9 2.5v13m-6.5-6.5h13" />
              </svg>
              Criar pacote
            </Link>
          )}
          {packages.length >= 10 && <p className={styles.limit}>Edite ou exclua um pacote para liberar espaço.</p>}
        </>
      )}
      <div className="creator-action">
        <div className="creator-action-inner">
          {status !== "draft" ? <Link className="button" href={showcasePath}>Voltar para minha vitrine</Link>
            : empty
            ? <Link className="button" href={newPackagePath}>Criar primeiro pacote</Link>
            : <Link className="button" href={mediaKitPath}>Continuar: mídia kit</Link>}
        </div>
      </div>
      <ShowcaseDialog dialog={dialog}
        title={minimum ? "Este é seu único pacote ativo" : `Excluir "${deleting?.item.title ?? ""}"?`}
        description={minimum ? "A vitrine publicada precisa de ao menos um. Crie outro pacote ou pause a vitrine antes."
          : "Não dá para desfazer. Se for só uma pausa, use Pausar."}
        onClose={closeDialog} pending={pending || pause.pending}>
        {minimum ? (
          <PublicationDialogActions back={back} close={() => dialog.current?.close()} pending={pause.pending} error={pause.error}>
            <button type="button" className="button" disabled={pause.pending}
              onClick={() => pause.pause(() => dialog.current?.close())}>{pause.pending ? "Pausando…" : "Pausar vitrine"}</button>
          </PublicationDialogActions>
        ) : (
          <>
            {state.error && deleting && deleting.openedAfter !== state && <p className={styles.error} role="alert">{state.error}</p>}
            <div className={dialogStyles.dialogActions}>
              <button type="button" ref={back} className={dialogStyles.leave} disabled={pending}
                onClick={() => dialog.current?.close()}>Cancelar</button>
              <button type="button" className={dialogStyles.danger} disabled={pending || !deleting}
                onClick={() => { if (deleting) change(deleting.item.id, "delete"); }}>
                {pending ? "Excluindo…" : "Excluir pacote"}
              </button>
            </div>
          </>
        )}
      </ShowcaseDialog>
    </>
  );
}

function PackageRow({ item, pending, onChange, onDelete }: {
  item: ShowcasePackage;
  pending: boolean;
  onChange: (operation: "pause" | "reactivate", source: HTMLElement) => void;
  onDelete: (source: HTMLElement) => void;
}) {
  const details = useRef<HTMLDetailsElement>(null);
  const more = useRef<HTMLElement>(null);
  const paused = item.status === "paused";

  function closeMenu() {
    if (details.current) details.current.open = false;
    more.current?.focus();
  }

  return (
    <li className={paused ? styles.paused : undefined}>
      <div className={styles.rowHeader}>
        <h2>{item.title}</h2>
        <strong className={styles.price} aria-label={`${formatPackagePrice(item.priceInCents)}, preço de referência`}>
          {formatPackagePrice(item.priceInCents)}
        </strong>
      </div>
      <p>{item.description}</p>
      <div className={styles.rowFooter}>
        <span><NetworkIcon network={item.network} />{networkLabels[item.network]}{paused && " · Pausado, fora da vitrine"}</span>
        <details ref={details} className={styles.actions} onBlur={(event) => {
          if (!event.currentTarget.contains(event.relatedTarget)) event.currentTarget.open = false;
        }} onKeyDown={(event) => {
          if (event.key === "Escape" && details.current?.open) {
            event.preventDefault();
            closeMenu();
          }
        }}>
          <summary ref={(node) => { more.current = node; }} aria-label={`Mais ações para ${item.title}`}>
            <svg aria-hidden="true" width="18" height="18" viewBox="0 0 18 18" fill="currentColor">
              <circle cx="9" cy="3" r="1.7" /><circle cx="9" cy="9" r="1.7" /><circle cx="9" cy="15" r="1.7" />
            </svg>
          </summary>
          <div className={styles.actionOptions}>
            <Link href={`${packagesPath}/${item.id}`}>Editar</Link>
            <button type="button" disabled={pending} onClick={() => {
              closeMenu();
              if (more.current) onChange(paused ? "reactivate" : "pause", more.current);
            }}>
              {paused ? "Reativar" : "Pausar"}
            </button>
            <button type="button" disabled={pending} onClick={() => {
              closeMenu();
              if (more.current) onDelete(more.current);
            }}>Excluir</button>
          </div>
        </details>
      </div>
    </li>
  );
}

"use client";

import { useActionState, useRef } from "react";
import Link from "next/link";
import { pauseShowcase, publishShowcase } from "./publication-actions";
import { ShowcaseDialog } from "./showcase-dialog";
import styles from "./publication.module.css";
import dialogStyles from "./unsaved-showcase.module.css";

export function ShowcaseBottomLink({ href, label }: { href: string; label: string }) {
  return (
    <div className="creator-action">
      <div className="creator-action-inner"><Link className="button" href={href}>{label}</Link></div>
    </div>
  );
}

export function PublishShowcaseButton({ paused }: { paused: boolean }) {
  const [error, publish, pending] = useActionState(publishShowcase, "");
  return (
    <form className="creator-action" action={publish}>
      <div className="creator-action-inner">
        {error && <p role="alert" className={styles.error}>{error}</p>}
        <button className="button" type="submit" disabled={pending}>
          {pending ? "Publicando…" : paused ? "Publicar de novo" : "Publicar vitrine"}
        </button>
      </div>
    </form>
  );
}

export function PauseShowcaseButton() {
  const [error, pause, pending] = useActionState(pauseShowcase, "");
  const dialog = useRef<HTMLDialogElement>(null);
  const trigger = useRef<HTMLButtonElement>(null);
  return (
    <>
      <button type="button" ref={trigger} className={styles.secondary}
        onClick={() => dialog.current?.showModal()}>Pausar vitrine</button>
      <ShowcaseDialog dialog={dialog} title="Pausar sua vitrine?" pending={pending}
        description="Ela sai do ar e nada é apagado. Você publica de novo quando quiser."
        onClose={() => trigger.current?.focus()}>
        <form action={pause}>
          {error && <p role="alert" className={styles.error}>{error}</p>}
          <div className={dialogStyles.dialogActions}>
            <button type="button" className={dialogStyles.leave} disabled={pending}
              onClick={() => dialog.current?.close()}>Cancelar</button>
            <button type="submit" className="button" disabled={pending}>{pending ? "Pausando…" : "Pausar"}</button>
          </div>
        </form>
      </ShowcaseDialog>
    </>
  );
}

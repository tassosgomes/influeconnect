"use client";

import { useRouter } from "next/navigation";
import { useEffect, useId, useRef } from "react";
import styles from "./unsaved-showcase.module.css";

export function UnsavedShowcaseDialog({ dirty }: { dirty: boolean }) {
  const titleId = useId();
  const descriptionId = useId();
  const router = useRouter();
  const dialog = useRef<HTMLDialogElement>(null);
  const trigger = useRef<HTMLAnchorElement>(null);
  const continueEditing = useRef<HTMLButtonElement>(null);

  useEffect(() => {
    if (!dirty) return;

    function warnBeforeUnload(event: BeforeUnloadEvent) {
      event.preventDefault();
      event.returnValue = true;
    }

    function confirmLink(event: MouseEvent) {
      if (event.defaultPrevented || event.button !== 0 || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) return;
      const link = event.target instanceof Element ? event.target.closest("a[href]") : null;
      if (!(link instanceof HTMLAnchorElement) || (link.target && link.target !== "_self") || link.hasAttribute("download")) return;
      const destination = new URL(link.href);
      if (destination.origin !== location.origin ||
        (destination.pathname === location.pathname && destination.search === location.search)) return;

      event.preventDefault();
      trigger.current = link;
      dialog.current?.showModal();
      continueEditing.current?.focus();
    }

    window.addEventListener("beforeunload", warnBeforeUnload);
    document.addEventListener("click", confirmLink, { capture: true });
    return () => {
      window.removeEventListener("beforeunload", warnBeforeUnload);
      document.removeEventListener("click", confirmLink, { capture: true });
    };
  }, [dirty]);

  function leave() {
    const link = trigger.current;
    dialog.current?.close();
    if (link) router.push(link.pathname + link.search + link.hash);
  }

  return (
    <dialog ref={dialog} className={styles.dialog} aria-labelledby={titleId}
      aria-describedby={descriptionId} onClose={() => trigger.current?.focus()}>
      <h2 id={titleId}>Sair sem salvar?</h2>
      <p id={descriptionId}>As mudanças desta etapa serão perdidas. O que você já salvou continua.</p>
      <div className={styles.dialogActions}>
        <button type="button" className={styles.leave} onClick={leave}>Sair</button>
        <button className="button" type="button" ref={continueEditing} onClick={() => dialog.current?.close()}>
          Continuar editando
        </button>
      </div>
    </dialog>
  );
}

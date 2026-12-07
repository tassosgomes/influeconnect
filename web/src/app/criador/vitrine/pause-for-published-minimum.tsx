"use client";

import { useState, useTransition, type Ref } from "react";
import { pauseShowcaseHere, type PublicationEditor } from "./publication-actions";
import styles from "./unsaved-showcase.module.css";

export function usePauseForPublishedMinimum(editor: PublicationEditor) {
  const [error, setError] = useState("");
  const [pending, startTransition] = useTransition();

  function pause(onPaused: () => void) {
    setError("");
    startTransition(async () => {
      const message = await pauseShowcaseHere(editor);
      if (message) setError(message);
      else onPaused();
    });
  }

  return { error, pending, pause, clearError: () => setError("") };
}

export function PublicationDialogActions({ back, close, pending, error, children }: {
  back: Ref<HTMLButtonElement>;
  close: () => void;
  pending: boolean;
  error?: string;
  children: React.ReactNode;
}) {
  return (
    <>
      {error && <p role="alert">{error}</p>}
      <div className={styles.dialogActions}>
        <button type="button" ref={back} className={styles.leave} disabled={pending} onClick={close}>Voltar</button>
        {children}
      </div>
    </>
  );
}

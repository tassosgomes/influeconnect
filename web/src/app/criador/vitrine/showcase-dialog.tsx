"use client";

import { useId, type ReactNode, type Ref } from "react";
import styles from "./unsaved-showcase.module.css";

export function ShowcaseDialog({ dialog, title, description, onClose, pending, children }: {
  dialog: Ref<HTMLDialogElement>;
  title: string;
  description: string;
  onClose: () => void;
  pending?: boolean;
  children: ReactNode;
}) {
  const titleId = useId();
  const descriptionId = useId();

  return (
    <dialog ref={dialog} className={styles.dialog} aria-labelledby={titleId} aria-describedby={descriptionId}
      onClose={onClose} onCancel={(event) => { if (pending) event.preventDefault(); }}>
      <h2 id={titleId}>{title}</h2>
      <p id={descriptionId}>{description}</p>
      {children}
    </dialog>
  );
}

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
      onClose={onClose} onCancel={(event) => { if (pending) event.preventDefault(); }}
      onKeyDown={(event) => {
        if (event.key !== "Tab") return;
        const controls = event.currentTarget.querySelectorAll<HTMLElement>("button:enabled, a[href]");
        const first = controls[0];
        const last = controls[controls.length - 1];
        if (event.shiftKey ? event.target === first : event.target === last) {
          event.preventDefault();
          (event.shiftKey ? last : first)?.focus();
        }
      }}>
      <h2 id={titleId}>{title}</h2>
      <p id={descriptionId}>{description}</p>
      {children}
    </dialog>
  );
}

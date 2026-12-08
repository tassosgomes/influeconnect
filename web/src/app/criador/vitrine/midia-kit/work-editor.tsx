import { useEffect, useRef, useState } from "react";
import { UnsavedShowcaseDialog } from "../unsaved-showcase-dialog";
import type { WorkInput } from "./media-kit";
import styles from "./media-kit.module.css";

export type WorkErrors = { url?: string; title?: string };

export function WorkEditor({ isNew, initial, pending, error, fields, audienceDirty, draftMode, onSubmit }: {
  isNew: boolean;
  initial: WorkInput;
  pending: boolean;
  error: string;
  fields: WorkErrors;
  audienceDirty: boolean;
  draftMode: boolean;
  onSubmit: (work: WorkInput) => void;
}) {
  const [work, setWork] = useState(initial);
  const link = useRef<HTMLInputElement>(null);
  const title = useRef<HTMLInputElement>(null);
  useEffect(() => {
    if (fields.title && !fields.url) title.current?.focus();
    else link.current?.focus();
  }, [fields]);

  return (
    <>
      <h1>{isNew ? "Adicione uma publicação" : "Edite a publicação"}</h1>
      {error && <p className={styles.error} role="alert">{error}</p>}
      <form onSubmit={event => {
        event.preventDefault();
        onSubmit(work);
      }}>
        <div className={`${styles.card} ${styles.workFields}`}>
          <label className={styles.field}>
            Link da publicação
            <input ref={link} name="url" inputMode="url" spellCheck={false} autoCapitalize="none"
              value={work.url} onChange={event => setWork({ ...work, url: event.target.value })} readOnly={pending} required maxLength={500} aria-invalid={Boolean(fields.url)}
              aria-describedby={fields.url ? "media-kit-url-error" : undefined} />
            {fields.url && <span id="media-kit-url-error" className={styles.fieldError} role="alert">
              <svg aria-hidden="true" viewBox="0 0 18 18" width="16" height="16" fill="none" stroke="currentColor" strokeWidth="1.8">
                <circle cx="9" cy="9" r="7.5" /><path d="M9 5v4.5m0 2v1.5" />
              </svg>
              <span>{fields.url}</span>
            </span>}
          </label>
          <label className={styles.field}>
            Título
            <input ref={title} name="title" value={work.title}
              onChange={event => setWork({ ...work, title: event.target.value })} readOnly={pending} required aria-invalid={Boolean(fields.title)}
              aria-describedby={fields.title ? "media-kit-title-error" : undefined} />
            {fields.title && <span id="media-kit-title-error" className={styles.error} role="alert">{fields.title}</span>}
          </label>
        </div>
        <div className="creator-action">
          <div className="creator-action-inner">
            <button className="button" type="submit" disabled={pending}>
              {pending ? "Salvando…" : !draftMode ? "Salvar" : isNew ? "Adicionar trabalho" : "Salvar trabalho"}
            </button>
          </div>
        </div>
      </form>
      <UnsavedShowcaseDialog dirty={audienceDirty || work.url !== initial.url || work.title !== initial.title} />
    </>
  );
}

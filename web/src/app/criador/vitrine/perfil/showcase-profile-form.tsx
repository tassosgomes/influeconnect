"use client";

import { useActionState, useEffect, useRef, useState } from "react";
import Link from "next/link";
import { showcasePath } from "../../showcase-paths";
import type { Showcase, ShowcasePhoto as Photo } from "../../showcase-api";
import { ShowcasePhoto } from "../../showcase-photo";
import { PhotoEditor } from "./photo-editor";
import { formats, preparePhoto, type SelectedPhoto } from "./photo-file";
import photoStyles from "./photo-editor.module.css";
import { saveShowcaseProfile, type ProfileFormState } from "./actions";
import { countProfileCharacters } from "./profile-text.mts";
import { UnsavedShowcaseDialog } from "../unsaved-showcase-dialog";
import styles from "./showcase-profile.module.css";

const initialState: ProfileFormState = { kind: "idle" };

export function ShowcaseProfileForm({ showcase }: { showcase: Showcase }) {
  const [publicName, setPublicName] = useState(showcase.publicName ?? "");
  const [bio, setBio] = useState(showcase.bio ?? "");
  const [state, action, pending] = useActionState(saveShowcaseProfile, initialState);
  const [selected, setSelected] = useState<SelectedPhoto | null>(null);
  const [photo, setPhoto] = useState(showcase.photo);
  const [photoError, setPhotoError] = useState("");
  const [preparing, setPreparing] = useState(false);
  const fileInput = useRef<HTMLInputElement>(null);
  const chooser = useRef<HTMLButtonElement>(null);
  const restoreFocus = useRef(false);
  const notice = useRef<HTMLDivElement>(null);
  const dirty = publicName !== (showcase.publicName ?? "") || bio !== (showcase.bio ?? "");
  const nameErrors = state.kind === "error" ? state.fields?.publicName : undefined;
  const bioErrors = state.kind === "error" ? state.fields?.bio : undefined;
  const contact = state.kind === "error" && state.contact;
  const errorCount = Number(Boolean(nameErrors)) + Number(Boolean(bioErrors));
  const published = showcase.status === "published";

  useEffect(() => {
    if (state.kind === "error") notice.current?.focus();
  }, [state]);

  useEffect(() => {
    if (selected) return () => URL.revokeObjectURL(selected.url);
    if (restoreFocus.current) {
      chooser.current?.focus();
      restoreFocus.current = false;
    }
  }, [selected]);

  async function selectPhoto(file: File) {
    setPhotoError("");
    setPreparing(true);
    try {
      setSelected(await preparePhoto(file));
    } catch (error) {
      setPhotoError(error instanceof Error ? error.message : "Não foi possível abrir a foto.");
    } finally {
      setPreparing(false);
    }
  }

  function closeEditor() {
    restoreFocus.current = true;
    setSelected(null);
  }

  function savePhoto(next: Photo) {
    setPhoto(next);
    closeEditor();
  }

  if (selected) {
    return <>
      <PhotoEditor photo={selected} onBack={closeEditor} onSaved={savePhoto} />
      <UnsavedShowcaseDialog dirty />
    </>;
  }

  return (
    <div className="creator-area">
      <header className="creator-header">
        <div className="creator-header-title">
          <Link className="creator-back" href={showcasePath} aria-label="Voltar para minha vitrine">
            <span aria-hidden="true" />
          </Link>
          <span>Perfil</span>
        </div>
      </header>
      <main className="creator-content creator-panel">
    <section className={styles.profile}>
      <h1>Como você quer aparecer?</h1>
      {state.kind === "error" ? (
        <div className={styles.notice} ref={notice} tabIndex={-1}>
          <span aria-hidden="true" className={styles.errorIcon}>!</span>
          <div>
            <strong>{errorCount === 1 ? "Falta 1 ajuste para salvar" : errorCount === 2 ? "Faltam 2 ajustes para salvar" : "Perfil não salvo"}</strong>
            <p>{state.message}</p>
          </div>
        </div>
      ) : (
        <p className={styles.intro}>{published
          ? "Sua vitrine está publicada. A mudança vale assim que você salvar."
          : "É a primeira coisa que o anunciante vê."}</p>
      )}

      <form action={action} aria-busy={pending}>
        <div className={`creator-card ${styles.fields}`}>
          <div className={published ? styles.publishedPicker : photoStyles.picker}>
            {photo ? <ShowcasePhoto photo={photo} size={published ? 96 : 72} /> : (
              <div className={photoStyles.placeholder} aria-hidden="true">
                <svg width="26" height="26" viewBox="0 0 24 24" fill="none" stroke="currentColor"
                  strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
                  <path d="M14 4h-4L8 7H5a2 2 0 0 0-2 2v9a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2V9a2 2 0 0 0-2-2h-3Z" />
                  <circle cx="12" cy="13" r="3" />
                </svg>
              </div>
            )}
            <div>
              <button ref={chooser} type="button" className="auth-link" disabled={pending || preparing}
                onClick={() => fileInput.current?.click()}>
                {preparing ? "Abrindo foto…" : photo ? "Trocar foto" : "Escolher foto"}
              </button>
              <p className={styles.hint}>JPG, PNG ou WebP, até 5 MB e com 400 × 400 ou mais.</p>
            </div>
            <input ref={fileInput} type="file" accept={formats} hidden onChange={(event) => {
              const file = event.currentTarget.files?.[0];
              event.currentTarget.value = "";
              if (file) void selectPhoto(file);
            }} />
          </div>
          {photoError && <p className={styles.fieldError} role="alert">{photoError}</p>}
          <div className={styles.field}>
            <label htmlFor="publicName">Nome público</label>
            <input id="publicName" name="publicName" value={publicName} disabled={pending}
              onChange={(event) => setPublicName(event.target.value)}
              aria-invalid={Boolean(nameErrors)} aria-describedby={nameErrors ? "public-name-errors name-hint" : "name-hint"} />
            <p id="name-hint" className={styles.hint}>
              <span>Pode ser diferente do nome da sua conta.</span>
              <span>{countProfileCharacters(publicName)} de 60</span>
            </p>
            {nameErrors && <FieldErrors id="public-name-errors" messages={nameErrors} contact={contact} />}
          </div>
          <div className={styles.field}>
            <label htmlFor="bio">Sua bio</label>
            <textarea id="bio" name="bio" rows={3} value={bio} disabled={pending}
              onChange={(event) => setBio(event.target.value)}
              aria-invalid={Boolean(bioErrors)} aria-describedby={bioErrors ? "bio-errors bio-hint" : "bio-hint"} />
            {bioErrors && <FieldErrors id="bio-errors" messages={bioErrors} contact={contact} />}
            <p id="bio-hint" className={styles.hint}>
              {countProfileCharacters(bio)} de 300 caracteres. Sem telefone, e-mail ou site.
            </p>
          </div>
        </div>
        <div className="creator-action">
          <div className="creator-action-inner">
            <button className="button" type="submit" disabled={pending}>
              {pending ? "Salvando…" : showcase.status === "draft" ? "Salvar e continuar" : "Salvar"}
            </button>
          </div>
        </div>
      </form>
      <UnsavedShowcaseDialog dirty={dirty} />
    </section>
      </main>
    </div>
  );
}

function FieldErrors({ id, messages, contact }: { id: string; messages: string[]; contact?: boolean }) {
  return (
    <div id={id} className={styles.fieldError}>
      <span aria-hidden="true" className={styles.errorIcon}>!</span>
      <div>
        {messages.map((message) => <span key={message}>{message}{" "}</span>)}
        {contact && <span>O contato é feito pela plataforma.</span>}
      </div>
    </div>
  );
}

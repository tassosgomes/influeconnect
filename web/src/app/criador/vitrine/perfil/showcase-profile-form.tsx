"use client";

import { useActionState, useEffect, useRef, useState } from "react";
import type { Showcase } from "../../showcase-api";
import { saveShowcaseProfile, type ProfileFormState } from "./actions";
import { countProfileCharacters } from "./profile-text.mts";
import { UnsavedShowcaseDialog } from "../unsaved-showcase-dialog";
import styles from "./showcase-profile.module.css";

const initialState: ProfileFormState = { kind: "idle" };

export function ShowcaseProfileForm({ showcase }: { showcase: Showcase }) {
  const [publicName, setPublicName] = useState(showcase.publicName ?? "");
  const [bio, setBio] = useState(showcase.bio ?? "");
  const [state, action, pending] = useActionState(saveShowcaseProfile, initialState);
  const notice = useRef<HTMLDivElement>(null);
  const dirty = publicName !== (showcase.publicName ?? "") || bio !== (showcase.bio ?? "");
  const nameErrors = state.kind === "error" ? state.fields?.publicName : undefined;
  const bioErrors = state.kind === "error" ? state.fields?.bio : undefined;
  const contact = state.kind === "error" && state.contact;
  const errorCount = Number(Boolean(nameErrors)) + Number(Boolean(bioErrors));

  useEffect(() => {
    if (state.kind === "error") notice.current?.focus();
  }, [state]);

  return (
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
      ) : <p className={styles.intro}>É a primeira coisa que o anunciante vê.</p>}

      <form action={action} aria-busy={pending}>
        <div className={`creator-card ${styles.fields}`}>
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

"use client";

import Link from "next/link";
import { useActionState, useEffect, useRef, useState } from "react";
import type { LinkedNetwork, ShowcasePackage } from "../../showcase-api";
import { networksPath } from "../../showcase-paths";
import { networkLabels } from "../network-fields.mts";
import { countGraphemes } from "../perfil/grapheme-count.mts";
import { UnsavedShowcaseDialog } from "../unsaved-showcase-dialog";
import { saveShowcasePackage, type PackageFormState } from "./actions";
import { formatPackagePrice, parsePackagePrice } from "./package-price.mts";
import styles from "./showcase-packages.module.css";

export function ShowcasePackageForm({ networks, item, draft }: { networks: LinkedNetwork[]; item?: ShowcasePackage; draft: boolean }) {
  const [state, action, pending] = useActionState(saveShowcasePackage.bind(null, item?.id ?? null), {} as PackageFormState);
  const initialTitle = item?.title ?? "";
  const initialNetwork = item?.network ?? networks[0]?.network ?? "";
  const initialDescription = item?.description ?? "";
  const initialPrice = item ? formatPackagePrice(item.priceInCents) : "";
  const [title, setTitle] = useState(initialTitle);
  const [network, setNetwork] = useState<string>(initialNetwork);
  const [description, setDescription] = useState(initialDescription);
  const [price, setPrice] = useState(initialPrice);
  const form = useRef<HTMLFormElement>(null);
  const fields = state.fields;
  const dirty = title !== initialTitle || network !== initialNetwork ||
    description !== initialDescription || priceValue(price) !== priceValue(initialPrice);

  useEffect(() => {
    form.current?.querySelector<HTMLElement>('[aria-invalid="true"], [role="alert"]')?.focus();
  }, [state]);

  if (networks.length === 0) {
    return (
      <>
        <h1>Monte um pacote</h1>
        <p>Vincule ao menos uma rede à sua vitrine para criar um pacote.</p>
        <div className="creator-action"><div className="creator-action-inner">
          <Link className="button" href={networksPath}>Vincular uma rede</Link>
        </div></div>
      </>
    );
  }

  return (
    <>
      <h1>{item ? "Edite seu pacote" : "Monte um pacote"}</h1>
      <form ref={form} action={action} aria-busy={pending}>
        {state.error && !Object.keys(fields ?? {}).length && (
          <p className={styles.error} role="alert" tabIndex={-1}>{state.error}</p>
        )}
        <div className={styles.fields}>
          <div>
            <label htmlFor="package-title">O que é?</label>
            <input id="package-title" name="title" value={title} onChange={(event) => setTitle(event.target.value)}
              aria-invalid={Boolean(fields?.title)} aria-describedby={fields?.title ? "package-title-error" : undefined}
              disabled={pending} />
            <FieldError id="package-title-error" error={fields?.title} />
          </div>
          <div>
            <label htmlFor="package-network">Onde você publica</label>
            <select id="package-network" name="network" value={network} onChange={(event) => setNetwork(event.target.value)}
              aria-invalid={Boolean(fields?.network)} aria-describedby={fields?.network ? "package-network-error" : undefined}
              disabled={pending}>
              {networks.map(({ network: linked }) => <option key={linked} value={linked}>{networkLabels[linked]}</option>)}
            </select>
            <FieldError id="package-network-error" error={fields?.network} />
          </div>
          <div>
            <label htmlFor="package-description">O que está incluído</label>
            <textarea id="package-description" name="description" value={description} rows={3}
              onChange={(event) => setDescription(event.target.value)} aria-invalid={Boolean(fields?.description)}
              aria-describedby={fields?.description ? "package-description-hint package-description-error" : "package-description-hint"}
              disabled={pending} />
            <p className={styles.hint} id="package-description-hint">
              {countGraphemes(description)} de 500 caracteres. Sem telefone, e-mail ou site.
            </p>
            <FieldError id="package-description-error" error={fields?.description} />
          </div>
          <div>
            <label htmlFor="package-price">Quanto você cobra?</label>
            <input id="package-price" className={styles.priceInput} name="price" inputMode="decimal" value={price}
              onChange={(event) => setPrice(event.target.value)} aria-invalid={Boolean(fields?.priceInCents)}
              aria-describedby={fields?.priceInCents ? "package-price-error" : "package-price-hint"} disabled={pending} />
            {fields?.priceInCents
              ? <FieldError id="package-price-error" error={fields.priceInCents} />
              : <p className={styles.hint} id="package-price-hint">Preço de referência. Você combina o valor final.</p>}
          </div>
        </div>
        {!item && (
          <aside className={styles.advertising}>
            <InfoIcon />
            <div>
              <strong>Avise que é publicidade</strong>
              <p>Todo conteúdo pago precisa ser identificado, por exemplo com #publi.</p>
            </div>
          </aside>
        )}
        <div className="creator-action">
          <div className="creator-action-inner">
            <button type="submit" className="button" disabled={pending}>{pending ? "Salvando…" : draft ? "Salvar pacote" : "Salvar"}</button>
          </div>
        </div>
      </form>
      <UnsavedShowcaseDialog dirty={dirty} />
    </>
  );
}

function priceValue(value: string) {
  return parsePackagePrice(value) ?? value;
}

function FieldError({ id, error }: { id: string; error?: string[] }) {
  return error && <p className={styles.error} id={id}><InfoIcon />{error.join(" ")}</p>;
}

function InfoIcon() {
  return (
    <svg aria-hidden="true" width="20" height="20" viewBox="0 0 20 20" fill="none" stroke="currentColor" strokeWidth="1.75">
      <circle cx="10" cy="10" r="8" /><path d="M10 9v5m0-8v1" />
    </svg>
  );
}

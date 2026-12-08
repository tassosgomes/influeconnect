"use client";

import { startTransition, useActionState, useEffect, useRef, useState, type FormEvent } from "react";
import type { MunicipalityCatalog, RegionOption } from "../../../region-options";
import { useMunicipalities } from "../../../use-municipalities";
import type { Niche, Showcase } from "../../showcase-api";
import { UnsavedShowcaseDialog } from "../unsaved-showcase-dialog";
import { saveShowcasePositioning } from "./actions";
import styles from "./showcase-positioning.module.css";

const maxNiches = 3;

export function ShowcasePositioningForm({ showcase, states, niches, initialMunicipalities }: {
  showcase: Showcase;
  states: RegionOption[];
  niches: Niche[];
  initialMunicipalities: MunicipalityCatalog | null;
}) {
  const [stateCode, setStateCode] = useState(showcase.baseCity?.stateCode ?? "");
  const [city, setCity] = useState(showcase.baseCity?.code ?? "");
  const [selected, setSelected] = useState(() => showcase.niches.map(({ id }) => id));
  const [main, setMain] = useState(showcase.niches.length > 1 ? showcase.mainNicheId ?? "" : "");
  const effectiveMain = selected.length === 1 ? selected[0] : main;
  const [result, submit, pending] = useActionState(saveShowcasePositioning, {});
  const feedback = useRef<HTMLParagraphElement>(null);
  const municipalities = useMunicipalities(stateCode, initialMunicipalities);
  const options = [...niches, ...showcase.niches.filter((saved) => !niches.some(({ id }) => id === saved.id))];
  const atLimit = selected.length === maxNiches;
  const dirty = stateCode !== (showcase.baseCity?.stateCode ?? "") || city !== (showcase.baseCity?.code ?? "") ||
    effectiveMain !== (showcase.mainNicheId ?? "") || selected.length !== showcase.niches.length ||
    showcase.niches.some(({ id }) => !selected.includes(id));

  useEffect(() => {
    if (result.error) feedback.current?.focus();
  }, [result]);

  function toggleNiche(id: string, checked: boolean) {
    const next = checked ? [...selected, id] : selected.filter((niche) => niche !== id);
    if (next.length > maxNiches) return;
    setSelected(next);
    if (next.length < 2 || !next.includes(main)) setMain("");
  }

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const fields = new FormData(event.currentTarget);
    // Keep the native selects in sync with the draft when validation returns an error.
    startTransition(() => submit(fields));
  }

  return (
    <>
      <h1>De onde e sobre o quê você fala?</h1>
      <form action={submit} onSubmit={handleSubmit} className={styles.form} aria-busy={pending}>
        {result.error && <p className="error-summary" role="alert" tabIndex={-1} ref={feedback}>{result.error}</p>}
        <div className={styles.card}>
          <label>
            Estado
            <select value={stateCode} required disabled={pending} onChange={(event) => {
              setStateCode(event.target.value);
              setCity("");
            }}>
              <option value="" disabled>Selecione o estado</option>
              {states.map(({ code, name }) => <option key={code} value={code}>{name} ({code})</option>)}
            </select>
          </label>
          <label>
            Cidade
            <select name="municipalityCode" value={city} onChange={(event) => setCity(event.target.value)}
              required disabled={pending || !municipalities.data?.length}
              aria-invalid={result.field === "municipalityCode"} aria-describedby="base-city-hint">
              <option value="" disabled>Selecione a cidade</option>
              {municipalities.data?.map(({ code, name }) => <option key={code} value={code}>{name}</option>)}
            </select>
          </label>
          <p id="base-city-hint" className={styles.hint}>A cidade de onde você atua.</p>
          {municipalities.loading && <p role="status" className={styles.hint}>Carregando cidades…</p>}
          {municipalities.error && (
            <div role="alert" className="error-summary">
              Não foi possível carregar as cidades.{" "}
              <button type="button" className="text-action auth-link" onClick={municipalities.retry}>Tentar novamente</button>
            </div>
          )}
        </div>

        <section className={styles.card} aria-labelledby="niches-title">
          <h2 id="niches-title">Escolha até 3 nichos</h2>
          <div className={styles.chips} role="group" aria-labelledby="niches-title" aria-describedby="niches-limit"
            data-invalid={result.field === "nicheIds"}>
            {options.map(({ id, name }) => {
              const checked = selected.includes(id);
              return (
                <label className={styles.chip} key={id}>
                  <input name="nicheIds" type="checkbox" value={id} checked={checked}
                    disabled={pending || (atLimit && !checked)}
                    onChange={(event) => toggleNiche(id, event.target.checked)} />
                  {checked && <span className={styles.check} aria-hidden="true" />}
                  <span>{name}</span>
                  {checked && effectiveMain === id && <small>principal</small>}
                </label>
              );
            })}
          </div>
          <p className={styles.hint} id="niches-limit" role="status">
            {atLimit ? "Você já escolheu 3. Para trocar, desmarque um." : "Escolha de um a três nichos."}
          </p>
          {selected.length > 1 && (
            <>
              <label>
                Qual é o principal?
                <select name="mainNicheId" value={main} disabled={pending}
                  onChange={(event) => setMain(event.target.value)}
                  aria-invalid={result.field === "mainNicheId"} aria-describedby="main-niche-hint">
                  <option value="" disabled>Selecione o principal</option>
                  {options.filter(({ id }) => selected.includes(id)).map(({ id, name }) =>
                    <option key={id} value={id}>{name}</option>)}
                </select>
              </label>
              <p className={styles.hint} id="main-niche-hint">Aparece primeiro na sua vitrine.</p>
            </>
          )}
        </section>
        <div className={`creator-action ${styles.action}`}>
          <div className="creator-action-inner">
            <button className="button" disabled={pending || !city || !municipalities.data?.length} type="submit">
              {pending ? "Salvando…" : showcase.status === "draft" ? "Salvar e continuar" : "Salvar"}
            </button>
          </div>
        </div>
        <UnsavedShowcaseDialog dirty={dirty} />
      </form>
    </>
  );
}

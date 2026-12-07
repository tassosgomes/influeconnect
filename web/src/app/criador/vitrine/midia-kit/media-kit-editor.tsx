"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useEffect, useRef, useState } from "react";
import type { RegionOption } from "../../../region-options";
import { CreatorFrame } from "../../creator-frame";
import { previewPath, showcasePath } from "../../showcase-paths";
import { UnsavedShowcaseDialog } from "../unsaved-showcase-dialog";
import { saveShowcaseMediaKit } from "./actions";
import { AudienceEditor } from "./audience-editor";
import { emptyAudience, maxWorks, type Audience, type MediaKit, type WorkInput } from "./media-kit";
import { WorkEditor, type WorkErrors } from "./work-editor";
import { WorkRow } from "./work-row";
import styles from "./media-kit.module.css";

type Candidate = WorkInput & { key: number };
type Editing = { key: number; initial: WorkInput; isNew: boolean };

export function MediaKitEditor({ initial, states, draftMode }: {
  initial: MediaKit; states: RegionOption[] | null; draftMode: boolean;
}) {
  const router = useRouter();
  const [saved, setSaved] = useState(() => ({
    rows: initial.works.map((work, key) => ({ ...work, key })),
    audience: initial.audience,
  }));
  const [draft, setDraft] = useState(initial.audience ?? emptyAudience);
  const [showAudience, setShowAudience] = useState(initial.audience !== null || initial.works.length > 0);
  const [editing, setEditing] = useState<Editing | null>(null);
  const [pending, setPending] = useState(false);
  const [error, setError] = useState("");
  const [workErrors, setWorkErrors] = useState<WorkErrors>({});
  const [announcement, setAnnouncement] = useState("");
  const nextKey = useRef(initial.works.length);
  const inFlight = useRef(false);
  const focusTarget = useRef<number | "add" | null>(null);
  const triggers = useRef(new Map<number, HTMLElement>());
  const add = useRef<HTMLButtonElement>(null);

  const { rows, audience } = saved;
  const showAudienceFields = showAudience || rows.length > 0;
  const savedAudience = audience ?? emptyAudience;
  const audienceDirty = draft.predominantGender !== savedAudience.predominantGender
    || draft.ageRanges.length !== savedAudience.ageRanges.length
    || draft.ageRanges.some(age => !savedAudience.ageRanges.includes(age))
    || draft.municipalities.length !== savedAudience.municipalities.length
    || draft.municipalities.some(city => !savedAudience.municipalities.some(saved => saved.code === city.code));

  useEffect(() => {
    if (editing || pending || focusTarget.current === null) return;
    const hit = focusTarget.current;
    focusTarget.current = null;
    (hit === "add" ? add.current : triggers.current.get(hit))?.focus();
  }, [editing, pending, rows]);

  async function persist(
    works: Candidate[],
    audience: Audience | null,
    onSaved: (value: MediaKit) => void,
    index?: number,
    nextPath?: string,
  ) {
    if (inFlight.current) return;
    inFlight.current = true;
    setPending(true);
    setError("");
    setWorkErrors({});
    setAnnouncement("");

    try {
      const result = await saveShowcaseMediaKit(works.map(({ title, url }) => ({ title, url })), audience);
      if ("value" in result) {
        setSaved({
          rows: result.value.works.map((work, position) => ({ ...work, key: works[position].key })),
          audience: result.value.audience,
        });
        onSaved(result.value);
        if (result.returnToPanel) router.push(showcasePath);
        else if (nextPath) router.push(nextPath);
        return;
      }

      const url = result.fields?.[`works[${index}].url`]?.[0];
      const title = result.fields?.[`works[${index}].title`]?.[0];
      if (url || title) {
        const submittedUrl = index === undefined ? "" : works[index].url.trim();
        const profileLink = /^(?:https?:\/\/)?(?:www\.)?(?:instagram\.com\/[\w.]+|tiktok\.com\/@[\w.]+)\/?(?:[?#]|$)/i.test(submittedUrl);
        const linkError = result.unsupportedLink
          ? `${profileLink ? "Este é o link de um perfil. " : ""}Cole o de uma publicação, como instagram.com/reel/... ou tiktok.com/@voce/video/...`
          : url;
        setWorkErrors({ title, url: linkError });
      } else {
        setError(result.error);
      }
    } catch {
      setError("Não foi possível salvar o mídia kit. Tente novamente.");
    } finally {
      inFlight.current = false;
      setPending(false);
    }
  }

  function openEditor(key?: number) {
    const work = rows.find(row => row.key === key);
    setError("");
    setWorkErrors({});
    setEditing(work ? { key: work.key, initial: work, isNew: false }
      : { key: nextKey.current++, initial: { url: "", title: "" }, isNew: true });
  }

  function closeEditor(target: number | "add") {
    if (inFlight.current) return;
    setError("");
    focusTarget.current = target;
    setEditing(null);
  }

  function submitWork(work: WorkInput) {
    if (!editing) return;
    const index = editing.isNew ? rows.length : rows.findIndex(row => row.key === editing.key);
    const works: Candidate[] = [...rows];
    works[index] = { ...work, key: editing.key };
    void persist(works, audience, () => {
      focusTarget.current = editing.key;
      setEditing(null);
      setAnnouncement(editing.isNew ? "Trabalho adicionado." : "Trabalho atualizado.");
    }, index);
  }

  function move(index: number, direction: -1 | 1) {
    const to = index + direction;
    if (to < 0 || to >= rows.length) return;
    const work = rows[index];
    const works = [...rows];
    [works[index], works[to]] = [works[to], works[index]];
    void persist(works, audience, () => {
      focusTarget.current = work.key;
      setAnnouncement(`${work.title}: posição ${to + 1} de ${works.length}.`);
    });
  }

  function remove(index: number) {
    const works = rows.filter((_, position) => position !== index);
    void persist(works, audience, () => {
      focusTarget.current = works[index]?.key ?? works.at(-1)?.key ?? "add";
      setAnnouncement("Trabalho excluído.");
    });
  }

  function saveAudience() {
    void persist(rows, draft, value => {
      setDraft(value.audience ?? emptyAudience);
      setAnnouncement("Público salvo.");
    }, undefined, draftMode ? previewPath : undefined);
  }

  if (editing) {
    return <CreatorFrame step={editing.isNew ? "Novo trabalho" : "Editar trabalho"}
      back={{ label: "Voltar ao mídia kit", onClick: () => closeEditor(editing.isNew ? "add" : editing.key) }}>
      <WorkEditor draftMode={draftMode} isNew={editing.isNew} initial={editing.initial} pending={pending} error={error}
        fields={workErrors} audienceDirty={audienceDirty} onSubmit={submitWork} />
    </CreatorFrame>;
  }

  return (
    <CreatorFrame step="Mídia kit">
      <h1>Mostre seu trabalho</h1>
      <p>É opcional. {rows.length ? "Quem mostra exemplos facilita a decisão do anunciante."
        : "Você pode publicar sem isso e voltar depois."}</p>
      {error && <p role="alert" className={styles.error}>{error}</p>}
      <p className="creator-sr-only" role="status">{announcement}</p>

      <section className={styles.card} aria-labelledby="media-kit-works">
        <h2 id="media-kit-works">Trabalhos</h2>
        {rows.length ? (
          <ol className={styles.works}>
            {rows.map((work, index) => (
              <WorkRow key={work.key} work={work} first={index === 0} last={index === rows.length - 1}
                pending={pending} onMove={direction => move(index, direction)}
                onEdit={() => openEditor(work.key)} onRemove={() => remove(index)}
                register={node => { if (node) triggers.current.set(work.key, node); else triggers.current.delete(work.key); }} />
            ))}
          </ol>
        ) : <p>Cole o link de até 6 publicações suas do Instagram ou do TikTok.</p>}
      </section>

      {showAudienceFields && rows.length < maxWorks && (
        <button className={`${styles.secondary} ${styles.add}`} ref={add} type="button" disabled={pending} onClick={() => openEditor()}>
          <svg aria-hidden="true" width="18" height="18" viewBox="0 0 18 18" fill="none" stroke="currentColor" strokeWidth="2">
            <path d="M9 2.5v13m-6.5-6.5h13" />
          </svg>
          Adicionar trabalho
        </button>
      )}
      {rows.length >= maxWorks && <p className={styles.limit}>Para incluir outro trabalho, troque um dos seis atuais.</p>}

      <section className={styles.card} aria-labelledby="media-kit-audience">
        <h2 id="media-kit-audience">Quem acompanha você?</h2>
        {showAudienceFields ? <AudienceEditor draft={draft} onChange={setDraft} states={states} pending={pending} />
          : <>
            <p>Conte a idade, o gênero e as cidades de quem segue você.</p>
            <button type="button" className={styles.secondary} onClick={() => setShowAudience(true)}>Informar meu público</button>
          </>}
      </section>

      {!showAudienceFields && <Link href={showcasePath} className={styles.skip}>Pular por enquanto</Link>}
      <div className="creator-action">
        <div className="creator-action-inner">
          {showAudienceFields
            ? <button className="button" type="button" onClick={saveAudience} disabled={pending}>
              {pending ? "Salvando…" : draftMode ? "Salvar e ver prévia" : "Salvar"}
            </button>
            : <button type="button" className="button" ref={add} onClick={() => openEditor()}>Adicionar trabalho</button>}
        </div>
      </div>
      <UnsavedShowcaseDialog dirty={audienceDirty} />
    </CreatorFrame>
  );
}

"use client";

import { useEffect, useRef, useState, type KeyboardEvent, type PointerEvent } from "react";
import type { ShowcasePhoto } from "../../showcase-api";
import { applyShowcasePhoto, authorizeShowcasePhoto } from "./photo-actions";
import { fitCrop, initialCrop, minimumSide, zoomCrop, type PhotoCrop } from "./photo-crop.mts";
import { uploadPhoto, type SelectedPhoto } from "./photo-file";
import styles from "./photo-editor.module.css";

const directions = [
  { key: "ArrowLeft", label: "Mover para a esquerda", x: 1, y: 0 },
  { key: "ArrowUp", label: "Mover para cima", x: 0, y: 1 },
  { key: "ArrowDown", label: "Mover para baixo", x: 0, y: -1 },
  { key: "ArrowRight", label: "Mover para a direita", x: -1, y: 0 },
] as const;

type Progress = { label: string; percent?: number };

export function PhotoEditor({ photo, onBack, onSaved }: {
  photo: SelectedPhoto; onBack: () => void; onSaved: (photo: ShowcasePhoto) => void;
}) {
  const [crop, setCrop] = useState(() => initialCrop(photo));
  const [progress, setProgress] = useState<Progress | null>(null);
  const [error, setError] = useState("");
  const title = useRef<HTMLHeadingElement>(null);
  const drag = useRef<{ id: number; x: number; y: number; crop: PhotoCrop } | null>(null);

  useEffect(() => title.current?.focus(), []);

  function move(x: number, y: number) {
    setCrop((current) => {
      const step = Math.max(1, Math.round(current.size / 30));
      return fitCrop(photo, { ...current, x: current.x + x * step, y: current.y + y * step });
    });
  }

  function moveByKey(event: KeyboardEvent<HTMLButtonElement>) {
    const direction = directions.find(({ key }) => key === event.key);
    if (!direction || progress) return;
    event.preventDefault();
    move(direction.x, direction.y);
  }

  function startDrag(event: PointerEvent<HTMLDivElement>) {
    if (progress || event.button !== 0) return;
    event.currentTarget.setPointerCapture(event.pointerId);
    drag.current = { id: event.pointerId, x: event.clientX, y: event.clientY, crop };
  }

  function dragPhoto(event: PointerEvent<HTMLDivElement>) {
    const start = drag.current;
    if (!start || start.id !== event.pointerId) return;
    const unit = start.crop.size / event.currentTarget.clientWidth;
    setCrop(fitCrop(photo, {
      ...start.crop,
      x: start.crop.x - (event.clientX - start.x) * unit,
      y: start.crop.y - (event.clientY - start.y) * unit,
    }));
  }

  async function save() {
    setError("");
    setProgress({ label: "Preparando envio…" });
    try {
      const authorization = await authorizeShowcasePhoto(photo.file.type, photo.file.size);
      if (!authorization.ok) return setError(authorization.message);

      const { uploadId, uploadUrl, headers } = authorization.value;
      setProgress({ label: "Enviando foto…", percent: 0 });
      const uploaded = await uploadPhoto(photo.file, uploadUrl, headers,
        (percent) => setProgress({ label: "Enviando foto…", percent }));
      if (!uploaded) return setError("Não foi possível enviar a foto. Confira sua conexão.");

      setProgress({ label: "Aplicando o ajuste…" });
      const saved = await applyShowcasePhoto(uploadId, crop);
      if (!saved.ok) return setError(saved.message);
      onSaved(saved.value);
    } catch {
      setError("Não foi possível salvar a foto. Tente de novo.");
    } finally {
      setProgress(null);
    }
  }

  const scale = 100 / crop.size;
  return (
    <div className="creator-area">
      <header className="creator-header">
        <div className="creator-header-title">
          <button className={`creator-back ${styles.back}`} onClick={onBack} disabled={Boolean(progress)}
            type="button" aria-label="Voltar para o perfil"><span aria-hidden="true" /></button>
          <span>Ajustar foto</span>
        </div>
      </header>
      <main className={`creator-content creator-panel ${styles.editor}`}>
        <h1 ref={title} tabIndex={-1}>Deixe o rosto no centro</h1>
        <p className={styles.intro}>O quadrado inteiro aparece na vitrine. O círculo é a miniatura.</p>
        <div className={styles.canvas} onPointerDown={startDrag} onPointerMove={dragPhoto}
          onLostPointerCapture={() => { drag.current = null; }}>
          {/* eslint-disable-next-line @next/next/no-img-element */}
          <img src={photo.url} alt="" draggable={false} style={{
            width: `${photo.width * scale}%`, height: `${photo.height * scale}%`,
            left: `${-crop.x * scale}%`, top: `${-crop.y * scale}%`,
          }} />
          <div className={styles.circle} aria-hidden="true" />
        </div>
        <fieldset className={styles.cropGroup} aria-describedby="crop-help">
          <legend className="creator-sr-only">Enquadramento da foto</legend>
          <div className={styles.controls}>
            {directions.map(({ key, label, x, y }) => <button key={key} type="button" data-direction={key}
              aria-label={label} onClick={() => move(x, y)} onKeyDown={moveByKey} disabled={Boolean(progress)}>
              <span aria-hidden="true" />
            </button>)}
          </div>
          <div className={styles.controls}>
            <button type="button" onClick={() => setCrop((current) => zoomCrop(photo, current, current.size * .1))}
              onKeyDown={moveByKey}
              disabled={Boolean(progress) || crop.size === Math.min(photo.width, photo.height)}>Diminuir</button>
            <button type="button" onClick={() => setCrop((current) => zoomCrop(photo, current, -current.size * .1))}
              onKeyDown={moveByKey}
              disabled={Boolean(progress) || crop.size === minimumSide}>Aumentar</button>
          </div>
        </fieldset>
        <p id="crop-help" className={styles.hint}>Arraste a foto, use os botões ou as setas do teclado.</p>
        {error && <p className={styles.error} role="alert">{error}</p>}
        <div className="creator-action">
          <div className="creator-action-inner">
            {progress?.percent !== undefined &&
              <progress aria-label="Progresso do envio" value={progress.percent} max={100} />}
            {progress && <span className="creator-sr-only" role="status">{progress.label}</span>}
            <button type="button" className="button" disabled={Boolean(progress)} onClick={save}>
              {progress?.label ?? (error ? "Tentar de novo" : "Usar esta foto")}
            </button>
          </div>
        </div>
      </main>
    </div>
  );
}

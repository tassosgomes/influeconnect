import { useRef } from "react";
import { NetworkIcon } from "../network-icon";
import type { Work } from "./media-kit";
import styles from "./media-kit.module.css";

export function WorkRow({ work, first, last, pending, onMove, onEdit, onRemove, register }: {
  work: Work;
  first: boolean;
  last: boolean;
  pending: boolean;
  onMove: (direction: -1 | 1) => void;
  onEdit: () => void;
  onRemove: () => void;
  register: (node: HTMLElement | null) => void;
}) {
  const details = useRef<HTMLDetailsElement>(null);
  const trigger = useRef<HTMLElement | null>(null);

  function closeMenu() {
    if (details.current) details.current.open = false;
    trigger.current?.focus();
  }

  return (
    <li className={styles.work}>
      <span className={styles.network}><NetworkIcon network={work.network} /></span>
      <div>
        <strong>{work.title}</strong>
        <p>{work.url.replace(/^https:\/\/(?:www\.)?/, "")}</p>
      </div>
      <details className={styles.details} ref={details} onBlur={event => {
        if (!event.currentTarget.contains(event.relatedTarget)) event.currentTarget.open = false;
      }} onKeyDown={event => {
        if (event.key === "Escape" && details.current?.open) {
          event.preventDefault();
          closeMenu();
        } else if (event.key === "ArrowDown" || event.key === "ArrowUp") {
          event.preventDefault();
          event.currentTarget.open = true;
          const options = Array.from(event.currentTarget.querySelectorAll<HTMLButtonElement>("button:enabled"));
          const direction = event.key === "ArrowDown" ? 1 : -1;
          const current = options.findIndex(option => option === event.target);
          const cursor = current === -1 && direction === -1 ? 0 : current;
          options[(cursor + direction + options.length) % options.length]?.focus();
        }
      }}>
        <summary aria-label={`Mais ações para ${work.title}`} ref={node => { trigger.current = node; register(node); }}>
          <svg aria-hidden="true" width="18" height="18" viewBox="0 0 18 18" fill="currentColor">
            <circle cx="9" cy="3" r="1.7" /><circle cx="9" cy="9" r="1.7" /><circle cx="9" cy="15" r="1.7" />
          </svg>
        </summary>
        <div className={styles.menu}>
          <button type="button" disabled={pending || first} onClick={() => { closeMenu(); onMove(-1); }}>Mover para cima</button>
          <button type="button" disabled={pending || last} onClick={() => { closeMenu(); onMove(1); }}>Mover para baixo</button>
          <button type="button" disabled={pending} onClick={() => { closeMenu(); onEdit(); }}>Editar</button>
          <button type="button" disabled={pending} onClick={() => { closeMenu(); onRemove(); }}>Excluir</button>
        </div>
      </details>
    </li>
  );
}

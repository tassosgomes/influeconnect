import type { ReactNode } from "react";
import styles from "./publication.module.css";

export function FollowerRangeNotice({ title, children }: { title: string; children: ReactNode }) {
  return (
    <div className={styles.rangeNotice}>
      <svg aria-hidden="true" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2"
        strokeLinecap="round" strokeLinejoin="round">
        <path d="M10.3 3.9 2.5 17.5a2 2 0 0 0 1.7 3h15.6a2 2 0 0 0 1.7-3L13.7 3.9a2 2 0 0 0-3.4 0Z" />
        <path d="M12 9v4m0 3h.01" />
      </svg>
      <div>
        <strong>{title}</strong>
        {children}
      </div>
    </div>
  );
}

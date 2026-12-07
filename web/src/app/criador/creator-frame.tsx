import Link from "next/link";
import type { ReactNode } from "react";
import { SignOutForm } from "../sign-out-form";

export function CreatorFrame({ panel, children }: { panel?: true; children: ReactNode }) {
  return (
    <div className="creator-area">
      <header className="creator-header">
        {panel ? (
          <div className="creator-header-title">
            <Link className="creator-back" href="/" aria-label="Voltar para o início">
              <span aria-hidden="true" />
            </Link>
            <span>Minha vitrine</span>
          </div>
        ) : (
          <Link className="wordmark" href="/">InflueConnect</Link>
        )}
        <SignOutForm />
      </header>
      <main className={panel ? "creator-content creator-panel" : "creator-content"}>{children}</main>
    </div>
  );
}

export function ShowcaseLoadError({ message }: { message: string }) {
  return (
    <>
      <h1>Vitrine indisponível</h1>
      <p role="alert">{message}</p>
    </>
  );
}

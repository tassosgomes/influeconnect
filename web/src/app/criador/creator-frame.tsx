import Link from "next/link";
import type { ReactNode } from "react";
import { SignOutForm } from "../sign-out-form";
import { showcasePath } from "./showcase-api";

export function CreatorFrame({ panel, step, back, children }: {
  panel?: true;
  step?: string;
  back?: { href: string; label: string };
  children: ReactNode;
}) {
  const title = step ?? (panel ? "Minha vitrine" : null);
  return (
    <div className="creator-area">
      <header className="creator-header">
        {title ? (
          <div className="creator-header-title">
            <Link className="creator-back" href={back?.href ?? (step ? showcasePath : "/")}
              aria-label={back?.label ?? (step ? "Voltar para minha vitrine" : "Voltar para o início")}>
              <span aria-hidden="true" />
            </Link>
            <span>{title}</span>
          </div>
        ) : (
          <Link className="wordmark" href="/">InflueConnect</Link>
        )}
        {!step && <SignOutForm />}
      </header>
      <main className={title ? "creator-content creator-panel" : "creator-content"}>{children}</main>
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

import Link from "next/link";
import type { ReactNode } from "react";
import { SignOutForm } from "../sign-out-form";
import { showcasePath } from "./showcase-paths";

export function CreatorFrame({ panel, step, back, hideSignOut, children }: {
  panel?: true;
  step?: string;
  hideSignOut?: boolean;
  back?: { href: string; label: string } | { onClick: () => void; label: string };
  children: ReactNode;
}) {
  const title = step ?? (panel ? "Minha vitrine" : null);
  return (
    <div className="creator-area">
      <header className="creator-header">
        {title ? (
          <div className="creator-header-title">
            {back && "onClick" in back ? (
              <button className="creator-back creator-back-button" type="button" aria-label={back.label} onClick={back.onClick}>
                <span aria-hidden="true" />
              </button>
            ) : (
              <Link className="creator-back" href={back?.href ?? (step ? showcasePath : "/")}
                aria-label={back?.label ?? (step ? "Voltar para minha vitrine" : "Voltar para o início")}>
                <span aria-hidden="true" />
              </Link>
            )}
            <span>{title}</span>
          </div>
        ) : (
          <Link className="wordmark" href="/">InflueConnect</Link>
        )}
        {!step && !hideSignOut && <SignOutForm />}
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

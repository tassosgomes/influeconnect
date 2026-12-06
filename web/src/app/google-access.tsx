"use client";

import Script from "next/script";
import { useCallback, useEffect, useRef, useState, useTransition, type FormEvent, type ReactNode } from "react";
import type { CurrentTerms } from "./accounts-api";
import { googleLogin } from "./google-login-action";
import { SignupConsents, SignupRole } from "./signup-fields";
import { SuspensionNotice } from "./suspension-notice";

type IdentityServices = {
  accounts: {
    id: {
      initialize(config: { client_id: string; callback: (response: { credential: string }) => void }): void;
      renderButton(parent: HTMLElement, options: {
        theme: "outline"; size: "large"; type: "standard"; text: "continue_with"; locale: string;
      }): void;
    };
  };
};

type Signup = { idToken: string; terms: CurrentTerms };

export function GoogleAccess({ clientId, children }: { clientId: string; children: ReactNode }) {
  const [ready, setReady] = useState(false);
  const [signup, setSignup] = useState<Signup>();
  const [message, setMessage] = useState<string>();
  const [suspended, setSuspended] = useState(false);
  const [pending, startTransition] = useTransition();
  const inFlight = useRef(false);
  const button = useRef<HTMLDivElement>(null);
  const heading = useRef<HTMLHeadingElement>(null);
  const alert = useRef<HTMLDivElement>(null);
  const isSigningUp = Boolean(signup);

  const submit = useCallback((idToken: string, form = new FormData()) => {
    if (inFlight.current) return;
    inFlight.current = true;
    setMessage(undefined);
    setSuspended(false);
    form.set("idToken", idToken);
    startTransition(async () => {
      try {
        const result = await googleLogin(form);
        if (result.kind === "signup") {
          setSignup({ idToken, terms: result.terms });
          setMessage(result.message);
        } else if (result.kind === "suspended") {
          setSignup(undefined);
          setSuspended(true);
        } else {
          if (result.kind === "restart") setSignup(undefined);
          setMessage(result.message);
        }
      } finally {
        inFlight.current = false;
      }
    });
  }, []);

  useEffect(() => {
    const target = button.current;
    if (!ready || !target || isSigningUp) return;

    const google = (window as Window & { google?: IdentityServices }).google;
    if (!google) return;

    let active = true;
    google.accounts.id.initialize({
      client_id: clientId,
      callback: ({ credential }) => {
        if (active) submit(credential);
      },
    });
    google.accounts.id.renderButton(target, {
      theme: "outline", size: "large", type: "standard", text: "continue_with", locale: "pt-BR",
    });
    return () => {
      active = false;
      target.replaceChildren();
    };
  }, [clientId, isSigningUp, ready, submit]);

  useEffect(() => {
    if (isSigningUp) heading.current?.focus();
  }, [isSigningUp]);

  useEffect(() => {
    if (message || suspended) alert.current?.focus();
  }, [message, suspended]);

  const feedback = (message || suspended) && (
    <div className="error-summary" role="alert" tabIndex={-1} ref={alert}>
      {suspended ? <SuspensionNotice /> : message}
    </div>
  );

  function finishSignup(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (signup) submit(signup.idToken, new FormData(event.currentTarget));
  }

  if (signup) {
    return (
      <form onSubmit={finishSignup}>
        <h2 className="google-signup-heading" tabIndex={-1} ref={heading}>Conclua seu cadastro</h2>
        {feedback}
        <SignupRole />
        <div className="surface registration-fields">
          <SignupConsents key={signup.terms.version} terms={signup.terms} />
          <button className="text-action google-cancel" type="button" disabled={pending} onClick={() => {
            setSignup(undefined);
            setMessage(undefined);
          }}>Cancelar e voltar</button>
        </div>
        <div className="submit-bar">
          <button className="button" type="submit" disabled={pending}>
            {pending ? "Criando sua conta…" : "Criar minha conta"}
          </button>
        </div>
      </form>
    );
  }

  return (
    <>
      <Script src="https://accounts.google.com/gsi/client?hl=pt-BR" strategy="afterInteractive"
        onReady={() => setReady(true)}
        onError={() => setMessage("Não foi possível carregar o acesso com Google. Recarregue a página para tentar novamente.")} />
      <div className="google-access">
        <div className="google-button" ref={button} inert={pending} />
        {pending && <p role="status">Entrando com Google…</p>}
        {feedback}
      </div>
      {children}
    </>
  );
}

"use client";

import Link from "next/link";
import { useActionState, useEffect, useRef, useState, type ReactNode } from "react";
import { verifyMfa } from "./actions";

export function VerifyForm({ children }: { children: ReactNode }) {
  const [state, submit, pending] = useActionState(verifyMfa, { kind: "idle" });
  const [code, setCode] = useState("");
  const status = useRef<HTMLParagraphElement>(null);

  useEffect(() => {
    if (state.kind !== "idle") status.current?.focus();
  }, [state]);

  if (state.kind === "expired") {
    return (
      <div className="surface message">
        <p role="alert" tabIndex={-1} ref={status}>{state.message}</p>
        <Link className="button" href="/entrar">Entrar de novo</Link>
      </div>
    );
  }

  return (
    <form action={submit}>
      <div className="surface registration-fields">
        {children}
        {state.message && <p className="error-summary" id="mfa-error" role="alert" tabIndex={-1} ref={status}>{state.message}</p>}
        <label className="field">
          Código do autenticador
          <span className="mfa-code">
            <input name="code" type="text" inputMode="numeric" autoComplete="one-time-code"
              pattern="[0-9]{6}" maxLength={6} required value={code}
              aria-invalid={state.kind === "invalid"} aria-describedby={state.message ? "mfa-error" : undefined}
              onChange={(event) => setCode(event.target.value.replace(/[^0-9]/g, "").slice(0, 6))} />
            <span className="mfa-cells" aria-hidden="true">
              {Array.from({ length: 6 }, (_, index) => <span key={index}>{code[index]}</span>)}
            </span>
          </span>
        </label>
        <Link className="text-action auth-link" href="/entrar">Voltar para entrar</Link>
      </div>
      <div className="submit-bar">
        <button className="button" type="submit" disabled={pending}>{pending ? "Verificando…" : "Verificar e entrar"}</button>
      </div>
    </form>
  );
}

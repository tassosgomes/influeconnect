"use client";

import Link from "next/link";
import { useActionState, useEffect, useRef, useState } from "react";
import { requestPasswordReset } from "./actions";

export function RequestPasswordResetForm() {
  const [state, submit, pending] = useActionState(requestPasswordReset, { kind: "idle" });
  const [email, setEmail] = useState("");
  const status = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (state.kind !== "idle") {
      status.current?.focus();
    }
  }, [state]);

  if (state.kind === "sent") {
    return (
      <div className="surface message" tabIndex={-1} ref={status}>
        <h2>Confira sua caixa de entrada</h2>
        <p>Se houver uma conta com esse e-mail, você vai receber um link para redefinir sua senha.</p>
        <Link className="text-action auth-link" href="/entrar">Voltar para entrar</Link>
      </div>
    );
  }

  return (
    <form action={submit}>
      <div className="surface registration-fields">
        {state.kind === "error" && (
          <div className="error-summary" role="alert" tabIndex={-1} ref={status}>{state.message}</div>
        )}
        <p>Informe o e-mail da sua conta para receber um link de redefinição.</p>
        <label className="field">
          E-mail
          <input name="email" type="email" autoComplete="email" maxLength={254} required
            value={email} onChange={(event) => setEmail(event.target.value)} />
        </label>
        <Link className="text-action auth-link" href="/entrar">Voltar para entrar</Link>
      </div>
      <div className="submit-bar">
        <button className="button" type="submit" disabled={pending}>
          {pending ? "Enviando…" : "Enviar link"}
        </button>
      </div>
    </form>
  );
}

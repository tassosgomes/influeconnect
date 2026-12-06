"use client";

import Link from "next/link";
import { useActionState, useEffect, useRef, useState } from "react";
import { SuspensionNotice } from "../suspension-notice";
import { login } from "./actions";

export function LoginForm() {
  const [state, submit, pending] = useActionState(login, { kind: "idle" });
  const [email, setEmail] = useState("");
  const status = useRef<HTMLDivElement>(null);
  useEffect(() => {
    if (state.kind !== "idle") {
      status.current?.focus();
    }
  }, [state]);

  return (
    <form action={submit}>
      <div className="surface registration-fields">
        {state.kind !== "idle" && (
          <div className="error-summary" role="alert" tabIndex={-1} ref={status}>
            {state.kind === "suspended" ? (
              <SuspensionNotice />
            ) : state.kind === "blocked" ? (
              <>
                Muitas tentativas. Tente novamente em {state.wait} ou{" "}
                <Link className="text-action" href="/esqueci-senha">recupere sua senha</Link>.
              </>
            ) : (
              state.message
            )}
          </div>
        )}
        <label className="field">
          E-mail
          <input name="email" type="email" autoComplete="username" maxLength={254} required
            value={email} onChange={(event) => setEmail(event.target.value)} />
        </label>
        <label className="field">
          Senha
          <input name="password" type="password" autoComplete="current-password" maxLength={128} required />
        </label>
        <Link className="text-action auth-link" href="/esqueci-senha">Esqueci minha senha</Link>
        <Link className="text-action auth-link" href="/cadastro">Criar uma conta</Link>
      </div>
      <div className="submit-bar">
        <button className="button" type="submit" disabled={pending}>{pending ? "Entrando…" : "Entrar"}</button>
      </div>
    </form>
  );
}

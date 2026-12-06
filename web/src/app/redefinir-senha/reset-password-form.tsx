"use client";

import Link from "next/link";
import { useActionState, useEffect, useRef } from "react";
import { resetPassword } from "./actions";

export function InvalidResetLink() {
  return (
    <>
      <h2>Este link não vale mais</h2>
      <p>Peça um novo link para redefinir sua senha.</p>
      <Link className="button" href="/esqueci-senha">Pedir novo link</Link>
    </>
  );
}

export function ResetPasswordForm({ token }: { token: string }) {
  const [state, submit, pending] = useActionState(resetPassword.bind(null, token), { kind: "idle" });
  const status = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (state.kind !== "idle") {
      status.current?.focus();
    }
  }, [state]);

  if (state.kind === "invalid") {
    return <div className="surface message" tabIndex={-1} ref={status}><InvalidResetLink /></div>;
  }

  if (state.kind === "success") {
    return (
      <div className="surface message" tabIndex={-1} ref={status}>
        <h2>Senha redefinida</h2>
        <p>Entre com sua nova senha.</p>
        <Link className="button" href="/entrar">Entrar</Link>
      </div>
    );
  }

  return (
    <form action={submit}>
      <div className="surface registration-fields">
        {state.kind === "error" && (
          <div className="error-summary" role="alert" tabIndex={-1} ref={status}>{state.message}</div>
        )}
        <label className="field">
          Nova senha
          <input name="newPassword" type="password" autoComplete="new-password"
            minLength={8} maxLength={128} required aria-describedby="reset-password-help"
            aria-invalid={state.kind === "error" && state.passwordInvalid} />
          <span id="reset-password-help" className="field-help">
            Use pelo menos 8 caracteres e uma senha diferente do seu e-mail.
          </span>
        </label>
        <Link className="text-action auth-link" href="/esqueci-senha">Pedir novo link</Link>
      </div>
      <div className="submit-bar">
        <button className="button" type="submit" disabled={pending}>
          {pending ? "Salvando…" : "Redefinir senha"}
        </button>
      </div>
    </form>
  );
}

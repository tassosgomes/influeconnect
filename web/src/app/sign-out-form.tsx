"use client";

import { useActionState } from "react";
import { signOut } from "./session-actions";

export function SignOutForm() {
  const [message, submit, pending] = useActionState(signOut, undefined);
  return (
    <form className="sign-out-form" action={submit}>
      {message && <span className="error-text" role="alert">{message}</span>}
      <button className="text-action auth-link" type="submit" disabled={pending}>
        {pending ? "Saindo…" : "Sair"}
      </button>
    </form>
  );
}

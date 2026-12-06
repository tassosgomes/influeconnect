"use client";

import { useActionState } from "react";
import { resendEmailConfirmation } from "./session-actions";

export function EmailConfirmationBanner() {
  const [message, submit, pending] = useActionState(resendEmailConfirmation, "");
  return (
    <section className="surface message" aria-labelledby="confirm-your-email">
      <h2 id="confirm-your-email">Confirme seu e-mail</h2>
      <p>Abra o link que enviamos para confirmar seu endereço.</p>
      <form action={submit}>
        <button className="button" type="submit" disabled={pending}>
          {pending ? "Enviando…" : "Reenviar e-mail"}
        </button>
      </form>
      {message && <p role="status">{message}</p>}
    </section>
  );
}

"use client";

import { useActionState } from "react";
import { resendEmailConfirmation } from "./session-actions";

export function EmailConfirmationBanner({ publicationEmail }: { publicationEmail?: string } = {}) {
  const [message, submit, pending] = useActionState(resendEmailConfirmation, "");
  if (publicationEmail) {
    return (
      <section className="creator-card creator-confirm-email" aria-labelledby="confirm-your-email">
        <span className="creator-confirm-email-icon" aria-hidden="true" />
        <div>
          <h2 id="confirm-your-email">Confirme seu e-mail para publicar</h2>
          <p>Enviamos o link para {publicationEmail}.</p>
          <form action={submit}>
            <button className="text-action auth-link" type="submit" disabled={pending}>
              {pending ? "Enviando…" : "Reenviar e-mail"}
            </button>
          </form>
          {message && <p role="status">{message}</p>}
        </div>
      </section>
    );
  }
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

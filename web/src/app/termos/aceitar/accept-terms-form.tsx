"use client";

import { useActionState } from "react";
import { acceptTerms } from "./actions";

export function AcceptTermsForm({ version }: { version: string }) {
  const [message, submit, pending] = useActionState(acceptTerms.bind(null, version), "");

  return (
    <form action={submit}>
      {message && <p className="error-summary" role="alert">{message}</p>}
      <div className="submit-bar">
        <button className="button" type="submit" disabled={pending}>
          {pending ? "Registrando aceite…" : "Aceitar termos e continuar"}
        </button>
      </div>
    </form>
  );
}

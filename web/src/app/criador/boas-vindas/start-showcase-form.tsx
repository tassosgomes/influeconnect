"use client";

import { useActionState } from "react";
import { startShowcase } from "./actions";

export function StartShowcaseForm() {
  const [message, submit, pending] = useActionState(startShowcase, undefined);
  return (
    <form action={submit}>
      <div className="creator-action">
        <div className="creator-action-inner">
          {message && <p className="error-text" role="alert">{message}</p>}
          <button className="button" type="submit" disabled={pending}>
            {pending ? "Começando…" : "Começar minha vitrine"}
          </button>
        </div>
      </div>
    </form>
  );
}

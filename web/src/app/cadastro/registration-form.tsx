"use client";

import { useActionState, useEffect, useRef, useState } from "react";
import type { CurrentTerms } from "../accounts-api";
import { SignupConsents, SignupRole } from "../signup-fields";
import { registerAccount } from "./actions";

export function RegistrationForm({ terms }: { terms: CurrentTerms }) {
  const [state, submit, pending] = useActionState(registerAccount, { kind: "idle" });
  const [name, setName] = useState("");
  const [email, setEmail] = useState("");
  const status = useRef<HTMLDivElement>(null);
  const errors = state.errors;

  useEffect(() => {
    if (state.kind !== "idle") {
      status.current?.focus();
    }
  }, [state]);

  if (state.kind === "sent") {
    return (
      <div className="surface message" tabIndex={-1} ref={status} role="status">
        <h2>Confira seu e-mail</h2>
        <p>Enviamos uma mensagem com os próximos passos. Se ela não aparecer, confira a pasta de spam.</p>
      </div>
    );
  }

  return (
    <form action={submit}>
      <SignupRole error={errors?.role} />
      <div className="surface registration-fields">
        {state.kind === "error" && (
          <div className="error-summary" role="alert" tabIndex={-1} ref={status}>
            {state.message || "Revise os campos indicados."}
          </div>
        )}
        <label className="field">
          Nome
          <input name="name" autoComplete="name" minLength={2} maxLength={120} required value={name}
            onChange={(event) => setName(event.target.value)} aria-invalid={Boolean(errors?.name)}
            aria-describedby={errors?.name ? "name-error" : undefined} />
          {errors?.name && <span className="error-text" id="name-error">{errors.name}</span>}
        </label>
        <label className="field">
          E-mail
          <input name="email" type="email" autoComplete="email" maxLength={254} required value={email}
            onChange={(event) => setEmail(event.target.value)} aria-invalid={Boolean(errors?.email)}
            aria-describedby={errors?.email ? "email-error" : undefined} />
          {errors?.email && <span className="error-text" id="email-error">{errors.email}</span>}
        </label>
        <label className="field">
          Senha
          <input name="password" type="password" autoComplete="new-password" minLength={8} maxLength={128} required
            aria-invalid={Boolean(errors?.password)} aria-describedby="password-help" />
          <span id="password-help" className={errors?.password ? "error-text" : "field-help"}>
            {errors?.password || "Pelo menos 8 caracteres e diferente do seu e-mail."}
          </span>
        </label>
        <SignupConsents terms={terms} adultError={errors?.isAdult} termsError={errors?.acceptedTermsVersion} />
      </div>
      <div className="submit-bar">
        <button className="button" type="submit" disabled={pending}>
          {pending ? "Enviando…" : "Criar minha conta"}
        </button>
      </div>
    </form>
  );
}

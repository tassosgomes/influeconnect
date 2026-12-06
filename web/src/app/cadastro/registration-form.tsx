"use client";

import { useActionState, useEffect, useRef, useState } from "react";
import type { CurrentTerms } from "../accounts-api";
import { registerAccount } from "./actions";

const roles = [
  { value: "advertiser", label: "Anunciante", description: "Quero divulgar meu negócio" },
  { value: "creator", label: "Criador", description: "Quero trabalhar com marcas" },
];

export function RegistrationForm({ terms }: { terms: CurrentTerms }) {
  const [state, submit, pending] = useActionState(registerAccount, { kind: "idle" });
  const [role, setRole] = useState("");
  const [name, setName] = useState("");
  const [email, setEmail] = useState("");
  const [adult, setAdult] = useState(false);
  const [acceptTerms, setAcceptTerms] = useState(false);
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
      <fieldset className="role-group" aria-describedby={errors?.role ? "role-error" : undefined}>
        <legend>Como você quer usar a InflueConnect?</legend>
        <div className="roles">
          {roles.map((option) => (
            <label className="role-choice" key={option.value}>
              <input type="radio" name="role" value={option.value} required checked={role === option.value}
                onChange={() => setRole(option.value)} />
              <strong>{option.label}</strong>
              <span>{option.description}</span>
            </label>
          ))}
        </div>
        {errors?.role && <p className="error-text" id="role-error">{errors.role}</p>}
      </fieldset>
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
        <div className="consents">
          <label className="consent">
            <input type="checkbox" name="isAdult" required checked={adult}
              onChange={(event) => setAdult(event.target.checked)} aria-invalid={Boolean(errors?.isAdult)}
              aria-describedby={errors?.isAdult ? "adult-error" : undefined} />
            <span>Declaro que tenho 18 anos ou mais.</span>
          </label>
          {errors?.isAdult && <p className="error-text" id="adult-error">{errors.isAdult}</p>}
          <label className="consent">
            <input type="checkbox" name="acceptTerms" required checked={acceptTerms}
              onChange={(event) => setAcceptTerms(event.target.checked)}
              aria-invalid={Boolean(errors?.acceptedTermsVersion)}
              aria-describedby={errors?.acceptedTermsVersion ? "terms-error" : undefined} />
            <span>Li e aceito os termos de uso.</span>
          </label>
          <a className="text-action terms-link" href={terms.url} target="_blank" rel="noreferrer">Ler os termos de uso (nova aba)</a>
          {errors?.acceptedTermsVersion && <p className="error-text" id="terms-error">{errors.acceptedTermsVersion}</p>}
          <input type="hidden" name="acceptedTermsVersion" value={terms.version} />
        </div>
      </div>
      <div className="submit-bar">
        <button className="button" type="submit" disabled={pending}>
          {pending ? "Enviando…" : "Criar minha conta"}
        </button>
      </div>
    </form>
  );
}

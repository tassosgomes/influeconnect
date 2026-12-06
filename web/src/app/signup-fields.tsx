"use client";

import { useId, useState } from "react";
import type { CurrentTerms } from "./accounts-api";

const roles = [
  { value: "advertiser", label: "Anunciante", description: "Quero divulgar meu negócio" },
  { value: "creator", label: "Criador", description: "Quero trabalhar com marcas" },
];

export function SignupRole({ error }: { error?: string }) {
  const errorId = useId();
  const [role, setRole] = useState("");
  return (
    <fieldset className="role-group" aria-describedby={error ? errorId : undefined}>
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
      {error && <p className="error-text" id={errorId}>{error}</p>}
    </fieldset>
  );
}

export function SignupConsents({
  terms, adultError, termsError,
}: { terms: CurrentTerms; adultError?: string; termsError?: string }) {
  const adultErrorId = useId();
  const termsErrorId = useId();
  const [adult, setAdult] = useState(false);
  const [acceptTerms, setAcceptTerms] = useState(false);

  return (
    <div className="consents">
      <label className="consent">
        <input type="checkbox" name="isAdult" required checked={adult}
          onChange={(event) => setAdult(event.target.checked)} aria-invalid={Boolean(adultError)}
          aria-describedby={adultError ? adultErrorId : undefined} />
        <span>Declaro que tenho 18 anos ou mais.</span>
      </label>
      {adultError && <p className="error-text" id={adultErrorId}>{adultError}</p>}
      <label className="consent">
        <input type="checkbox" name="acceptTerms" required checked={acceptTerms}
          onChange={(event) => setAcceptTerms(event.target.checked)}
          aria-invalid={Boolean(termsError)} aria-describedby={termsError ? termsErrorId : undefined} />
        <span>Li e aceito os termos de uso.</span>
      </label>
      <a className="text-action terms-link" href={terms.url} target="_blank" rel="noreferrer">
        Ler os termos de uso (nova aba)
      </a>
      {termsError && <p className="error-text" id={termsErrorId}>{termsError}</p>}
      <input type="hidden" name="acceptedTermsVersion" value={terms.version} />
    </div>
  );
}

"use client";

import { useActionState, useState } from "react";
import { updateAccountStatus, type AccountActionState } from "./actions";
import styles from "../admin-accounts.module.css";

export function AccountActionForm({ accountId, suspended }: { accountId: string; suspended: boolean }) {
  const initial: AccountActionState = {};
  const [state, submit, pending] = useActionState(updateAccountStatus.bind(null, accountId), initial);

  return (
    <>
      {state.confirmation && <p role="status" className={styles.confirmation}>{state.confirmation}</p>}
      <StatusForm key={String(suspended)} suspended={suspended} state={state} submit={submit} pending={pending} />
    </>
  );
}

function StatusForm({ suspended, state, submit, pending }: {
  suspended: boolean;
  state: AccountActionState;
  submit: (data: FormData) => void;
  pending: boolean;
}) {
  const [reason, setReason] = useState("");
  return (
    <form action={submit} className={styles.actionForm}>
      <input type="hidden" name="action" value={suspended ? "reactivate" : "suspend"} />
      <p>
        {suspended
          ? "A pessoa poderá entrar de novo e receberá um aviso por e-mail."
          : "As sessões da conta serão encerradas e a pessoa receberá um aviso por e-mail."}
      </p>
      {state.error && <p className="error-summary" role="alert">{state.error}</p>}
      <label className="field" htmlFor="admin-reason">Motivo</label>
      <textarea
        id="admin-reason"
        name="reason"
        minLength={5}
        maxLength={500}
        rows={4}
        required
        readOnly={pending}
        value={reason}
        onChange={(event) => setReason(event.target.value)}
        aria-invalid={!!state.reasonError}
        aria-describedby={state.reasonError ? "reason-error reason-help" : "reason-help"}
      />
      {state.reasonError && <p id="reason-error" className="error-text" role="alert">{state.reasonError}</p>}
      <p id="reason-help" className="field-help">De 5 a 500 caracteres. O motivo fica no histórico da conta.</p>
      <button type="submit" className={`button ${suspended ? "" : styles.dangerButton}`} disabled={pending}>
        {pending ? "Salvando…" : suspended ? "Reativar conta" : "Suspender conta"}
      </button>
    </form>
  );
}

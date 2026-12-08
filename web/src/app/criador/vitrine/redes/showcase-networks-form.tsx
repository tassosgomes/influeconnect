"use client";

import Link from "next/link";
import { useActionState, useEffect, useRef, useState } from "react";
import type { LinkedNetwork, Showcase } from "../../showcase-api";
import { packagesPath } from "../../showcase-paths";
import { FollowerRangeNotice } from "../follower-range-notice";
import {
  followerRangeIssue, formatFollowers, largestNetwork, networkLabels, networks, parseFollowers,
  type Network, type NetworkField, type NetworkFieldErrors,
} from "../network-fields.mts";
import { NetworkIcon } from "../network-icon";
import { PublicationDialogActions, usePauseForPublishedMinimum } from "../pause-for-published-minimum";
import { ShowcaseDialog } from "../showcase-dialog";
import { UnsavedShowcaseDialog } from "../unsaved-showcase-dialog";
import { saveShowcaseNetworks, type NetworksFormState } from "./actions";
import styles from "./showcase-networks.module.css";

type NetworkFields = Record<NetworkField, string>;
type DraftNetworks = Partial<Record<Network, NetworkFields>>;
const emptyFields: NetworkFields = { handle: "", declaredFollowers: "" };

export function ShowcaseNetworksForm({ showcase }: { showcase: Showcase }) {
  const [state, action, pending] = useActionState(saveShowcaseNetworks, { revision: 0 });
  const saved = showcase.status === "draft" ? state.saved ?? showcase : showcase;
  const outsideRange = saved.networks.length > 0 && !saved.followersInRange;

  return (
    <section className={styles.page}>
      <h1>Onde você publica?</h1>
      <p className={styles.intro}>Preencha pelo menos uma rede.</p>
      <div className={styles.rangeStatus} aria-live="polite" aria-atomic="true">
        {outsideRange && (
          <FollowerRangeNotice title="Ainda não dá para publicar">
            <p>O InflueConnect aceita criadores com 1 mil a 100 mil seguidores na maior rede. Você pode salvar e montar o resto enquanto cresce.</p>
          </FollowerRangeNotice>
        )}
      </div>
      <NetworksEditor key={state.revision} showcase={saved} state={state} action={action} pending={pending} />
      <p role="status" className="creator-sr-only">{state.saved && !state.error && !state.decision && "Redes salvas."}</p>
    </section>
  );
}

function NetworksEditor({ showcase, state, action, pending }: {
  showcase: Showcase;
  state: NetworksFormState;
  action: (form: FormData) => void;
  pending: boolean;
}) {
  const [initial] = useState(() => draftFrom(showcase.networks));
  const [draft, setDraft] = useState(initial);
  const [dismissed, setDismissed] = useState<NetworksFormState>();
  const notice = useRef<HTMLParagraphElement>(null);
  const [blocked, setBlocked] = useState<{ network: Network; type: "minimum" | "linked" } | null>(null);
  const conflictDialog = useRef<HTMLDialogElement>(null);
  const conflictTrigger = useRef<HTMLElement | null>(null);
  const back = useRef<HTMLButtonElement>(null);
  const pause = usePauseForPublishedMinimum("networks");
  const decision = state === dismissed ? undefined : state.decision;
  const dialogType = decision?.type ?? blocked?.type;
  const linkedPackages = showcase.packages.filter((item) => item.network === blocked?.network);
  const packageNames = new Intl.ListFormat("pt-BR").format(linkedPackages.map((item) => `"${item.title}"`));
  const dirty = networks.some((network) => initial[network]?.handle !== draft[network]?.handle ||
    followerValue(initial[network]?.declaredFollowers) !== followerValue(draft[network]?.declaredFollowers));
  const canContinue = showcase.status === "draft" && showcase.followersInRange;
  const followers = largestNetwork(networks.flatMap((network) => {
    const count = parseFollowers(draft[network]?.declaredFollowers ?? "");
    return count === null ? [] : [{ declaredFollowers: count }];
  }));
  const warnDraft = showcase.status === "published" && followers && followerRangeIssue(followers.declaredFollowers);
  const error = state.error;

  useEffect(() => {
    if (dialogType) {
      if (!conflictDialog.current?.open) conflictDialog.current?.showModal();
      back.current?.focus();
    } else if (conflictDialog.current?.open) {
      conflictDialog.current.close();
    } else if (error) {
      notice.current?.focus();
    }
  }, [dialogType, decision, error]);

  function removeNetwork(network: Network, trigger: HTMLButtonElement) {
    if (showcase.status === "published" && networks.filter((item) => draft[item]).length === 1) {
      conflictTrigger.current = trigger;
      setBlocked({ network, type: "minimum" });
      return;
    }

    if (showcase.packages.some((item) => item.network === network)) {
      conflictTrigger.current = trigger;
      setBlocked({ network, type: "linked" });
      return;
    }

    setDraft({ ...draft, [network]: undefined });
  }

  function closeConflict() {
    setBlocked(null);
    setDismissed(state);
    pause.clearError();
    if (!dialogType && error) notice.current?.focus();
    else conflictTrigger.current?.focus();
  }

  const title = dialogType === "minimum" ? "Esta é sua única rede"
    : dialogType === "pause" ? "Salvar vai pausar sua vitrine"
    : blocked ? `O ${networkLabels[blocked.network]} tem ${linkedPackages.length === 1 ? "um pacote ligado" : "pacotes ligados"}` : "";
  const description = dialogType === "minimum"
    ? "A vitrine publicada precisa de ao menos uma. Adicione outra ou pause a vitrine antes."
    : decision?.type === "pause" ? describePause(decision)
    : linkedPackages.length === 1 ? `Mude a rede de ${packageNames} ou exclua o pacote antes de remover.`
    : `Mude a rede dos pacotes ${packageNames} ou exclua os pacotes antes de remover.`;
  const additions = networks.filter((network) => !draft[network]).map((network) => (
    <button key={network} type="button" className={styles.add} disabled={pending}
      onClick={() => setDraft({ ...draft, [network]: emptyFields })}>
      Adicionar {networkLabels[network]}
    </button>
  ));

  return (
    <form action={action} aria-busy={pending} className={styles.form} onSubmit={(event) => {
      const submitter = (event.nativeEvent as SubmitEvent).submitter;
      if (!dialogType && submitter instanceof HTMLElement) conflictTrigger.current = submitter;
    }}>
      {error && <p ref={notice} className={styles.errorNotice} tabIndex={-1}>{error.message}</p>}
      {networks.map((network) => {
        const fields = draft[network];
        return fields && <NetworkCard key={network} network={network} fields={fields} errors={error?.fields?.[network]}
          pending={pending}
          change={(field, value) => setDraft({ ...draft, [network]: { ...fields, [field]: value } })}
          remove={(trigger) => removeNetwork(network, trigger)} />;
      })}
      {showcase.status !== "published" && additions}
      {warnDraft ? (
        <FollowerRangeNotice title="Fora da faixa aceita">
          <p>O InflueConnect aceita de 1 mil a 100 mil seguidores na maior rede.</p>
        </FollowerRangeNotice>
      ) : showcase.size && (
        <div className={styles.summary}>
          <h2>Seu porte é {showcase.size}</h2>
          <p>Vale a rede com mais seguidores. Seus números aparecem como &quot;declarado&quot; até a plataforma conferir.</p>
        </div>
      )}
      {showcase.status === "published" && additions}
      <div className="creator-action">
        <div className="creator-action-inner">
          <button className="button" type="submit" name="continue" value={String(canContinue)} disabled={pending}>
            {pending ? "Salvando…" : getSaveLabel(showcase.status, canContinue)}
          </button>
        </div>
      </div>
      <ShowcaseDialog dialog={conflictDialog} title={title} description={description}
        onClose={closeConflict} pending={pending || pause.pending}>
        <PublicationDialogActions back={back} close={() => conflictDialog.current?.close()}
          pending={pending || pause.pending} error={pause.error}>
          {dialogType === "minimum" ? (
            <button type="button" className="button" disabled={pause.pending}
              onClick={() => pause.pause(() => conflictDialog.current?.close())}>{pause.pending ? "Pausando…" : "Pausar vitrine"}</button>
          ) : dialogType === "pause" ? (
            <button type="submit" className="button" name="confirmPause" value="true" disabled={pending}>
              {pending ? "Salvando…" : "Salvar e pausar"}
            </button>
          ) : <Link href={packagesPath}>Ver pacotes</Link>}
        </PublicationDialogActions>
      </ShowcaseDialog>
      <UnsavedShowcaseDialog dirty={dirty} />
    </form>
  );
}

function describePause({ network, declaredFollowers }: { network: Network; declaredFollowers: number }) {
  const range = followerRangeIssue(declaredFollowers) === "above"
    ? "você passa do limite de 100 mil" : "você fica abaixo do mínimo de 1 mil";
  return `Com ${formatFollowers(declaredFollowers)} seguidores no ${networkLabels[network]}, ${range}. O número é salvo e a vitrine sai do ar.`;
}

function getSaveLabel(status: Showcase["status"], canContinue: boolean) {
  if (status !== "draft") return "Salvar";
  return canContinue ? "Salvar e continuar" : "Salvar rascunho";
}

function draftFrom(saved: LinkedNetwork[]): DraftNetworks {
  return Object.fromEntries(saved.map(({ network, handle, declaredFollowers }) => [
    network, { handle: `@${handle}`, declaredFollowers: formatFollowers(declaredFollowers) },
  ]));
}

function followerValue(value: string | undefined) {
  return value === undefined ? undefined : (parseFollowers(value) ?? value);
}

function NetworkCard({ network, fields, errors, pending, change, remove }: {
  network: Network;
  fields: NetworkFields;
  errors?: NetworkFieldErrors[Network];
  pending: boolean;
  change: (field: NetworkField, value: string) => void;
  remove: (trigger: HTMLButtonElement) => void;
}) {
  return (
    <section className={styles.card} aria-labelledby={`${network}-title`}>
      <div className={styles.cardHeader}>
        <h2 id={`${network}-title`}><NetworkIcon network={network} />{networkLabels[network]}</h2>
        <button className={styles.remove} type="button" aria-label={`Remover ${networkLabels[network]}`}
          disabled={pending} onClick={(event) => remove(event.currentTarget)}>Remover</button>
      </div>
      <label htmlFor={`${network}-handle`}>Seu @</label>
      <input id={`${network}-handle`} name={`${network}.handle`} value={fields.handle} disabled={pending}
        maxLength={200} autoComplete="off" autoCapitalize="none" spellCheck={false}
        aria-invalid={Boolean(errors?.handle)} aria-describedby={errors?.handle ? `${network}-handle-error` : undefined}
        onChange={(event) => change("handle", event.target.value)} />
      {errors?.handle && <p className={styles.fieldError} id={`${network}-handle-error`}>{errors.handle.join(" ")}</p>}
      <label htmlFor={`${network}-followers`}>Seguidores</label>
      <input id={`${network}-followers`} name={`${network}.declaredFollowers`} value={fields.declaredFollowers} disabled={pending}
        inputMode="numeric" aria-invalid={Boolean(errors?.declaredFollowers)}
        aria-describedby={errors?.declaredFollowers ? `${network}-followers-hint ${network}-followers-error` : `${network}-followers-hint`}
        onChange={(event) => change("declaredFollowers", event.target.value)}
        onFocus={(event) => {
          if (parseFollowers(event.target.value) !== null) change("declaredFollowers", event.target.value.replaceAll(".", ""));
        }}
        onBlur={(event) => {
          const followers = parseFollowers(event.target.value);
          if (followers !== null) change("declaredFollowers", formatFollowers(followers));
        }} />
      {errors?.declaredFollowers && (
        <p className={styles.fieldError} id={`${network}-followers-error`}>{errors.declaredFollowers.join(" ")}</p>
      )}
      <p className={styles.hint} id={`${network}-followers-hint`}>
        Use o número que aparece hoje no seu perfil.
      </p>
    </section>
  );
}

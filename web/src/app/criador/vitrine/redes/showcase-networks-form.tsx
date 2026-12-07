"use client";

import Link from "next/link";
import { useActionState, useEffect, useRef, useState } from "react";
import type { LinkedNetwork, Showcase } from "../../showcase-api";
import { packagesPath } from "../../showcase-paths";
import {
  formatFollowers, networkLabels, networks, parseFollowers, type Network, type NetworkField, type NetworkFieldErrors,
} from "../network-fields.mts";
import { NetworkIcon } from "../network-icon";
import { ShowcaseDialog } from "../showcase-dialog";
import { UnsavedShowcaseDialog } from "../unsaved-showcase-dialog";
import { saveShowcaseNetworks, type NetworksFormState } from "./actions";
import dialogStyles from "../unsaved-showcase.module.css";
import styles from "./showcase-networks.module.css";

type NetworkFields = Record<NetworkField, string>;
type DraftNetworks = Partial<Record<Network, NetworkFields>>;
const emptyFields: NetworkFields = { handle: "", declaredFollowers: "" };

export function ShowcaseNetworksForm({ showcase }: { showcase: Showcase }) {
  const [state, action, pending] = useActionState(saveShowcaseNetworks, { revision: 0 });
  const saved = state.saved ?? showcase;
  const outsideRange = saved.networks.length > 0 && !saved.followersInRange;

  return (
    <section className={styles.page}>
      <h1>Onde você publica?</h1>
      <p className={styles.intro}>Preencha pelo menos uma rede.</p>
      <div aria-live="polite" aria-atomic="true">
        {outsideRange && (
          <div className={styles.warning}>
            <svg aria-hidden="true" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2"
              strokeLinecap="round" strokeLinejoin="round">
              <path d="M10.3 3.9 2.5 17.5a2 2 0 0 0 1.7 3h15.6a2 2 0 0 0 1.7-3L13.7 3.9a2 2 0 0 0-3.4 0Z" />
              <path d="M12 9v4m0 3h.01" />
            </svg>
            <div>
              <strong>Ainda não dá para publicar</strong>
              <p>O InflueConnect aceita criadores com 1 mil a 100 mil seguidores na maior rede. Você pode salvar e montar o resto enquanto cresce.</p>
            </div>
          </div>
        )}
      </div>
      <NetworksEditor key={state.revision} showcase={saved} error={state.error} action={action} pending={pending} />
      <div className={styles.summaryStatus} role="status">
        {state.saved && !state.error && <span className="creator-sr-only">Redes salvas.</span>}
        {saved.size && (
          <div className={styles.summary}>
            <h2>Seu porte é {saved.size}</h2>
            <p>Vale a rede com mais seguidores. Seus números aparecem como &quot;declarado&quot; até a plataforma conferir.</p>
          </div>
        )}
      </div>
    </section>
  );
}

function NetworksEditor({ showcase, error, action, pending }: {
  showcase: Showcase;
  error: NetworksFormState["error"];
  action: (form: FormData) => void;
  pending: boolean;
}) {
  const [initial] = useState(() => draftFrom(showcase.networks));
  const [draft, setDraft] = useState(initial);
  const notice = useRef<HTMLParagraphElement>(null);
  const [blockedNetwork, setBlockedNetwork] = useState<Network | null>(null);
  const conflictDialog = useRef<HTMLDialogElement>(null);
  const conflictTrigger = useRef<HTMLButtonElement | null>(null);
  const back = useRef<HTMLButtonElement>(null);
  const linkedPackages = showcase.packages.filter((item) => item.network === blockedNetwork);
  const packageNames = new Intl.ListFormat("pt-BR").format(linkedPackages.map((item) => `"${item.title}"`));
  const dirty = networks.some((network) => initial[network]?.handle !== draft[network]?.handle ||
    followerValue(initial[network]?.declaredFollowers) !== followerValue(draft[network]?.declaredFollowers));
  const canContinue = showcase.status === "draft" && showcase.followersInRange;

  useEffect(() => {
    if (error) notice.current?.focus();
  }, [error]);

  useEffect(() => {
    if (blockedNetwork) {
      conflictDialog.current?.showModal();
      back.current?.focus();
    }
  }, [blockedNetwork]);

  function removeNetwork(network: Network, trigger: HTMLButtonElement) {
    if (showcase.packages.some((item) => item.network === network)) {
      conflictTrigger.current = trigger;
      setBlockedNetwork(network);
      return;
    }

    setDraft({ ...draft, [network]: undefined });
  }

  return (
    <form action={action} aria-busy={pending} className={styles.form}>
      {error && <p ref={notice} className={styles.errorNotice} tabIndex={-1}>{error.message}</p>}
      {networks.map((network) => {
        const fields = draft[network];
        return fields && <NetworkCard key={network} network={network} fields={fields} errors={error?.fields?.[network]}
          pending={pending}
          change={(field, value) => setDraft({ ...draft, [network]: { ...fields, [field]: value } })}
          remove={(trigger) => removeNetwork(network, trigger)} />;
      })}
      {networks.filter((network) => !draft[network]).map((network) => (
        <button key={network} type="button" className={styles.add} disabled={pending}
          onClick={() => setDraft({ ...draft, [network]: emptyFields })}>
          Adicionar {networkLabels[network]}
        </button>
      ))}
      <div className="creator-action">
        <div className="creator-action-inner">
          <button className="button" type="submit" name="continue" value={String(canContinue)} disabled={pending}>
            {pending ? "Salvando…" : getSaveLabel(showcase.status, canContinue)}
          </button>
        </div>
      </div>
      <ShowcaseDialog dialog={conflictDialog}
        title={blockedNetwork ? `O ${networkLabels[blockedNetwork]} tem ${linkedPackages.length === 1 ? "um pacote ligado" : "pacotes ligados"}` : ""}
        description={linkedPackages.length === 1
          ? `Mude a rede de ${packageNames} ou exclua o pacote antes de remover.`
          : `Mude a rede dos pacotes ${packageNames} ou exclua os pacotes antes de remover.`}
        onClose={() => { setBlockedNetwork(null); conflictTrigger.current?.focus(); }}>
        <div className={dialogStyles.dialogActions}>
          <button type="button" ref={back} className={dialogStyles.leave}
            onClick={() => conflictDialog.current?.close()}>Voltar</button>
          <Link href={packagesPath}>Ver pacotes</Link>
        </div>
      </ShowcaseDialog>
      <UnsavedShowcaseDialog dirty={dirty} />
    </form>
  );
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

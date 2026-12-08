import Link from "next/link";
import { EmailConfirmationBanner } from "../../email-confirmation-banner";
import type { Showcase } from "../showcase-api";
import { mediaKitPath, networksPath, packagesPath, positioningPath, previewPath, profilePath } from "../showcase-paths";
import { FollowerRangeNotice } from "./follower-range-notice";
import { followerRangeIssue, formatFollowers, largestNetwork, networkLabels } from "./network-fields.mts";
import { PauseShowcaseButton, PublishShowcaseButton, ShowcaseBottomLink } from "./publication-controls";
import styles from "./publication.module.css";
import { followerRangeHelp, missingShowcaseItems, showcaseSteps } from "./showcase-steps";

const joinNetworks = new Intl.ListFormat("pt-BR");

function panelCopy(showcase: Showcase, unconfirmedEmail?: string) {
  if (showcase.status === "published") {
    return ["Publicada", "Anunciantes ainda não veem as vitrines. Mudanças valem assim que você salva."];
  }
  if (showcase.status === "paused") {
    return ["Pausada", showcase.followersInRange ? "Nada foi apagado. Publique de novo quando quiser."
      : "Nada foi apagado e você pode continuar editando."];
  }
  if (showcase.missing.length) {
    const count = showcase.missing.length;
    return [count === 1 ? "Falta 1 item para publicar" : `Faltam ${count} itens para publicar`,
      "Toque em cada um para completar."];
  }
  if (unconfirmedEmail) {
    return ["Falta confirmar o e-mail", "A vitrine está completa e salva como rascunho."];
  }
  if (!showcase.followersInRange) {
    return ["Sua vitrine está fora da faixa de seguidores", followerRangeHelp];
  }
  return ["Tudo pronto para publicar", "Dê uma última olhada na prévia, se quiser."];
}

export function ShowcaseProgress({ showcase, unconfirmedEmail }: { showcase: Showcase; unconfirmedEmail?: string }) {
  const items = missingShowcaseItems(showcase.missing);
  const next = items[0];
  const [title, description] = panelCopy(showcase, unconfirmedEmail);
  const published = showcase.status === "published";
  const outsideRange = showcase.status === "paused" && !showcase.followersInRange
    ? largestNetwork(showcase.networks) : undefined;
  const steps = outsideRange ? [
    ...showcaseSteps.filter((step) => step.href === networksPath),
    ...showcaseSteps.filter((step) => step.href !== networksPath),
  ] : showcaseSteps;

  return (
    <>
      <h1>{title}</h1>
      {showcase.status === "draft" && <p className="creator-sr-only">Situação: Rascunho.</p>}
      <p>{description}</p>
      {outsideRange && (
        <div className={styles.pauseReason}>
          <FollowerRangeNotice title={followerRangeIssue(outsideRange.declaredFollowers) === "above"
            ? "Seus seguidores passaram de 100 mil" : "Sua maior rede tem menos de 1 mil seguidores"}>
            <p>O InflueConnect é para criadores com 1 mil a 100 mil seguidores na maior rede. Se o número estiver errado, corrija para publicar.</p>
            <Link className="text-action auth-link" href={networksPath}>Corrigir seguidores</Link>
          </FollowerRangeNotice>
        </div>
      )}
      {!published && next && (
        <ul className="creator-card creator-steps" aria-label="Itens que faltam para publicar">
          {items.map(item => <StepRow key={item.field} title={item.title} description={item.detail}
            state="pending" href={item.href} />)}
        </ul>
      )}
      {unconfirmedEmail && <EmailConfirmationBanner publicationEmail={unconfirmedEmail} />}
      <ul className="creator-card creator-steps" aria-label="Etapas da vitrine">
        {steps.map((step) => {
          if (outsideRange && step.href === networksPath) {
            return <StepRow key={step.href} title={step.title} state="pending" href={step.href}
              description={`${formatFollowers(outsideRange.declaredFollowers)} no ${networkLabels[outsideRange.network]}, fora da faixa`} />;
          }
          const done = step.required.filter(field => !showcase.missing.includes(field));
          if (!published && !done.length) return null;
          const detail = stepDetails(showcase, step.href);
          return <StepRow key={step.href} title={step.title}
            description={detail ?? (done.length ? step.complete : step.pending)}
            state={done.length ? "complete" : "pending"} href={step.href} />;
        })}
        <StepRow title="Mídia kit" description={showcase.mediaKit.works.length ? worksSummary(showcase) : "Opcional, ajuda a convencer"}
          state={showcase.mediaKit.works.length || showcase.mediaKit.audience ? "complete" : "optional"} href={mediaKitPath} />
      </ul>
      {published ? <PauseShowcaseButton /> : !unconfirmedEmail && !outsideRange && (
        <div className="creator-panel-preview">
          <Link className="text-action auth-link" href={previewPath}>Ver prévia</Link>
        </div>
      )}
      {published || unconfirmedEmail || outsideRange ? <ShowcaseBottomLink href={previewPath} label="Ver prévia" />
        : next ? <ShowcaseBottomLink href={next.href} label={next.action} />
        : !showcase.followersInRange ? <ShowcaseBottomLink href={networksPath} label="Revisar redes" />
        : <PublishShowcaseButton paused={showcase.status === "paused"} />}
    </>
  );
}

function worksSummary({ mediaKit }: Showcase) {
  const count = mediaKit.works.length;
  return count === 1 ? "1 trabalho" : `${count} trabalhos`;
}

function stepDetails(showcase: Showcase, href: string) {
  switch (href) {
    case profilePath: {
      const profile = [showcase.publicName && "Nome", showcase.photo && "foto", showcase.bio && "bio"]
        .filter((part): part is string => Boolean(part));
      return profile.length ? joinNetworks.format(profile) : undefined;
    }
    case networksPath: {
      const names = joinNetworks.format(showcase.networks.toSorted((a, b) => b.declaredFollowers - a.declaredFollowers)
        .map(({ network }) => networkLabels[network]));
      return names && (showcase.size ? `${names} · porte ${showcase.size}` : `${names} · fora da faixa de seguidores`);
    }
    case positioningPath:
      return [showcase.baseCity?.name, showcase.niches.find(({ id }) => id === showcase.mainNicheId)?.name]
        .filter(Boolean).join(" · ");
    case packagesPath: {
      const active = showcase.packages.filter(({ status }) => status === "active").length;
      const paused = showcase.packages.length - active;
      return [
        active ? `${active} ${active === 1 ? "ativo" : "ativos"}` : "",
        paused ? `${paused} ${paused === 1 ? "pausado" : "pausados"}` : "",
      ].filter(Boolean).join(", ");
    }
  }
}

function StepRow({ title, description, state, href }: {
  title: string; description: string; state: "complete" | "pending" | "optional"; href: string;
}) {
  return (
    <li className="creator-step">
      <span className={`creator-step-mark ${state}`} aria-hidden="true" />
      <Link className={`creator-step-link ${styles.listLink}`} href={href}>
        <strong>{title}</strong>
        {state === "complete" && <span className="creator-sr-only">, concluída.</span>}
        <span className="creator-step-detail">{description}</span>
      </Link>
    </li>
  );
}

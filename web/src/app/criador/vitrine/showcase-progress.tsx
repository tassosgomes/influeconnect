import Link from "next/link";
import type { Showcase } from "../showcase-api";
import { mediaKitPath, previewPath } from "../showcase-paths";
import { ShowcasePhoto } from "../showcase-photo";
import { networkLabels } from "./network-fields.mts";
import { pendingShowcaseSteps, showcaseSteps } from "./showcase-steps";

const statusLabels = { draft: "Rascunho", published: "Publicada", paused: "Pausada" } as const;
const joinNetworks = new Intl.ListFormat("pt-BR");

export function ShowcaseProgress({ showcase }: { showcase: Showcase }) {
  const pendingSteps = pendingShowcaseSteps(showcase.missing);
  const nextStep = pendingSteps[0];
  const title = showcase.status !== "draft" ? `Vitrine ${statusLabels[showcase.status].toLowerCase()}` :
    pendingSteps.length === 1 ? "Falta 1 etapa para publicar" :
    pendingSteps.length > 1 ? `Faltam ${pendingSteps.length} etapas para publicar` :
    showcase.followersInRange ? "Sua vitrine está pronta para publicar" : "Sua vitrine está fora da faixa de seguidores";

  return (
    <>
      {showcase.photo && <ShowcasePhoto photo={showcase.photo} size={72} />}
      <h1>{title}</h1>
      {showcase.status === "draft" && <p className="creator-sr-only">Situação: Rascunho.</p>}
      <p>Está salvo. Você pode sair e continuar depois, em qualquer aparelho.</p>
      <ul className="creator-card creator-steps" aria-label="Etapas da vitrine">
        {showcaseSteps.map((step) => {
          const pending = pendingSteps.includes(step);
          const description = pending ? step.pending : step.title === "Redes" ? networkSummary(showcase) : step.complete;
          return <StepRow key={step.title} title={step.title} description={description}
            state={pending ? "pending" : "complete"} href={step.href} />;
        })}
        <StepRow title="Mídia kit" description="Opcional, ajuda a convencer" state="optional" href={mediaKitPath} />
      </ul>
      <div className="creator-panel-preview">
        <Link className="text-action auth-link" href={previewPath}>Ver prévia</Link>
      </div>
      {nextStep && (
        <div className="creator-action">
          <div className="creator-action-inner">
            <Link className="button" href={nextStep.href}>Continuar: {nextStep.next}</Link>
          </div>
        </div>
      )}
    </>
  );
}

function networkSummary({ networks, size, followersInRange }: Showcase) {
  const names = joinNetworks.format(networks.map(({ network }) => networkLabels[network]));
  if (!followersInRange) return `${names} · fora da faixa de seguidores`;
  return size ? `${names} · porte ${size}` : names;
}

function StepRow({ title, description, state, href }: {
  title: string; description: string; state: "complete" | "pending" | "optional"; href?: string;
}) {
  const label = (
    <>
      <strong>{title}</strong>
      {state === "complete" && <span className="creator-sr-only">, concluída.</span>}
      <span className="creator-step-detail">{description}</span>
    </>
  );
  return (
    <li className="creator-step">
      <span className={`creator-step-mark ${state}`} aria-hidden="true" />
      {href ? <Link className="creator-step-link" href={href}>{label}</Link> : <div>{label}</div>}
    </li>
  );
}

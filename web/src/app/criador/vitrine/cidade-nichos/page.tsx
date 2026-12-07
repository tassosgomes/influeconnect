import type { Metadata } from "next";
import { redirect } from "next/navigation";
import { AccountArea } from "../../../account-area";
import { loadCatalog } from "../../../catalog";
import { loadMunicipalities } from "../../../region-actions";
import type { RegionOption } from "../../../region-options";
import { CreatorFrame, ShowcaseLoadError } from "../../creator-frame";
import { getMyShowcase, welcomePath, type Niche } from "../../showcase-api";
import { ShowcasePositioningForm } from "./showcase-positioning-form";

export const metadata: Metadata = { title: "Cidade e nichos da vitrine" };

export default function ShowcasePositioningPage() {
  return <AccountArea role="creator" renderAccount={async (_account, session) => {
    const result = await getMyShowcase(session);
    if (result.kind === "missing") redirect(welcomePath);
    if (result.kind === "failed") {
      return <CreatorFrame step="Cidade e nichos"><ShowcaseLoadError message={result.message} /></CreatorFrame>;
    }

    const stateCode = result.showcase.baseCity?.stateCode;
    const [states, niches, municipalities] = await Promise.all([
      loadCatalog<RegionOption>("/regions/states"),
      loadCatalog<Niche>("/creator-niches"),
      stateCode ? loadMunicipalities(stateCode) : null,
    ]);

    return (
      <CreatorFrame step="Cidade e nichos">
        {states && niches
          ? <ShowcasePositioningForm showcase={result.showcase} states={states} niches={niches}
            initialMunicipalities={stateCode ? { stateCode, data: municipalities } : null} />
          : <ShowcaseLoadError message="Não foi possível carregar cidades e nichos. Recarregue a página para tentar novamente." />}
      </CreatorFrame>
    );
  }} />;
}

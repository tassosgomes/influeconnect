import type { ReactNode } from "react";
import { redirect } from "next/navigation";
import { AccountArea } from "../../../account-area";
import { CreatorFrame, ShowcaseLoadError } from "../../creator-frame";
import { getMyShowcase, packagesPath, welcomePath, type Showcase } from "../../showcase-api";

export function PackagesArea({ step, renderShowcase }: { step?: string; renderShowcase: (showcase: Showcase) => ReactNode }) {
  return <AccountArea role="creator" renderAccount={async (_account, session) => {
    const result = await getMyShowcase(session);
    if (result.kind === "missing") redirect(welcomePath);

    return (
      <CreatorFrame step={step ?? "Pacotes"} back={step ? { href: packagesPath, label: "Voltar para pacotes" } : undefined}>
        {result.kind === "failed" ? <ShowcaseLoadError message={result.message} /> : renderShowcase(result.showcase)}
      </CreatorFrame>
    );
  }} />;
}

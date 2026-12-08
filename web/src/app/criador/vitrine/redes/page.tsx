import type { Metadata } from "next";
import { redirect } from "next/navigation";
import { AccountArea } from "../../../account-area";
import { CreatorFrame, ShowcaseLoadError } from "../../creator-frame";
import { getMyShowcase, welcomePath } from "../../showcase-api";

import { ShowcaseNetworksForm } from "./showcase-networks-form";

export const metadata: Metadata = { title: "Redes da vitrine" };

export default function ShowcaseNetworksPage() {
  return <AccountArea role="creator" renderAccount={async (_account, session) => {
    const result = await getMyShowcase(session);
    if (result.kind === "missing") redirect(welcomePath);

    return (
      <CreatorFrame step="Redes">
        {result.kind === "failed"
          ? <ShowcaseLoadError message={result.message} />
          : <ShowcaseNetworksForm showcase={result.showcase} />}
      </CreatorFrame>
    );
  }} />;
}

import type { Metadata } from "next";
import { redirect } from "next/navigation";
import { AccountArea } from "../../../account-area";
import { CreatorFrame, ShowcaseLoadError } from "../../creator-frame";
import { getMyShowcase, welcomePath } from "../../showcase-api";

export const metadata: Metadata = { title: "Redes da vitrine" };

export default function ShowcaseNetworksPage() {
  return <AccountArea role="creator" renderAccount={async (_account, session) => {
    const result = await getMyShowcase(session);
    if (result.kind === "missing") redirect(welcomePath);

    return (
      <CreatorFrame step="Redes">
        {result.kind === "failed" ? <ShowcaseLoadError message={result.message} /> : (
          <>
            <h1>Redes</h1>
            <p>A edição de redes estará disponível em breve.</p>
          </>
        )}
      </CreatorFrame>
    );
  }} />;
}

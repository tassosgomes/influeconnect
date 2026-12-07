import type { Metadata } from "next";
import { redirect } from "next/navigation";
import { AccountArea } from "../../../account-area";
import { CreatorFrame, ShowcaseLoadError } from "../../creator-frame";
import { getMyShowcase, welcomePath } from "../../showcase-api";

export const metadata: Metadata = { title: "Pacotes da vitrine" };

export default function ShowcasePackagesPage() {
  return <AccountArea role="creator" renderAccount={async (_account, session) => {
    const result = await getMyShowcase(session);
    if (result.kind === "missing") redirect(welcomePath);

    return (
      <CreatorFrame step="Pacotes">
        {result.kind === "failed" ? <ShowcaseLoadError message={result.message} /> : (
          <>
            <h1>Pacotes</h1>
            <p>A edição de pacotes estará disponível em breve.</p>
          </>
        )}
      </CreatorFrame>
    );
  }} />;
}

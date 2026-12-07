import type { Metadata } from "next";
import { redirect } from "next/navigation";
import { AccountArea } from "../../account-area";
import { EmailConfirmationBanner } from "../../email-confirmation-banner";
import { CreatorFrame, ShowcaseLoadError } from "../creator-frame";
import { getMyShowcase, welcomePath } from "../showcase-api";
import { ShowcaseProgress } from "./showcase-progress";

export const metadata: Metadata = { title: "Minha vitrine" };

export default function CreatorShowcasePage() {
  return <AccountArea role="creator" renderAccount={async (account, session) => {
    const result = await getMyShowcase(session);
    if (result.kind === "missing") redirect(welcomePath);

    return (
      <CreatorFrame panel>
        {result.kind === "failed" ? <ShowcaseLoadError message={result.message} /> : (
          <>
            <ShowcaseProgress showcase={result.showcase} />
            {!account.emailConfirmed && <EmailConfirmationBanner />}
          </>
        )}
      </CreatorFrame>
    );
  }} />;
}

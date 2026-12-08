import type { Metadata } from "next";
import { redirect } from "next/navigation";
import { AccountArea } from "../../../account-area";
import { CreatorFrame, ShowcaseLoadError } from "../../creator-frame";
import { getMyShowcase, welcomePath } from "../../showcase-api";
import { ShowcaseProfileForm } from "./showcase-profile-form";

export const metadata: Metadata = { title: "Perfil da vitrine" };

export default function ShowcaseProfilePage() {
  return <AccountArea role="creator" renderAccount={async (_account, session) => {
    const result = await getMyShowcase(session);
    if (result.kind === "missing") redirect(welcomePath);

    return result.kind === "failed"
      ? <CreatorFrame step="Perfil"><ShowcaseLoadError message={result.message} /></CreatorFrame>
      : <ShowcaseProfileForm showcase={result.showcase} />;
  }} />;
}

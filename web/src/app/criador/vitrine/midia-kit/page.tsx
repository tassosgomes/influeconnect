import type { Metadata } from "next";
import { redirect } from "next/navigation";
import { AccountArea } from "../../../account-area";
import { loadCatalog } from "../../../catalog";
import type { RegionOption } from "../../../region-options";
import { CreatorFrame, ShowcaseLoadError } from "../../creator-frame";
import { getMyShowcase, welcomePath } from "../../showcase-api";
import { MediaKitEditor } from "./media-kit-editor";

export const metadata: Metadata = { title: "Mídia kit da vitrine" };

export default function MediaKitPage() {
  return <AccountArea role="creator" renderAccount={async (_account, session) => {
    const result = await getMyShowcase(session);
    if (result.kind === "missing") redirect(welcomePath);
    if (result.kind === "failed") {
      return <CreatorFrame step="Mídia kit"><ShowcaseLoadError message={result.message} /></CreatorFrame>;
    }

    const states = await loadCatalog<RegionOption>("/regions/states");
    return <MediaKitEditor initial={result.showcase.mediaKit} states={states} draftMode={result.showcase.status === "draft"} />;
  }} />;
}

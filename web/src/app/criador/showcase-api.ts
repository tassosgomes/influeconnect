import { redirect } from "next/navigation";
import { accountsApi, termsAcceptanceRequired, type AccountProblem } from "../accounts-api";
import { redirectExpiredSession, termsAcceptancePath } from "../current-session";
import type { Network } from "./vitrine/network-fields.mts";
import type { Session } from "../session-cookie";
import type { RegionOption } from "../region-options";
import type { MediaKit } from "./vitrine/midia-kit/media-kit";

export { welcomePath, showcasePath, profilePath, networksPath, positioningPath, packagesPath, mediaKitPath } from "./showcase-paths";
export const showcaseResource = "/showcases/me";

export type MissingItem = "publicName" | "photo" | "bio" | "network" | "baseCity" | "mainNiche" | "activePackage";

export type LinkedNetwork = { network: Network; handle: string; declaredFollowers: number; updatedAt: string };

export type ShowcasePackage = {
  id: string;
  title: string;
  network: Network;
  description: string;
  priceInCents: number;
  status: "active" | "paused";
};

export type ShowcasePhoto = { url: string; updatedAt: string };

export type Niche = { id: string; name: string };
export type Showcase = {
  status: "draft" | "published" | "paused";
  publicName: string | null;
  bio: string | null;
  photo: ShowcasePhoto | null;
  missing: MissingItem[];
  networks: LinkedNetwork[];
  size: "nano" | "micro" | null;
  followersInRange: boolean;
  baseCity: (RegionOption & { stateCode: string }) | null;
  niches: Niche[];
  mainNicheId: string | null;
  packages: ShowcasePackage[];
  mediaKit: MediaKit;
};

type ShowcaseLoad =
  | { kind: "found"; showcase: Showcase }
  | { kind: "missing" }
  | { kind: "failed"; message: string };

export async function getMyShowcase(session: Session): Promise<ShowcaseLoad> {
  const response = await accountsApi(showcaseResource, undefined, {
    accessToken: session.accessToken,
  }).catch(() => null);

  if (response?.status === 401) redirectExpiredSession(session);
  if (response?.ok) {
    const showcase = await response.json().catch(() => null) as Showcase | null;
    if (showcase) return { kind: "found", showcase };
  } else if (response) {
    const problem = await readShowcaseProblem(response);
    if (response.status === 404 && problem?.code === "CREATORS_SHOWCASE_NOT_FOUND") {
      return { kind: "missing" };
    }
    if (problem?.code === "ACCOUNTS_ACCOUNT_SUSPENDED") {
      return { kind: "failed", message: "Sua conta está suspensa. Fale com contato@influeconnect.com.br." };
    }
  }

  return { kind: "failed", message: "Não foi possível carregar sua vitrine. Recarregue a página para tentar novamente." };
}

export async function readShowcaseProblem(response: Response) {
  const problem = await response.json().catch(() => null) as AccountProblem | null;
  if (problem?.code === termsAcceptanceRequired) redirect(termsAcceptancePath);
  return problem;
}

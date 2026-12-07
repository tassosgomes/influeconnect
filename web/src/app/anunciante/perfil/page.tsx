import type { Metadata } from "next";
import { AccountArea } from "../../account-area";
import { loadCatalog } from "../../catalog";
import { loadMunicipalities } from "../../region-actions";
import type { RegionOption } from "../../region-options";
import type { AdvertiserProfile, AdvertiserSegment } from "./advertiser-profile";
import { AdvertiserProfileForm } from "./advertiser-profile-form";

export const metadata: Metadata = { title: "Seu perfil de anunciante" };

export default function AdvertiserProfilePage() {
  return <AccountArea role="advertiser" renderAccount={(account) => <ProfileEditor profile={account.advertiserProfile} />} />;
}

async function ProfileEditor({ profile }: { profile?: AdvertiserProfile | null }) {
  const municipalityState = profile?.targetRegion.scope === "municipality" ? profile.targetRegion.stateCode : undefined;
  const [segments, states, municipalities] = await Promise.all([
    loadCatalog<AdvertiserSegment>("/advertiser-segments"),
    loadCatalog<RegionOption>("/regions/states"),
    municipalityState ? loadMunicipalities(municipalityState) : null,
  ]);

  if (!segments || !states) {
    return (
      <p className="error-summary" role="alert">
        Não foi possível carregar as opções do perfil. Recarregue a página para tentar novamente.
      </p>
    );
  }

  if (segments.length === 0) {
    return <p className="notice">Nenhum segmento está disponível no momento.</p>;
  }

  return <AdvertiserProfileForm profile={profile} segments={segments} states={states}
    initialMunicipalities={municipalityState ? { stateCode: municipalityState, data: municipalities } : null} />;
}

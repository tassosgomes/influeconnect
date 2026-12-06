import type { Metadata } from "next";
import { AccountArea } from "../../account-area";

export const metadata: Metadata = { title: "Seu perfil de anunciante" };

export default function AdvertiserProfilePage() {
  return <AccountArea role="advertiser" />;
}
